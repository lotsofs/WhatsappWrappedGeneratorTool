using System.Text;

namespace WaTool;

/// <summary>
/// Reads the backup's key from a text file holding the 64 hex digits WhatsApp showed when backup encryption was turned
/// on. Errors never include the file's contents.
/// </summary>
static class KeyFile
{
    const int KeyLength = 32;

    /// <summary>The names a key file may have in the input folder: first the one the guide saves a typed key under.</summary>
    static readonly string[] Names = [S.Files.Key, "key"];

    /// <summary>The key file in <paramref name="dir"/>, under any of its accepted names, or null.</summary>
    public static string? Find(string dir) => FindAll(dir).FirstOrDefault();

    /// <summary>Every key file in <paramref name="dir"/>, the one <see cref="Find"/> picks first.</summary>
    public static IEnumerable<string> FindAll(string dir) => Names.Select(n => Path.Combine(dir, n)).Where(File.Exists);

    public static byte[] Read(string path)
    {
        if (!File.Exists(path))
            throw new UserError(S.Errors.KeyNotFound(path));
        byte[] raw = File.ReadAllBytes(path);
        return Parse(Encoding.ASCII.GetString(raw)) ?? throw new UserError(S.Errors.NotAKey(path, raw.Length));
    }

    /// <summary>The key in 64 hex digits, spaces and line breaks allowed; null when it isn't one.</summary>
    public static byte[]? Parse(string text)
    {
        string hex = string.Concat(text.Where(ch => !char.IsWhiteSpace(ch)));
        return hex.Length == KeyLength * 2 && hex.All(Uri.IsHexDigit) ? Convert.FromHexString(hex) : null;
    }
}
