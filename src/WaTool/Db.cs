using Microsoft.Data.Sqlite;

namespace WaTool;

/// <summary>
/// How the program talks to SQLite: the build, the copy without empty tables, the counts on screen and the Wrapped
/// all open, run and read databases through these.
/// </summary>
static class Db
{
    /// <summary>
    /// Opens a database without pooling, so the file is free again once the connection is disposed. A file: URI as
    /// <paramref name="dataSource"/> makes SQLite read the paths of later ATTACHes as URIs too.
    /// </summary>
    public static SqliteConnection Open(string dataSource, bool readOnly = false)
    {
        var settings = new SqliteConnectionStringBuilder { DataSource = dataSource, Pooling = false };
        if (readOnly) settings.Mode = SqliteOpenMode.ReadOnly;
        var db = new SqliteConnection(settings.ToString());
        db.Open();
        return db;
    }

    public static void Exec(SqliteConnection db, string sql, params (string Name, object Value)[] args)
    {
        using var cmd = Command(db, sql, args);
        cmd.ExecuteNonQuery();
    }

    public static object? Scalar(SqliteConnection db, string sql, params (string Name, object Value)[] args)
    {
        using var cmd = Command(db, sql, args);
        return cmd.ExecuteScalar();
    }

    /// <summary>A query's single number, such as a count.</summary>
    public static long Long(SqliteConnection db, string sql) => (long)Scalar(db, sql)!;

    public static void ForEachRow(SqliteConnection db, string sql, Action<SqliteDataReader> row,
                                  params (string Name, object Value)[] args)
    {
        using var cmd = Command(db, sql, args);
        using var r = cmd.ExecuteReader();
        while (r.Read()) row(r);
    }

    /// <summary>A text column, or null where it is NULL.</summary>
    public static string? GetStringOrNull(this SqliteDataReader r, int column) => r.IsDBNull(column) ? null : r.GetString(column);

    /// <summary>A command with no time limit: the build's scripts and VACUUM can take minutes on a big backup.</summary>
    static SqliteCommand Command(SqliteConnection db, string sql, (string Name, object Value)[] args)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        cmd.CommandTimeout = 0;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value);
        return cmd;
    }
}
