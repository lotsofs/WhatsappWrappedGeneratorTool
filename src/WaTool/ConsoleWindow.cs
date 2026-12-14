using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WaTool;

/// <summary>
/// Keeps a message readable when wa runs in a console window of its own: double-clicked in Explorer, or started by
/// the debugger (F5). Those windows close the moment the program ends, so after an error or a list of files to add it
/// waits for a key first; a run that went fine closes right away, except under the debugger. From a terminal it never
/// waits.
/// </summary>
static class ConsoleWindow
{
    /// <param name="needsReading">An error or a list of files to add is on screen.</param>
    public static void PauseIfItWillClose(bool needsReading)
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected) return;
        if (!needsReading && !Debugger.IsAttached) return;
        if (!Debugger.IsAttached && !OwnsConsole()) return;
        Console.WriteLine();
        Console.Write(S.Cli.PressAnyKeyToClose);
        Console.ReadKey(intercept: true);
    }

    /// <summary>True when no other process (such as cmd or PowerShell) shares this console: Windows made it for wa.</summary>
    static bool OwnsConsole()
    {
        if (!OperatingSystem.IsWindows()) return false;
        var ids = new uint[2];
        return GetConsoleProcessList(ids, (uint)ids.Length) == 1;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern uint GetConsoleProcessList(uint[] processList, uint processCount);
}
