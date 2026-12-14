using System.Diagnostics;

namespace WaTool;

/// <summary>
/// Decrypts a WhatsApp backup into msgstore.db by running crypt15-decrypt (the git submodule in lib\), whose
/// crypt15.exe the build puts in a crypt15-decrypt folder beside this exe. The key goes to it as the key file's path,
/// never as its digits, so it stays out of the process list; what it prints isn't shown, apart from its error.
/// </summary>
static class Crypt15
{
    // Its exit codes: 0 decrypted, 3 the key is wrong (or the file damaged); anything else is an error it explains.
    const int Ok = 0, WrongKey = 3;

    /// <summary>Decrypts <paramref name="inPath"/> into <paramref name="outPath"/>, which changes only if it all works.</summary>
    /// <param name="keyPath">The key file, already checked with <see cref="KeyFile.Read"/>.</param>
    public static void Decrypt(string keyPath, string inPath, string outPath)
    {
        if (!File.Exists(inPath))
            throw new UserError(S.Errors.BackupNotFound(inPath));
        string exe = Path.Combine(AppContext.BaseDirectory, S.Files.DecrypterFolder, S.Files.Decrypter);
        if (!File.Exists(exe))
            throw new UserError(S.Errors.NoDecrypter(exe));

        string tmp = outPath + ".tmp";
        try
        {
            var (exit, stdout, stderr) = Run(exe, "--key-file", Path.GetFullPath(keyPath), "--force",
                                             Path.GetFullPath(inPath), Path.GetFullPath(tmp));
            if (exit == WrongKey)
                throw new WrongKeyError();
            if (exit != Ok)
                throw new UserError(S.Errors.DecryptFailed(ErrorLine(stderr) ?? S.Errors.DecrypterExit(exit)));
            // It writes a file that isn't a database too, and warns.
            if (stdout.Contains("not an SQLite database", StringComparison.Ordinal))
                throw new UserError(S.Errors.NotADatabase);
            Files.Replace(tmp, outPath);
        }
        finally
        {
            File.Delete(tmp);
        }
    }

    static (int Exit, string Stdout, string Stderr) Run(string exe, params string[] args)
    {
        var start = new ProcessStartInfo(exe)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (string a in args) start.ArgumentList.Add(a);

        using var p = Process.Start(start)!;
        // Both read at once, so neither pipe fills up and stalls it.
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEndAsync();
        p.WaitForExit();
        return (p.ExitCode, stdout.Result, stderr.Result);
    }

    /// <summary>Its first error line, without the "error: " in front; null when it printed none.</summary>
    static string? ErrorLine(string stderr)
    {
        string? line = stderr.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        const string prefix = "error: ";
        return line is not null && line.StartsWith(prefix, StringComparison.Ordinal) ? line[prefix.Length..] : line;
    }
}
