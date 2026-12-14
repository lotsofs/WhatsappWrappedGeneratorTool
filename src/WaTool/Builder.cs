using Microsoft.Data.Sqlite;

namespace WaTool;

/// <summary>
/// Builds analysis.db from a decrypted msgstore.db, and optionally wa.db and a .vcf of contacts.
/// The sources are attached read-only (as ms and wa) and the scripts in sql\ copy tidy rows into analysis.db,
/// which is deleted and recreated each time. Only counts are printed, never contents.
/// </summary>
static class Builder
{
    /// <param name="status">Told each script's name (such as "03_chats.sql") as it starts.</param>
    public static void Build(string msgstorePath, string? waDbPath, string? vcfPath, string outPath, bool quiet = false,
                             Action<string>? status = null)
    {
        if (!File.Exists(msgstorePath))
            throw new UserError(S.Build.NoDecrypted(msgstorePath));
        if (waDbPath is not null && !File.Exists(waDbPath))
            throw new UserError(S.Build.NoWaDb(waDbPath));
        if (vcfPath is not null && !File.Exists(vcfPath))
            throw new UserError(S.Build.NoVcf(vcfPath));
        // The scripts in the repo's sql\ folder, built into the exe; run in name order.
        var assembly = typeof(Builder).Assembly;
        string[] scripts = assembly.GetManifestResourceNames().Where(n => n.StartsWith("sql/", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray();
        if (scripts.Length == 0)
            throw new UserError(S.Build.NoScripts);

        string tmpPath = outPath + ".tmp";
        File.Delete(tmpPath);
        try
        {
            // Opened by URI so that SQLite also reads the ATTACH paths below as URIs (for mode=ro).
            string target = new Uri(Path.GetFullPath(tmpPath)).AbsoluteUri;
            using (var db = Db.Open(target))
            {
                Db.Exec(db, "PRAGMA journal_mode = OFF; PRAGMA synchronous = OFF; PRAGMA temp_store = MEMORY;");
                Db.Exec(db, "ATTACH DATABASE $uri AS ms", ("$uri", ReadOnlyUri(msgstorePath)));

                if (waDbPath is not null)
                {
                    Db.Exec(db, "ATTACH DATABASE $uri AS wa", ("$uri", ReadOnlyUri(waDbPath)));
                }
                else
                {
                    // Same shape as wa.db's wa_contacts, empty, so the scripts need no special case.
                    Db.Exec(db, "ATTACH DATABASE ':memory:' AS wa; CREATE TABLE wa.wa_contacts (jid TEXT, display_name TEXT, wa_name TEXT);");
                }

                int? vcardRows = LoadVcard(db, vcfPath);

                foreach (string script in scripts)
                {
                    string name = script["sql/".Length..];
                    if (!quiet) Console.WriteLine($"  {name}");
                    status?.Invoke(name);
                    using var reader = new StreamReader(assembly.GetManifestResourceStream(script)!);
                    try
                    {
                        Db.Exec(db, reader.ReadToEnd());
                    }
                    catch (SqliteException e)
                    {
                        throw new UserError(S.Build.ScriptFailed(name, e.Message));
                    }
                }

                Db.Exec(db, "DETACH DATABASE ms; DETACH DATABASE wa;");
                Db.Exec(db, "ANALYZE;");
                if (!quiet) PrintSummary(db, waDbPath is not null, vcardRows);
            }
            Files.Replace(tmpPath, outPath);
        }
        finally
        {
            File.Delete(tmpPath);
        }
    }

    /// <summary>
    /// The .vcf's numbers and names into temp.vcard, which 02_contacts.sql reads. Without a .vcf the table stays empty,
    /// so the scripts need no special case.
    /// </summary>
    /// <returns>How many numbers were read, or null without a .vcf.</returns>
    static int? LoadVcard(SqliteConnection db, string? vcfPath)
    {
        Db.Exec(db, "CREATE TEMP TABLE vcard (phone_key TEXT NOT NULL, name TEXT NOT NULL, given TEXT, family TEXT)");
        if (vcfPath is null) return null;
        int rows = 0;
        using var tx = db.BeginTransaction();
        using var insert = db.CreateCommand();
        insert.CommandText = "INSERT INTO temp.vcard VALUES ($k, $n, $g, $f)";
        var k = insert.Parameters.Add("$k", SqliteType.Text);
        var n = insert.Parameters.Add("$n", SqliteType.Text);
        var g = insert.Parameters.Add("$g", SqliteType.Text);
        var f = insert.Parameters.Add("$f", SqliteType.Text);
        foreach (var (key, name, given, family) in VCard.Read(vcfPath))
        {
            k.Value = key;
            n.Value = name;
            g.Value = (object?)given ?? DBNull.Value;
            f.Value = (object?)family ?? DBNull.Value;
            insert.ExecuteNonQuery();
            rows++;
        }
        tx.Commit();
        return rows;
    }

    static void PrintSummary(SqliteConnection db, bool hasWaDb, int? vcardRows)
    {
        Console.WriteLine();
        foreach (var (table, label) in S.Start.Counts)
            Console.WriteLine(S.Build.Rows(label, Db.Long(db, $"SELECT COUNT(*) FROM {table}")));
        Console.WriteLine(S.Build.FirstAndLast($"{Db.Scalar(db, "SELECT MIN(date(sent_at)) FROM messages")}",
                                               $"{Db.Scalar(db, "SELECT MAX(date(sent_at)) FROM messages")}"));

        var sources = new List<string>();
        Db.ForEachRow(db, "SELECT name_source, COUNT(*) FROM contacts GROUP BY 1 ORDER BY 2 DESC",
                      r => sources.Add($"{r.GetString(0)} {r.GetInt64(1).ToString("N0", S.Culture)}"));
        Console.WriteLine(S.Build.NamesFrom + string.Join(", ", sources));
        Db.ForEachRow(db, """
            SELECT COALESCE(SUM(k = 'phone'), 0), COALESCE(SUM(k = 'privacy id'), 0), COALESCE(SUM(k = 'both'), 0)
            FROM (SELECT CASE WHEN MIN(kind) = MAX(kind) THEN MIN(kind) ELSE 'both' END AS k
                  FROM contact_ids GROUP BY contact_id)
            """, r => Console.WriteLine(S.Build.Ids(r.GetInt64(0), r.GetInt64(1), r.GetInt64(2))));
        // Temp tables from 02_contacts.sql, still there on this connection.
        Console.WriteLine(S.Build.NumberChanges(Db.Long(db, "SELECT COUNT(*) FROM temp.key_change"),
                                                Db.Long(db, "SELECT COUNT(DISTINCT final_key) FROM temp.key_final")));
        if (!hasWaDb && vcardRows is null) Console.WriteLine(S.Build.NoContacts);
        if (vcardRows is int v) Console.WriteLine(S.Build.VcfRead(v));
    }

    /// <summary>
    /// Switches a freshly decrypted database out of WAL mode (wa.db comes in it), so reading it later leaves no
    /// -wal and -shm files beside it. Only for our own decrypted copies, never for a user's file. Any -wal and -shm
    /// files already there belong to an earlier copy, so they are deleted first.
    /// </summary>
    public static void UseRollbackJournal(string path)
    {
        File.Delete(path + "-wal");
        File.Delete(path + "-shm");
        using var db = Db.Open(path);
        Db.Exec(db, "PRAGMA journal_mode = DELETE;");
    }

    /// <summary>A file: URI with mode=ro, so SQLite never writes to the source database.</summary>
    static string ReadOnlyUri(string path) => new Uri(Path.GetFullPath(path)).AbsoluteUri + "?mode=ro";
}
