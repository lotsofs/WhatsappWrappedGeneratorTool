namespace WaTool;

/// <summary>Putting finished output files in place.</summary>
static class Files
{
    /// <summary>
    /// Moves a finished temp file over its target. Windows refuses when the target is open in another program, which
    /// for a database usually means DB Browser; that gets a plain error instead of a stack trace.
    /// </summary>
    public static void Replace(string tmp, string target)
    {
        try
        {
            File.Move(tmp, target, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new UserError(S.Errors.FileInUse(Path.GetFileName(target)));
        }
    }
}
