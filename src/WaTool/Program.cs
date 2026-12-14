using WaTool;

// Where the files are: inputs (key, backups, .vcf, myName.txt) in input\ and outputs (decrypted databases,
// analysis.db, the Wrappeds) in output\, both in the folder named by WATOOL_DATA (wa.cmd and F5 point it at the repo's
// data\), else in the exe's own folder, as a user who was sent the exe sees it. Full paths, as they're shown.
string baseDir = Path.GetFullPath(Environment.GetEnvironmentVariable("WATOOL_DATA") is { Length: > 0 } d ? d : AppContext.BaseDirectory);
string inDir = Path.Combine(baseDir, S.Files.InputFolder);
string outDir = Path.Combine(baseDir, S.Files.OutputFolder);
string In(string name) => Path.Combine(inDir, name);
string Out(string name) => Path.Combine(outDir, name);
string Key() => KeyFile.Find(inDir) ?? In(S.Files.Key);

bool needsReading = false; // a message to read before the window closes: the list of files to add
bool guided = false;       // the guide waited for a key at its end itself
int exitCode = Run();
if (!guided) ConsoleWindow.PauseIfItWillClose(needsReading || exitCode != 0);
return exitCode;

int Run()
{
    try
    {
        // No command (a double-click): in a window someone can type in, the guide; else say which files to put in
        // input\, or make analysis.db and show what's in it.
        string command = args.Length > 0 ? args[0].ToLowerInvariant() : "";
        var rest = args.Skip(1).ToList();
        switch (command)
        {
            case "" when Guide.Wanted:
                guided = true;
                return Guide.Run(inDir, outDir) ? 0 : 1;
            case "":
                needsReading = !Start.Run(inDir, outDir);
                break;
            case "decrypt":
            {
                if (rest.Count > 3) throw new UserError(S.Cli.DecryptArguments);
                string key = rest.ElementAtOrDefault(0) ?? Key();
                string input = rest.ElementAtOrDefault(1) ?? In(Start.Backup);
                string output = rest.ElementAtOrDefault(2) ?? (rest.Count >= 2 ? DefaultOutput(input) : Out(S.Files.Decrypted));
                Decrypt(key, input, output);
                break;
            }
            case "build":
            {
                var opts = Options(rest, "--msgstore", "--wadb", "--vcf", "--out");
                string msgstore = opts.GetValueOrDefault("--msgstore") ?? Out(S.Files.Decrypted);
                string? waDb = opts.GetValueOrDefault("--wadb");
                string? vcf = opts.GetValueOrDefault("--vcf") ?? Start.FindVcf(inDir)?.FullName;
                string output = opts.GetValueOrDefault("--out") ?? Out(S.Files.Analysis);
                Build(msgstore, waDb, vcf, output);
                break;
            }
            case "wrapped":
            {
                var opts = Options(rest, "--year", "--analysis", "--out");
                string? yearOption = opts.GetValueOrDefault("--year");
                bool allTime = string.Equals(yearOption, "all", StringComparison.OrdinalIgnoreCase);
                int? year = yearOption is { } y && !allTime
                    ? int.TryParse(y, out int n) && n >= Wrapped.FirstYear ? n : throw new UserError(S.Cli.BadYear(y, Wrapped.FirstYear))
                    : null;
                string analysis = opts.GetValueOrDefault("--analysis") ?? Out(S.Files.Analysis);
                if (!File.Exists(analysis)) throw new UserError(S.Cli.AnalysisNotFound(analysis));
                string folder = opts.GetValueOrDefault("--out") ?? Path.GetDirectoryName(Path.GetFullPath(analysis))!;
                var result = Wrapped.Write(analysis, folder, Wrapped.MyName(inDir), year, allTime) ?? throw new UserError(S.Cli.NoDatedMessages);
                Console.WriteLine(S.Cli.WrappedWritten(result.Name, result.People, result.Messages, result.Folder));
                break;
            }
            case "update":
            {
                if (rest.Count > 0) throw new UserError(S.Cli.UpdateArguments);
                if (Start.FindBackup(inDir) is null)
                    throw new UserError(S.Cli.NoBackupYet(inDir));
                Decrypt(Key(), In(Start.Backup), Out(S.Files.Decrypted));
                Build(Out(S.Files.Decrypted), null, Start.FindVcf(inDir)?.FullName, Out(S.Files.Analysis));
                break;
            }
            default:
                Console.WriteLine(S.Cli.Usage);
                return command is "help" or "-h" or "--help" or "/?" ? 0 : 1;
        }
        return 0;
    }
    catch (UserError e)
    {
        Console.Error.WriteLine(S.Cli.Error(e.Message));
        return 1;
    }
}

void Decrypt(string key, string input, string output)
{
    Console.WriteLine(S.Cli.Decrypting(input, output));
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
    KeyFile.Read(key);
    var (tables, removed) = Start.Decrypt(key, input, output, part =>
    {
        if (part == Start.Part.EmptyTables) Console.WriteLine(S.Cli.Decrypted(new FileInfo(output).Length / 1048576.0));
    });
    Console.WriteLine(S.Cli.WithoutEmptyTables(Path.GetFileName(EmptyTables.CopyPath(output)), tables - removed, tables));
}

void Build(string msgstore, string? waDb, string? vcf, string output)
{
    Console.WriteLine(S.Cli.Building(output, msgstore, waDb, vcf));
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
    Builder.Build(msgstore, waDb, vcf, output);
}

static string DefaultOutput(string input) =>
    input.EndsWith(".crypt15", StringComparison.OrdinalIgnoreCase) ? input[..^".crypt15".Length] : input + ".db";

static Dictionary<string, string> Options(List<string> args, params string[] names)
{
    var result = new Dictionary<string, string>();
    for (int i = 0; i < args.Count; i++)
    {
        if (!names.Contains(args[i]))
            throw new UserError(S.Cli.UnknownOption(args[i], names));
        if (i + 1 >= args.Count)
            throw new UserError(S.Cli.NeedsPath(args[i]));
        result[args[i]] = args[++i];
    }
    return result;
}
