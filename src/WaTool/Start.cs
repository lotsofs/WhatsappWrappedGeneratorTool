using System.Globalization;

namespace WaTool;

/// <summary>
/// What wa does with no command, such as when it is double-clicked: says which files to put in the input folder and
/// where they are on the phone, and once they're there makes analysis.db in the output folder (again, when an input is
/// newer than it) and shows what's in it. Prints only file names, counts and dates, never contents.
/// </summary>
static class Start
{
    /// <summary>WhatsApp's name for the backup, as it is on the phone.</summary>
    public const string Backup = "msgstore.db.crypt15";

    /// <param name="inDir">The input folder, as a full path.</param>
    /// <param name="outDir">The output folder, as a full path.</param>
    /// <returns>True when it made or showed analysis.db; false when it only listed the files still to add.</returns>
    public static bool Run(string inDir, string outDir)
    {
        Directory.CreateDirectory(inDir);
        Directory.CreateDirectory(outDir);
        Console.WriteLine(S.Start.Title);
        Console.WriteLine();
        Console.WriteLine(S.Start.InputFolder(inDir));
        Console.WriteLine(S.Start.OutputFolder(outDir));
        Console.WriteLine();

        var key = KeyFile.Find(inDir) is { } keyPath ? new FileInfo(keyPath) : null;
        var backup = FindBackup(inDir);
        var vcf = FindVcf(inDir);
        string? myName = Wrapped.MyName(inDir);
        // No input, no run: without the key and backup nothing is written, even from an earlier analysis.db.
        if (key is null || backup is null)
        {
            ListMissing(key, backup, vcf, myName);
            return false;
        }

        var analysis = new FileInfo(Path.Combine(outDir, S.Files.Analysis));
        if (IsOutOfDate(analysis, key, backup, vcf))
        {
            Console.WriteLine(S.Start.Reading);
            Analyse(key, backup, vcf, analysis, outDir);
            Console.WriteLine(S.Start.Done);
            Console.WriteLine();
        }
        ShowWhatsIn(analysis.FullName);
        WriteWrappeds(analysis, inDir, outDir, myName);
        if (vcf is null) Console.WriteLine(S.Start.ContactsHint);
        if (myName is null) Console.WriteLine(S.Start.MyNameHint(S.Files.MyName));
        return true;
    }

    /// <summary>
    /// The newest year's Wrapped, always; then each earlier year's and all time's, which take as long again each, only
    /// when its page is missing or older than what it's made from.
    /// </summary>
    static void WriteWrappeds(FileInfo analysis, string inDir, string outDir, string? myName)
    {
        var newest = Wrapped.Write(analysis.FullName, outDir, myName);
        if (newest is not null)
        {
            Console.WriteLine();
            Console.WriteLine(S.Start.WrappedWritten(newest.Name, newest.People));
            Console.WriteLine($"  {newest.Folder}");
            Console.WriteLine(S.Start.OpenPage(S.Files.WrappedPage(newest.Name)));
        }

        var myNameFile = new FileInfo(Path.Combine(inDir, S.Files.MyName));
        DateTime[] sources = [analysis.LastWriteTimeUtc, ProgramFile()?.LastWriteTimeUtc ?? DateTime.MinValue,
                              myNameFile.Exists ? myNameFile.LastWriteTimeUtc : DateTime.MinValue];
        bool OutOfDate(string name)
        {
            var page = new FileInfo(Path.Combine(outDir, S.Files.Wrapped(name), S.Files.WrappedPage(name)));
            return !page.Exists || sources.Any(t => t > page.LastWriteTimeUtc);
        }
        string YearName(int year) => S.Wrapped.Name(allTime: false, year);
        var earlier = Wrapped.Years(analysis.FullName).Where(y => YearName(y) != newest?.Name && OutOfDate(YearName(y))).ToList();
        if (earlier.Count > 0)
        {
            Console.WriteLine();
            Console.Write(S.Start.EarlierYears(earlier.Count));
            foreach (int y in earlier)
            {
                Wrapped.Write(analysis.FullName, outDir, myName, forYear: y);
                Console.Write($"{y} ");
            }
            Console.WriteLine();
            Console.WriteLine(S.Start.EarlierIn(outDir));
        }
        if (OutOfDate(S.Files.AllTime) && Wrapped.Write(analysis.FullName, outDir, myName, allTime: true) is { } allTime)
        {
            Console.WriteLine();
            Console.WriteLine(S.Start.AllTimeWritten(allTime.Name, allTime.People));
            Console.WriteLine($"  {allTime.Folder}");
        }
    }

    /// <summary>The files still to put in the input folder, and what each is; the optional ones after the others.</summary>
    static void ListMissing(FileInfo? key, FileInfo? backup, FileInfo? vcf, string? myName)
    {
        Console.WriteLine(S.Start.PutFiles);
        Console.WriteLine();
        if (key is null)
            Item(S.Files.Key, S.Start.KeyWhat);
        if (backup is null)
            Item(Backup, S.Start.BackupWhat);
        if (vcf is null)
        {
            Console.WriteLine();
            Console.WriteLine(S.Start.OptionalContacts);
            Console.WriteLine();
            Item(S.Start.ContactsFile, S.Start.ContactsWhat);
        }
        if (myName is null)
        {
            Console.WriteLine();
            Console.WriteLine(S.Start.OptionalMyName);
            Console.WriteLine();
            Item(S.Files.MyName, S.Start.MyNameWhat);
        }
    }

    /// <summary>The backup in the input folder, under WhatsApp's name for it; null when it isn't there.</summary>
    public static FileInfo? FindBackup(string inDir)
    {
        var f = new FileInfo(Path.Combine(inDir, Backup));
        return f.Exists ? f : null;
    }

    /// <summary>
    /// The contacts exported from the phone: the newest .vcf in the input folder, whatever its name, since phones
    /// name the export differently. Null when there is none.
    /// </summary>
    public static FileInfo? FindVcf(string inDir) =>
        Directory.Exists(inDir)
            ? new DirectoryInfo(inDir).GetFiles("*.vcf").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault()
            : null;

    /// <summary>True when analysis.db is missing or older than an input or the program (a newer one may build differently).</summary>
    public static bool IsOutOfDate(FileInfo analysis, FileInfo key, FileInfo backup, FileInfo? vcf)
    {
        analysis.Refresh();
        var newest = new[] { key, backup, vcf, ProgramFile() }.OfType<FileInfo>().Max(f => f.LastWriteTimeUtc);
        return !analysis.Exists || analysis.LastWriteTimeUtc < newest;
    }

    /// <summary>Decrypts the backup into the output folder and builds analysis.db from it.</summary>
    /// <param name="status">Told when each part starts: <see cref="Part.Decrypt"/>, <see cref="Part.EmptyTables"/>,
    /// then <see cref="Part.Build"/> once per script, with its name.</param>
    public static void Analyse(FileInfo key, FileInfo backup, FileInfo? vcf, FileInfo analysis, string outDir,
                               Action<Part, string?>? status = null)
    {
        try { KeyFile.Read(key.FullName); }
        catch (UserError) { throw new UserError(S.Start.NotAKey(key.Name)); }

        // Only msgstore: the phone's wa.db.crypt15 backup was found to hold no contacts (wa_contacts empty).
        string decrypted = Path.Combine(outDir, S.Files.Decrypted);
        Decrypt(key.FullName, backup.FullName, decrypted, part => status?.Invoke(part, null));
        Builder.Build(decrypted, null, vcf?.FullName, analysis.FullName, quiet: true,
                      status: status is null ? null : script => status(Part.Build, script));
        analysis.Refresh();
    }

    public enum Part { Decrypt, EmptyTables, Build }

    /// <summary>Decrypts a backup into a database, then writes its copy without the empty tables beside it.</summary>
    /// <param name="status">Told when each part starts: <see cref="Part.Decrypt"/>, then <see cref="Part.EmptyTables"/>.</param>
    /// <returns>How many tables the database has, and how many the copy leaves out.</returns>
    /// <param name="keyPath">The key file, already checked with <see cref="KeyFile.Read"/>.</param>
    public static (int Tables, int Removed) Decrypt(string keyPath, string backup, string output, Action<Part>? status = null)
    {
        status?.Invoke(Part.Decrypt);
        Crypt15.Decrypt(keyPath, backup, output);
        Builder.UseRollbackJournal(output);
        status?.Invoke(Part.EmptyTables);
        return EmptyTables.WriteCopy(output);
    }

    /// <summary>The running program's file: WhatsAppAnalysis.exe, or its dll when started through dotnet (F5).</summary>
    static FileInfo? ProgramFile()
    {
        string? exe = Environment.ProcessPath;
        string path = exe is not null && !Path.GetFileNameWithoutExtension(exe).Equals("dotnet", StringComparison.OrdinalIgnoreCase)
            ? exe
            : Path.Combine(AppContext.BaseDirectory, "WhatsAppAnalysis.dll");
        return File.Exists(path) ? new FileInfo(path) : null;
    }

    static void Item(string name, string what) => Console.WriteLine($"  {name}\n    {what}");

    public static void ShowWhatsIn(string path)
    {
        using var db = Db.Open(path, readOnly: true);
        DateTime? Day(string sql) => Db.Scalar(db, sql) is string s ? DateTime.Parse(s, CultureInfo.InvariantCulture) : null;

        if (Day("SELECT MIN(date(sent_at)) FROM messages") is { } first && Day("SELECT MAX(date(sent_at)) FROM messages") is { } last)
            Console.WriteLine(S.Start.YourChats(first, last));
        foreach (var (table, label) in S.Start.Counts)
            Console.WriteLine($"  {Db.Long(db, $"SELECT COUNT(*) FROM {table}").ToString("N0", S.Culture),9} {label}");
        Console.WriteLine();
        Console.WriteLine(S.Start.EverythingIn(path));
        Console.WriteLine(S.Start.OpenWith);
    }
}
