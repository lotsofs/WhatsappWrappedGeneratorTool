using System.Diagnostics;
using System.Text;

namespace WaTool;

/// <summary>
/// What a double-click shows: a step-by-step guide. First what the program does and doesn't do, then, unless the
/// files from last time are kept, the key (typed in and saved), the backup, the contacts and the user's name; then
/// analysis.db, a choice of Wrappeds, each made with its progress shown, and a report. It waits for a key before the
/// window closes. Prints only file names, sizes, counts and dates, never contents, the key or the name.
/// </summary>
static class Guide
{
    /// <summary>
    /// Someone can answer: the input is a console. WATOOL_GUIDE=1 runs it with redirected input too, for scripted
    /// checks; each answer is then a line, and a key press any line.
    /// </summary>
    public static bool Wanted => !Console.IsInputRedirected || Environment.GetEnvironmentVariable("WATOOL_GUIDE") == "1";

    /// <summary>Keys can be read one at a time.</summary>
    static bool Keys => !Console.IsInputRedirected;

    /// <returns>False after an error.</returns>
    public static bool Run(string inDir, string outDir)
    {
        Directory.CreateDirectory(inDir);
        Directory.CreateDirectory(outDir);
        try
        {
            Steps(inDir, outDir);
            return true;
        }
        catch (UserError e)
        {
            Console.WriteLine();
            Console.Error.WriteLine(S.Cli.Error(e.Message));
            return false;
        }
        finally
        {
            Console.WriteLine();
            Console.Write(S.Cli.PressAnyKeyToClose);
            WaitForKey(atEnd: true);
            Console.WriteLine();
        }
    }

    static void Steps(string inDir, string outDir)
    {
        Console.WriteLine(S.Guide.Welcome(inDir, outDir));
        Console.WriteLine();
        Console.Write(S.Guide.PressAnyKey);
        WaitForKey();
        Console.WriteLine();

        string previous = Path.Combine(inDir, S.Guide.PreviousFolder);
        bool fresh = true;
        if (KeyFile.Find(inDir) is not null && Start.FindBackup(inDir) is { } old)
        {
            Console.WriteLine();
            Console.WriteLine(S.Guide.FromLastTime(old.LastWriteTime));
            if (YesNo(S.Guide.StartOver, defaultYes: false))
            {
                MoveToPrevious(inDir, previous);
                Console.WriteLine(S.Guide.MovedToPrevious(previous));
            }
            else fresh = false;
        }
        if (fresh)
        {
            Heading(1, S.Guide.KeyTitle);
            Console.WriteLine(S.Guide.KeyIntro);
            Console.WriteLine();
            Console.WriteLine(S.Guide.IPhone);
            Console.WriteLine();
            AskKey(inDir, previous);
            BackupStep(inDir);
            ContactsStep(inDir, previous);
            NameStep(inDir, previous);
        }

        var analysis = new FileInfo(Path.Combine(outDir, S.Files.Analysis));
        AnalysisStep(inDir, outDir, previous, analysis);
        string? myName = Wrapped.MyName(inDir);
        var made = WrappedsStep(analysis, outDir, myName);

        Console.WriteLine();
        Console.WriteLine(S.Guide.AllDone);
        Console.WriteLine();
        if (made.Count > 0)
        {
            Console.WriteLine(S.Guide.WrappedsIn(outDir));
            foreach (var r in made)
                Console.WriteLine($"  {Path.Combine(S.Files.Wrapped(r.Name), S.Files.WrappedPage(r.Name))}");
            Console.WriteLine();
        }
        Console.WriteLine(S.Guide.DatabaseIn(analysis.FullName));
        if (Start.FindVcf(inDir) is null) Console.WriteLine(S.Start.ContactsHint);
        if (myName is null) Console.WriteLine(S.Start.MyNameHint(S.Files.MyName));
    }

    /// <summary>
    /// Moves the key, backup, contacts and name into input\previous, emptied first, so the next steps start over and
    /// can offer the old key, contacts and name again.
    /// </summary>
    static void MoveToPrevious(string inDir, string previous)
    {
        Directory.CreateDirectory(previous);
        foreach (string f in Directory.GetFiles(previous)) File.Delete(f);
        var files = new[] { Start.FindBackup(inDir)?.FullName, Path.Combine(inDir, S.Files.MyName) }
            .Concat(KeyFile.FindAll(inDir)).Concat(Directory.GetFiles(inDir, "*.vcf"));
        foreach (string? f in files)
            if (f is not null && File.Exists(f)) File.Move(f, Path.Combine(previous, Path.GetFileName(f)));
    }

    /// <summary>
    /// Asks for the key until it's 64 hex digits and saves it in the input folder; Enter keeps a working key that's
    /// already there, or copies the one from last time.
    /// </summary>
    static void AskKey(string inDir, string previous, bool offerKept = true)
    {
        string? kept = offerKept && KeyFile.Find(inDir) is { } k && Works(k) ? k : null;
        string? earlier = kept is null && KeyFile.Find(previous) is { } p && Works(p) ? p : null;
        Console.WriteLine(kept is not null ? S.Guide.TypeKeyOrKeep : earlier is not null ? S.Guide.TypeKeyOrPrevious : S.Guide.TypeKey);
        while (true)
        {
            string line = ReadLine();
            if (line.Trim().Length == 0)
            {
                if (kept is not null) return;
                if (earlier is not null)
                {
                    // Read first: setting the input's key aside may replace the file in previous.
                    byte[] bytes = File.ReadAllBytes(earlier);
                    string copy = Path.Combine(inDir, Path.GetFileName(earlier));
                    SetAside(inDir, previous, keep: copy);
                    File.WriteAllBytes(copy, bytes);
                    Console.WriteLine(S.Guide.KeyReused);
                    return;
                }
                Console.WriteLine(S.Guide.TypeKey);
                continue;
            }
            if (KeyFile.Parse(line) is { } key)
            {
                // Into the key file that's there (key.txt or key), else key.txt; any other key file is set aside, so
                // there's one key in the input folder.
                string path = KeyFile.Find(inDir) ?? Path.Combine(inDir, S.Files.Key);
                SetAside(inDir, previous, keep: path);
                File.WriteAllText(path, Convert.ToHexString(key).ToLowerInvariant() + Environment.NewLine);
                Console.WriteLine(S.Guide.KeySaved(Path.GetFileName(path)));
                return;
            }
            string chars = string.Concat(line.Where(c => !char.IsWhiteSpace(c)));
            int hex = chars.Count(Uri.IsHexDigit);
            Console.WriteLine(S.Guide.NotAKey(hex, chars.Length - hex));
        }
    }

    /// <summary>Moves every key file in the input folder but <paramref name="keep"/> to input\previous, replacing any there.</summary>
    static void SetAside(string inDir, string previous, string keep)
    {
        foreach (string f in KeyFile.FindAll(inDir).Where(f => !string.Equals(Path.GetFullPath(f), Path.GetFullPath(keep), StringComparison.OrdinalIgnoreCase)).ToList())
        {
            Directory.CreateDirectory(previous);
            File.Move(f, Path.Combine(previous, Path.GetFileName(f)), overwrite: true);
        }
    }

    static bool Works(string keyPath)
    {
        try { KeyFile.Read(keyPath); return true; }
        catch (UserError) { return false; }
    }

    static void BackupStep(string inDir)
    {
        Heading(2, S.Guide.BackupTitle);
        Console.WriteLine(S.Guide.BackupIntro(inDir));
        Console.WriteLine();
        Console.WriteLine(S.Guide.IPhone);
        Console.WriteLine();
        OpenFolder(inDir);
        while (true)
        {
            if (Start.FindBackup(inDir) is { } b)
            {
                Console.WriteLine(S.Guide.BackupFound(b.Name, b.LastWriteTime, S.Guide.Size(b.Length)));
                return;
            }
            Console.Write(S.Guide.PressEnterWhenThere);
            ReadLine();
            if (Start.FindBackup(inDir) is not null) continue;
            var crypt14 = new DirectoryInfo(inDir).GetFiles("*.crypt14").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault();
            Console.WriteLine(crypt14 is null ? S.Guide.BackupMissing : S.Guide.Crypt14(crypt14.Name));
        }
    }

    static void ContactsStep(string inDir, string previous)
    {
        Heading(3, S.Guide.ContactsTitle);
        Console.WriteLine(S.Guide.ContactsIntro);
        Console.WriteLine();
        var earlier = Start.FindVcf(previous);
        while (true)
        {
            if (Start.FindVcf(inDir) is { } vcf)
            {
                Console.WriteLine(S.Guide.ContactsFound(vcf.Name));
                return;
            }
            Console.Write(earlier is null ? S.Guide.ContactsPrompt : S.Guide.ContactsPromptPrevious);
            string answer = ReadLine().Trim().ToLowerInvariant();
            if (answer == S.Guide.SkipLetter)
            {
                Console.WriteLine(S.Guide.ContactsSkipped);
                return;
            }
            if (answer == S.Guide.PreviousLetter && earlier is not null)
                File.Copy(earlier.FullName, Path.Combine(inDir, earlier.Name), overwrite: true);
            else if (Start.FindVcf(inDir) is null)
                Console.WriteLine(S.Guide.ContactsMissing);
        }
    }

    static void NameStep(string inDir, string previous)
    {
        Heading(4, S.Guide.NameTitle);
        string path = Path.Combine(inDir, S.Files.MyName);
        bool kept = Wrapped.MyName(inDir) is not null;
        bool earlier = !kept && Wrapped.MyName(previous) is not null;
        Console.WriteLine(kept ? S.Guide.NameKeep : earlier ? S.Guide.NamePrevious : S.Guide.NameIntro);
        string name = ReadLine().Trim();
        if (name.Length > 0)
        {
            File.WriteAllText(path, name + Environment.NewLine, new UTF8Encoding(false));
            Console.WriteLine(S.Guide.NameSaved(S.Files.MyName));
        }
        else if (earlier)
            File.Copy(Path.Combine(previous, S.Files.MyName), path, overwrite: true);
    }

    /// <summary>Makes analysis.db when it's older than the files, showing each part; a wrong key may be typed again.</summary>
    static void AnalysisStep(string inDir, string outDir, string previous, FileInfo analysis)
    {
        Heading(5, S.Guide.AnalysisTitle);
        var backup = Start.FindBackup(inDir)!;
        while (true)
        {
            var key = new FileInfo(KeyFile.Find(inDir)!);
            var vcf = Start.FindVcf(inDir);
            if (!Start.IsOutOfDate(analysis, key, backup, vcf))
            {
                Console.WriteLine(S.Guide.UpToDate);
                break;
            }
            bool building = false;
            try
            {
                Start.Analyse(key, backup, vcf, analysis, outDir, (part, script) =>
                {
                    switch (part)
                    {
                        case Start.Part.Decrypt:
                            Console.Write(S.Guide.Unlocking(S.Guide.Size(backup.Length)));
                            break;
                        case Start.Part.EmptyTables:
                            Console.WriteLine(S.Guide.Done);
                            Console.Write(S.Guide.LeavingOut);
                            break;
                        case Start.Part.Build:
                            if (!building) { Console.WriteLine(S.Guide.Done); Console.Write(S.Guide.Building + " "); }
                            else Console.Write(", ");
                            Console.Write(S.Guide.Script(script!));
                            building = true;
                            break;
                    }
                });
                Console.WriteLine(S.Guide.BuildDone);
                break;
            }
            catch (WrongKeyError)
            {
                Console.WriteLine();
                Console.WriteLine(S.Guide.WrongKey);
                if (!YesNo(S.Guide.TryKeyAgain, defaultYes: true)) throw;
                AskKey(inDir, previous, offerKept: false);
            }
        }
        Console.WriteLine();
        Start.ShowWhatsIn(analysis.FullName);
    }

    /// <summary>Asks which Wrappeds to make, and makes them: the years newest first, then all time.</summary>
    static List<Wrapped.Result> WrappedsStep(FileInfo analysis, string outDir, string? myName)
    {
        Heading(6, S.Guide.WrappedsTitle);
        var years = Wrapped.YearCounts(analysis.FullName, out DateTime? first);
        years.Reverse();
        if (years.Count == 0 || first is not DateTime firstDay)
        {
            Console.WriteLine(S.Guide.NoMessages);
            return [];
        }
        // Line 0 is all time, then the years, newest first; the newest is ticked.
        string[] labels = [S.Guide.AllTimeItem(firstDay), .. years.Select(y => y.Year.ToString(S.Culture))];
        string[] counts = [S.Guide.Messages(years.Sum(y => y.Messages)), .. years.Select(y => S.Guide.Messages(y.Messages))];
        bool[] ticked = new bool[labels.Length];
        ticked[1] = true;
        if (Keys) Checklist(labels, counts, ticked);
        else Typed(labels, counts, ticked, [.. years.Select(y => y.Year)]);

        var made = new List<Wrapped.Result>();
        foreach (int i in Enumerable.Range(1, labels.Length - 1).Append(0).Where(i => ticked[i]))
        {
            string name = i == 0 ? S.Files.AllTime : labels[i];
            int shown = 0;
            void Status(string what, bool soon)
            {
                string line = S.Guide.Making(name, what);
                if (Console.IsOutputRedirected)
                {
                    if (!soon) Console.WriteLine(line);
                    return;
                }
                Console.Write("\r" + line.PadRight(shown));
                shown = line.Length;
            }
            var r = Wrapped.Write(analysis.FullName, outDir, myName, forYear: i == 0 ? null : years[i - 1].Year, allTime: i == 0,
                                 status: Status);
            if (r is null) continue;
            string done = S.Guide.Making(name, S.Guide.Made(r.People, r.Messages));
            Console.WriteLine(Console.IsOutputRedirected ? done : "\r" + done.PadRight(shown));
            made.Add(r);
        }
        return made;
    }

    /// <summary>A list of boxes to tick: Up and Down move, Space ticks or unticks, A ticks all (or none), Enter ends.</summary>
    static void Checklist(string[] labels, string[] counts, bool[] ticked)
    {
        Console.WriteLine(S.Guide.ChooseWrappeds);
        Console.WriteLine();
        int width = labels.Max(l => l.Length), countWidth = counts.Max(c => c.Length);
        string Line(int i, bool current) =>
            $"{(current ? ">" : " ")} [{(ticked[i] ? "x" : " ")}] {labels[i].PadRight(width)}  {counts[i].PadLeft(countWidth)}";
        int current = Array.IndexOf(ticked, true);
        for (int i = 0; i < labels.Length; i++) Console.WriteLine(Line(i, i == current));
        // Where the list starts once it's on screen, after any scrolling.
        int top = Console.CursorTop - labels.Length;
        Console.CursorVisible = false;
        try
        {
            while (true)
            {
                var key = Console.ReadKey(intercept: true).Key;
                bool warn = false;
                if (key == ConsoleKey.Enter)
                {
                    if (ticked.Any(t => t)) break;
                    warn = true;
                }
                else if (key == ConsoleKey.UpArrow) current = (current + labels.Length - 1) % labels.Length;
                else if (key == ConsoleKey.DownArrow) current = (current + 1) % labels.Length;
                else if (key == ConsoleKey.Spacebar) ticked[current] = !ticked[current];
                else if (key == ConsoleKey.A) Array.Fill(ticked, !ticked.All(t => t));
                for (int i = 0; i < labels.Length; i++)
                {
                    Console.SetCursorPosition(0, top + i);
                    Console.Write(Line(i, i == current));
                }
                // Under the list: the warning, or blanks where it was.
                Console.SetCursorPosition(0, top + labels.Length);
                Console.Write(warn ? S.Guide.NoneTicked : new string(' ', S.Guide.NoneTicked.Length));
            }
        }
        finally
        {
            Console.CursorVisible = true;
        }
        Console.SetCursorPosition(0, top + labels.Length);
        Console.Write(new string(' ', S.Guide.NoneTicked.Length));
        Console.SetCursorPosition(0, top + labels.Length);
    }

    /// <summary>
    /// The list when the input is redirected: one line of years ("2024, 2020-2023"), "all time", or nothing for what's
    /// ticked already.
    /// </summary>
    static void Typed(string[] labels, string[] counts, bool[] ticked, int[] years)
    {
        Console.WriteLine(S.Guide.ChooseTyped);
        int width = labels.Max(l => l.Length), countWidth = counts.Max(c => c.Length);
        for (int i = 0; i < labels.Length; i++) Console.WriteLine($"  {labels[i].PadRight(width)}  {counts[i].PadLeft(countWidth)}");
        while (true)
        {
            string line = ReadLine().Trim();
            if (line.Length == 0) return;
            var chosen = new bool[labels.Length];
            string? wrong = null;
            foreach (string part in line.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (part.Equals(S.Guide.AllTimeWords, StringComparison.OrdinalIgnoreCase)) { chosen[0] = true; continue; }
                if (YearRange(part) is var (from, to))
                {
                    var hit = Enumerable.Range(0, years.Length).Where(i => years[i] >= from && years[i] <= to).ToList();
                    foreach (int i in hit) chosen[i + 1] = true;
                    if (hit.Count > 0) continue;
                }
                wrong = part;
                break;
            }
            if (wrong is null && chosen.Any(c => c))
            {
                Array.Copy(chosen, ticked, ticked.Length);
                return;
            }
            Console.WriteLine(S.Guide.NotInList(wrong ?? line));
        }
    }

    /// <summary>A year, or a range of years in either order ("2020-2023"), as its first and last; null when it's neither.</summary>
    static (int From, int To)? YearRange(string text)
    {
        string[] ends = text.Split('-', StringSplitOptions.TrimEntries);
        return ends.Length is 1 or 2 && int.TryParse(ends[0], out int a) && int.TryParse(ends[^1], out int b)
            ? (Math.Min(a, b), Math.Max(a, b)) : null;
    }

    static void Heading(int n, string title)
    {
        string heading = S.Guide.Step(n, title);
        Console.WriteLine();
        Console.WriteLine(heading);
        Console.WriteLine(new string('-', heading.Length));
    }

    static bool YesNo(string prompt, bool defaultYes)
    {
        Console.Write(prompt);
        string answer = ReadLine().Trim().ToLowerInvariant();
        if (answer.Length == 0) return defaultYes;
        return defaultYes ? !answer.StartsWith(S.Guide.NoLetter, StringComparison.Ordinal)
                          : answer.StartsWith(S.Guide.YesLetter, StringComparison.Ordinal);
    }

    static string ReadLine() => Console.ReadLine() ?? throw new UserError(S.Guide.InputEnded);

    /// <summary>A key press, or a line when the input is redirected; at the end, running out of input is fine.</summary>
    static void WaitForKey(bool atEnd = false)
    {
        if (Keys) Console.ReadKey(intercept: true);
        else if (Console.ReadLine() is null && !atEnd) throw new UserError(S.Guide.InputEnded);
    }

    static bool opened;

    /// <summary>Opens the input folder in Explorer, once, so the backup can be dropped in.</summary>
    static void OpenFolder(string dir)
    {
        if (opened || !Keys || !OperatingSystem.IsWindows()) return;
        opened = true;
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = false }); }
        catch (System.ComponentModel.Win32Exception) { }
    }
}
