using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace WaTool;

/// <summary>Splits message text into words and emoji, for the word and emoji counts in the Wrapped.</summary>
static partial class TextStats
{
    /// <summary>
    /// The words of a text, lower-case. A word is a run of letters, digits and inner apostrophes ("don't", "zo'n")
    /// with at least one letter, so numbers and emoji aren't words. Links are left out.
    /// </summary>
    public static IEnumerable<string> Words(string text)
    {
        foreach (Match m in Word().Matches(Link().Replace(text, " ")))
        {
            string w = m.Value.Replace('’', '\'').ToLowerInvariant();
            if (w.Any(char.IsLetter)) yield return w;
        }
    }

    /// <summary>
    /// The emoji of a text, one per grapheme (so a family 👨‍👩‍👧 or a flag is one), each as (key, as written). The key
    /// leaves out the emoji-style marker U+FE0F, so ❤ and ❤️ count as one; skin tones stay apart.
    /// </summary>
    public static IEnumerable<(string Key, string Shown)> Emoji(string text)
    {
        var e = StringInfo.GetTextElementEnumerator(text);
        while (e.MoveNext())
        {
            string g = e.GetTextElement();
            if (!IsEmoji(g)) continue;
            string key = g.Replace("\uFE0F", "");
            if (key.Length > 0) yield return (key, g);
        }
    }

    static bool IsEmoji(string grapheme)
    {
        int first = Rune.GetRuneAt(grapheme, 0).Value;
        return first is >= 0x1F000 and <= 0x1FAFF or >= 0x2600 and <= 0x27BF or >= 0x2300 and <= 0x23FF
                     or >= 0x2B00 and <= 0x2BFF
            || grapheme.Contains('\uFE0F');
    }

    [GeneratedRegex(@"[\p{L}\p{M}\p{N}]+(?:['’][\p{L}\p{M}\p{N}]+)*")]
    private static partial Regex Word();

    [GeneratedRegex(@"\b(?:https?://|www\.)\S+", RegexOptions.IgnoreCase)]
    private static partial Regex Link();
}
