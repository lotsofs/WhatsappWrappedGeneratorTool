using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace WaTool;

/// <summary>
/// Writes a copy of a decrypted database without its empty tables, for easier browsing: "wa.db" gets
/// "wa (no empty tables).db" beside it. Views that stop working are dropped too, and so are triggers that name a
/// dropped table. Virtual tables (full-text indexes) and their shadow tables are kept as they are, since they only
/// work together. Reads table names and whether a table has rows, never contents.
/// </summary>
static class EmptyTables
{
    public static string CopyPath(string path) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!,
                     S.Files.WithoutEmptyTables(Path.GetFileNameWithoutExtension(path), Path.GetExtension(path)));

    /// <returns>How many tables the database has and how many the copy leaves out.</returns>
    public static (int Tables, int Removed) WriteCopy(string path)
    {
        string copy = CopyPath(path);
        string tmp = copy + ".tmp";
        File.Copy(path, tmp, overwrite: true);
        try
        {
            int tables;
            var dropped = new List<string>();
            using (var db = Db.Open(tmp))
            {
                var all = Rows(db, @"SELECT name, sql FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite\_%' ESCAPE '\'");
                tables = all.Count;
                var virtualTables = all.Where(t => t.Sql?.StartsWith("CREATE VIRTUAL", StringComparison.OrdinalIgnoreCase) == true)
                                       .Select(t => t.Name).ToList();
                bool VirtualOrShadow(string name) => virtualTables.Any(v => name == v || name.StartsWith(v + "_", StringComparison.Ordinal));

                foreach (var (name, _) in all.Where(t => !VirtualOrShadow(t.Name)))
                {
                    try
                    {
                        if (Db.Long(db, $"SELECT EXISTS (SELECT 1 FROM {Q(name)})") == 0)
                            dropped.Add(name);
                    }
                    catch (SqliteException) { } // can't be read here, so it is kept
                }
                foreach (string name in dropped)
                    Db.Exec(db, $"DROP TABLE {Q(name)}");

                // A view on a dropped table (or on such a view) fails when used; drop until every view left works.
                for (bool changed = true; changed;)
                {
                    changed = false;
                    foreach (var (view, _) in Rows(db, "SELECT name, sql FROM sqlite_master WHERE type = 'view'"))
                    {
                        try { Db.Exec(db, $"SELECT * FROM {Q(view)} LIMIT 0"); }
                        catch (SqliteException) { Db.Exec(db, $"DROP VIEW {Q(view)}"); changed = true; }
                    }
                }
                foreach (var (trigger, sql) in Rows(db, "SELECT name, sql FROM sqlite_master WHERE type = 'trigger'"))
                {
                    if (sql is not null && dropped.Any(t => Regex.IsMatch(sql, $@"(?<![\w$]){Regex.Escape(t)}(?![\w$])", RegexOptions.IgnoreCase)))
                        Db.Exec(db, $"DROP TRIGGER {Q(trigger)}");
                }

                // Shrinks the file. It fails when an index uses a collation only Android has (such as LOCALIZED);
                // the copy is then left its full size, which is still correct.
                try { Db.Exec(db, "VACUUM"); }
                catch (SqliteException) { }

                if (Db.Scalar(db, "PRAGMA quick_check") as string != "ok")
                    throw new UserError(S.Errors.CopyFailedCheck(Path.GetFileName(path)));
            }
            Files.Replace(tmp, copy);
            return (tables, dropped.Count);
        }
        finally
        {
            File.Delete(tmp);
        }
    }

    static string Q(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";

    /// <summary>Names and SQL of schema objects, read in full before any of them is dropped.</summary>
    static List<(string Name, string? Sql)> Rows(SqliteConnection db, string sql)
    {
        var rows = new List<(string, string?)>();
        Db.ForEachRow(db, sql, r => rows.Add((r.GetString(0), r.GetStringOrNull(1))));
        return rows;
    }
}
