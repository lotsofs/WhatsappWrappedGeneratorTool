using System.Text;

namespace WaTool;

/// <summary>
/// Reads names and phone numbers from a .vcf export of a phone's address book (vCard 2.1 or 3.0, as Android
/// writes them, including quoted-printable names). Numbers are matched to WhatsApp's by their last nine digits,
/// which works with and without the country code or trunk zero (06 12345678 and +31 6 12345678 both match).
/// </summary>
static class VCard
{
    /// <summary>How many of a number's last digits are matched; 02_contacts.sql matches on the same 9 (substr(…, -9)).</summary>
    const int MatchDigits = 9;

    /// <summary>Each number with the card's name (FN), and the given and family name from N when it has them.</summary>
    public static List<(string PhoneKey, string Name, string? Given, string? Family)> Read(string path)
    {
        var result = new List<(string, string, string?, string?)>();
        string? name = null, given = null, family = null;
        var phones = new List<string>();

        foreach (string line in Unfold(File.ReadAllLines(path, Encoding.UTF8)))
        {
            int colon = line.IndexOf(':');
            if (colon < 0) continue;
            string head = line[..colon];
            string value = line[(colon + 1)..];
            string prop = head.Split(';')[0].Trim().ToUpperInvariant();
            if (head.Contains("ENCODING=QUOTED-PRINTABLE", StringComparison.OrdinalIgnoreCase))
                value = DecodeQuotedPrintable(value);

            switch (prop)
            {
                case "BEGIN":
                    name = given = family = null;
                    phones.Clear();
                    break;
                case "FN":
                    name = Unescape(value).Trim();
                    break;
                case "N":
                    // N is family;given;additional;prefix;suffix
                    string[] parts = value.Split(';');
                    given = NullIfEmpty(Part(parts, 1));
                    family = NullIfEmpty(Part(parts, 0));
                    if (string.IsNullOrEmpty(name))
                        name = string.Join(' ', new[] { Part(parts, 3), Part(parts, 1), Part(parts, 2), Part(parts, 0), Part(parts, 4) }
                            .Where(p => p.Length > 0));
                    break;
                case "TEL":
                    string digits = new(value.Where(char.IsAsciiDigit).ToArray());
                    if (digits.Length >= MatchDigits) phones.Add(digits[^MatchDigits..]);
                    break;
                case "END":
                    if (!string.IsNullOrWhiteSpace(name))
                        foreach (string key in phones.Distinct()) result.Add((key, name, given, family));
                    name = given = family = null;
                    phones.Clear();
                    break;
            }
        }
        return result;
    }

    static string? NullIfEmpty(string s) => s.Length == 0 ? null : s;

    static string Part(string[] parts, int i) => i < parts.Length ? Unescape(parts[i]).Trim() : "";

    static string Unescape(string s) => s.Replace("\\,", ",").Replace("\\;", ";").Replace("\\n", " ").Replace("\\\\", "\\");

    /// <summary>Joins folded lines: vCard 3.0 folds with a leading space, quoted-printable with a trailing '='.</summary>
    static IEnumerable<string> Unfold(string[] lines)
    {
        var current = new StringBuilder();
        foreach (string line in lines)
        {
            if (current.Length > 0 && (line.StartsWith(' ') || line.StartsWith('\t')))
            {
                current.Append(line, 1, line.Length - 1);
                continue;
            }
            if (current.Length > 0 && current[^1] == '=' && IsQuotedPrintable(current))
            {
                current.Length--;
                current.Append(line);
                continue;
            }
            if (current.Length > 0) yield return current.ToString();
            current.Clear().Append(line);
        }
        if (current.Length > 0) yield return current.ToString();
    }

    static bool IsQuotedPrintable(StringBuilder line)
    {
        string s = line.ToString();
        int colon = s.IndexOf(':');
        return colon > 0 && s[..colon].Contains("QUOTED-PRINTABLE", StringComparison.OrdinalIgnoreCase);
    }

    static string DecodeQuotedPrintable(string s)
    {
        var bytes = new List<byte>();
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '=' && i + 2 < s.Length && Uri.IsHexDigit(s[i + 1]) && Uri.IsHexDigit(s[i + 2]))
            {
                bytes.Add(Convert.ToByte(s.Substring(i + 1, 2), 16));
                i += 2;
            }
            else
            {
                bytes.AddRange(Encoding.UTF8.GetBytes(s[i].ToString()));
            }
        }
        return Encoding.UTF8.GetString(bytes.ToArray());
    }
}
