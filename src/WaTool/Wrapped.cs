using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;

namespace WaTool;

/// <summary>
/// "WhatsApp Wrapped 2026" (or "All Time") beside analysis.db. In its People folder, one text file per contact with
/// the period's numbers for the user's 1-on-1 chat with them, and a picture card (WrappedCard.cs) beside each. The
/// text file covers:
/// <list type="bullet">
/// <item>the messages with text exchanged (text messages, captions, polls, contact cards: see <see cref="WithText"/>),
/// the change from the year before, and their rank among all contacts;</item>
/// <item>who sent what share, and the media sent each way;</item>
/// <item>each person's words (average and longest message) and top emoji;</item>
/// <item>the busiest day and longest streak, and messages per month and per hour;</item>
/// <item>the last messages of the chat.</item>
/// </list>
/// At the top of the folder are the charts (WrappedCharts.cs), the card of everyone and a page with them all
/// (WrappedPage.cs). The files hold names and message text, so only counts are ever printed.
/// </summary>
static partial class Wrapped
{
    /// <param name="Name">"2026", or "All Time".</param>
    /// <param name="People">How many people have a card and a text file.</param>
    /// <param name="Folder">The charts, with the per-person files in its People folder.</param>
    public sealed record Result(string Name, int People, long Messages, string Folder);

    /// <summary>
    /// What a Wrapped covers: a calendar year from 1 January to its last message (or 31 December), or all time, from
    /// the first counted message to the newest. Months are numbered from 1 for the start's month.
    /// </summary>
    sealed record Period(DateTime Start, DateTime LastDay, bool AllTime)
    {
        public int Year => LastDay.Year;
        /// <summary>The end for queries: 1 January after the last day's year.</summary>
        public DateTime End => new(LastDay.Year + 1, 1, 1);
        /// <summary>The start and end as the queries compare them with sent_at.</summary>
        public string From => Start.ToString("yyyy-MM-dd", En);
        public string To => End.ToString("yyyy-MM-dd", En);
        /// <summary>"2026", or "All Time": in the folder's name and titles.</summary>
        public string Name => S.Wrapped.Name(AllTime, Year);
        /// <summary>A year has 12 months, all time as many as from the start's month to the last day's.</summary>
        public int Months => AllTime ? MonthIndex(LastDay.Year, LastDay.Month) : 12;
        public int MonthIndex(int year, int month) => (year - Start.Year) * 12 + month - Start.Month + 1;
        public DateTime MonthStart(int index) => new DateTime(Start.Year, Start.Month, 1).AddMonths(index - 1);
        /// <summary>The period stops before the year's end (always for all time): the small print says up to when.</summary>
        public bool UpToLastDay => AllTime || LastDay < new DateTime(Year, 12, 31);
        /// <summary>The small print under a card or chart: what was counted, and over which days.</summary>
        public string Counted(string mine, bool oneChat) => S.Wrapped.Counted(mine, oneChat, AllTime, Start, Year, LastDay, UpToLastDay);
        /// <summary>A day as dates are shown: in a year's format, or for all time with the year.</summary>
        public string Day(DateTime day, string yearFormat = S.Dates.DayMonth, string allTimeFormat = S.Dates.Long) =>
            day.ToString(AllTime ? allTimeFormat : yearFormat, S.Culture);
    }

    /// <summary>
    /// For text that programs read: dates in queries, file names, numbers inside an SVG. What people read is written in
    /// <see cref="S.Culture"/>.
    /// </summary>
    static readonly CultureInfo En = CultureInfo.InvariantCulture;

    /// <summary>The first year counted: WhatsApp began in 2009, so anything older has a wrong date.</summary>
    public const int FirstYear = 2009;
    static readonly string WhatsAppBegan = $"{FirstYear}-01-01";

    /// <summary>
    /// FROM and WHERE for the messages of 1-on-1 chats with a known contact, m being the message and c its chat; more
    /// conditions follow with AND.
    /// </summary>
    const string OneOnOne = "messages m JOIN chats c ON c.id = m.chat_id WHERE c.kind = 'individual' AND c.contact_id IS NOT NULL";

    /// <summary>
    /// Which messages count: every message with text but system messages, so text messages, captions (on photos,
    /// videos, gifs, files), contact cards, polls and the like. A document's file name isn't text (the build moves it to
    /// media_name), and the second copy WhatsApp keeps of a photo or video (copy_of_id) would count its caption twice.
    /// </summary>
    const string WithText = "m.text IS NOT NULL AND m.type <> 'system' AND m.copy_of_id IS NULL";

    // The text files: the longest bar in their bar charts (in characters), how many emoji and last messages they show,
    // and the width of a last message's date and time (S.Dates.Stamp).
    const int TextBarWidth = 30, TopEmoji = 10, LastCount = 10, StampWidth = 17;

    /// <summary>A contact's name as a column heading in the text files, cut to 15 characters.</summary>
    static string ColumnName(string name) => name.Length > 15 ? name[..15] : name;

    /// <summary>The days of the week from Monday, as the card's weekday chart and the calendar's rows show them.</summary>
    static readonly DayOfWeek[] MondayFirst =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];

    /// <summary>A day's place in <see cref="MondayFirst"/>: 0 for Monday.</summary>
    static int WeekdayIndex(DateTime day) => ((int)day.DayOfWeek + 6) % 7;

    /// <summary>Media message types, with how a file names them. Second copies (copy_of_id) are left out.</summary>
    static readonly (string Type, string Label)[] MediaKinds =
        [("image", S.Txt.MediaPhotos), ("video", S.Txt.MediaVideos), ("audio", S.Txt.MediaAudio), ("sticker", S.Txt.MediaStickers),
         ("gif", S.Txt.MediaGifs), ("document", S.Txt.MediaFiles), ("video note", S.Txt.MediaVideoNotes),
         ("view-once image", S.Txt.MediaViewOncePhotos), ("view-once video", S.Txt.MediaViewOnceVideos)];

    /// <summary>The kinds of <see cref="Kind"/>, in the order the breakdown lists them when their counts tie.</summary>
    static readonly string[] KindOrder =
        [S.Txt.KindText, S.Txt.KindPhotoCaption, S.Txt.KindVideoCaption, S.Txt.KindGifCaption, S.Txt.KindFileCaption,
         S.Txt.KindViewOncePhotoCaption, S.Txt.KindViewOnceVideoCaption, S.Txt.KindContactCard, S.Txt.KindPoll,
         S.Txt.KindVideoNote, S.Txt.KindOther];

    /// <summary>What a counted message is, by its messages.type, for the breakdown in each file.</summary>
    static string Kind(string type) => type switch
    {
        "text" => S.Txt.KindText,
        "image" => S.Txt.KindPhotoCaption,
        "video" => S.Txt.KindVideoCaption,
        "gif" => S.Txt.KindGifCaption,
        "document" => S.Txt.KindFileCaption,
        "view-once image" => S.Txt.KindViewOncePhotoCaption,
        "view-once video" => S.Txt.KindViewOnceVideoCaption,
        "poll" => S.Txt.KindPoll,
        "video note" => S.Txt.KindVideoNote,
        _ when IsContactCard(type) => S.Txt.KindContactCard,
        _ => S.Txt.KindOther,
    };

    /// <summary>A contact card, or several in one message: its text is the card's name, not something anyone typed.</summary>
    static bool IsContactCard(string type) => type is "contact card" or "contact cards";

    sealed class Counts(int months)
    {
        public readonly long[] Them = new long[months + 1]; // by month of the period (Period.MonthIndex), from 1
        public readonly long[] Me = new long[months + 1];
        public long PreviousYear;
        public readonly Dictionary<string, long> ByKind = []; // in the year, see Kind
        public readonly Dictionary<string, (long Them, long Me)> Media = []; // in the year, see MediaKinds
        public readonly List<Line> Last = []; // the chat's last messages up to the year's end, oldest first
        public readonly Side TheirSide = new(), MySide = new(); // words and emoji in the year
        public readonly Dictionary<DateTime, (long Them, long Me)> Days = []; // counted messages per day in the year
        public readonly long[] TheirHours = new long[24], MyHours = new long[24]; // counted messages per hour of the day in the year
        public long Total => Them.Sum() + Me.Sum();
    }

    /// <summary>Everyone's counts added together, as if they were one contact: for the card of everyone.</summary>
    static Counts Together(IEnumerable<(string Name, Counts C)> all, int months)
    {
        var t = new Counts(months);
        void Add(Side to, Side from, string who)
        {
            to.Messages += from.Messages;
            to.Words += from.Words;
            if (from.Longest > to.Longest || (from.Longest == to.Longest && from.Longest >= 0 && from.LongestAt < to.LongestAt))
                (to.Longest, to.LongestAt, to.LongestBy) = (from.Longest, from.LongestAt, who);
            foreach (var (key, n) in from.EmojiCounts) to.EmojiCounts[key] = to.EmojiCounts.GetValueOrDefault(key) + n;
            foreach (var (key, shown) in from.EmojiShown) to.EmojiShown.TryAdd(key, shown);
        }
        foreach (var (name, c) in all)
        {
            for (int m = 0; m <= months; m++) { t.Them[m] += c.Them[m]; t.Me[m] += c.Me[m]; }
            for (int h = 0; h < 24; h++) { t.TheirHours[h] += c.TheirHours[h]; t.MyHours[h] += c.MyHours[h]; }
            t.PreviousYear += c.PreviousYear;
            foreach (var (kind, n) in c.ByKind) t.ByKind[kind] = t.ByKind.GetValueOrDefault(kind) + n;
            foreach (var (type, (them, me)) in c.Media)
            {
                var (a, b) = t.Media.GetValueOrDefault(type);
                t.Media[type] = (a + them, b + me);
            }
            foreach (var (day, (them, me)) in c.Days)
            {
                var (a, b) = t.Days.GetValueOrDefault(day);
                t.Days[day] = (a + them, b + me);
            }
            Add(t.TheirSide, c.TheirSide, name);
            Add(t.MySide, c.MySide, name);
        }
        return t;
    }

    /// <summary>One person's words and emoji in the year.</summary>
    sealed class Side
    {
        public long Messages, Words; // messages with text but contact cards, and the words in them
        public long Longest = -1;
        public DateTime LongestAt;
        public string? LongestBy; // on the card of everyone: whose chat the longest message was in (by them, or to them)
        public readonly Dictionary<string, long> EmojiCounts = new(StringComparer.Ordinal);
        public readonly Dictionary<string, string> EmojiShown = new(StringComparer.Ordinal); // as first written
    }

    /// <summary>One of a chat's last messages, for the end of the text file.</summary>
    sealed record Line(DateTime At, bool FromMe, string Type, string? Text, string? FileName);

    /// <summary>The user's own name for the cards and charts: the first non-empty line of input\myName.txt, else null.</summary>
    public static string? MyName(string inDir)
    {
        string path = Path.Combine(inDir, S.Files.MyName);
        if (!File.Exists(path)) return null;
        return File.ReadLines(path).Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0);
    }

    /// <summary>The years with counted messages (from 2009, when WhatsApp began), oldest first.</summary>
    public static List<int> Years(string analysisPath) => [.. YearCounts(analysisPath, out _).Select(y => y.Year)];

    /// <summary>The years with counted messages and how many each has, oldest first; and the first counted day.</summary>
    public static List<(int Year, long Messages)> YearCounts(string analysisPath, out DateTime? firstDay)
    {
        using var db = Db.Open(analysisPath, readOnly: true);
        var years = new List<(int, long)>();
        DateTime? first = null;
        Db.ForEachRow(db, $"""
            SELECT CAST(strftime('%Y', m.sent_at) AS INTEGER), COUNT(*), MIN(m.sent_at)
            FROM {OneOnOne} AND {WithText} AND m.sent_at >= '{WhatsAppBegan}'
            GROUP BY 1 ORDER BY 1
            """, r =>
        {
            years.Add((r.GetInt32(0), r.GetInt64(1)));
            first ??= DateTime.Parse(r.GetString(2), En).Date;
        });
        firstDay = first;
        return years;
    }

    /// <param name="forYear">An earlier year to write instead of the newest message's; it then runs to 31 December.</param>
    /// <param name="allTime">Write the all-time Wrapped instead, from the first counted message to the newest.</param>
    /// <param name="status">Told what it's working on, in words for the user; true when the next one soon replaces it
    /// (the count of cards written).</param>
    /// <returns>What was written, or null when analysis.db has no dated (or, for all time, counted) messages.</returns>
    public static Result? Write(string analysisPath, string outDir, string? myName = null, int? forYear = null, bool allTime = false,
                                Action<string, bool>? status = null)
    {
        status?.Invoke(S.Guide.Counting, false);
        using var db = Db.Open(analysisPath, readOnly: true);
        if (FindPeriod(db, forYear, allTime) is not { } p) return null;
        var counts = ReadCounts(db, p);
        ReadMedia(db, p, counts);
        ReadLastLines(db, p, counts);
        ReadWordsAndDays(db, p, counts);
        var names = ReadNames(db);
        var identities = Identities(db);
        var (daysThis, daysBefore) = ReadDays(db, p);

        var ranked = counts.Where(kv => kv.Value.Total > 0).OrderByDescending(kv => kv.Value.Total).ToList();
        // The charts at the top of the folder, the per-person files in People.
        string folder = Path.Combine(Path.GetFullPath(outDir), S.Files.Wrapped(p.Name));
        string people = Path.Combine(folder, S.Files.People);
        Directory.CreateDirectory(people);
        ClearOldFiles(folder, people);

        var usedFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int rankWidth = ranked.Count.ToString(En).Length;
        long messages = 0;
        var pageCards = new List<PageSvg>();
        foreach (var (contact, c) in ranked)
        {
            status?.Invoke(S.Guide.Cards(pageCards.Count + 1, ranked.Count), true);
            int rank = 1 + ranked.Count(other => other.Value.Total > c.Total); // ties share a rank
            string name = names.Name.GetValueOrDefault(contact, S.Files.Unknown);
            string text = Report(name, identities.GetValueOrDefault(contact), c, p, rank, ranked.Count);
            // "007 Alice.txt" and "007 Alice.svg": the rank first, padded with zeros, so the folder sorts by rank.
            string fileName = FileName($"{rank.ToString(En).PadLeft(rankWidth, '0')} {name}", usedFileNames);
            File.WriteAllText(Path.Combine(people, fileName + ".txt"), text, new UTF8Encoding(true));
            string card = Card(names.Shown(contact), myName, c, p, rank, fullHeader: names.Full.ContainsKey(contact),
                               firstName: names.First.GetValueOrDefault(contact));
            pageCards.Add(SaveSvg(folder, fileName, card, subfolder: S.Files.People));
            messages += c.Total;
        }
        if (ranked.Count > 0)
        {
            // Names on the charts and the card of everyone: first names, with a last-name initial where two share one.
            var labels = ShortNames([.. ranked.Select(kv => names.Shown(kv.Key))], [.. ranked.Select(kv => names.First.GetValueOrDefault(kv.Key))]);
            var label = ranked.Select((kv, i) => (kv.Key, labels[i])).ToDictionary(x => x.Key, x => x.Item2);
            // A card like the people's, with everyone together as the other person; PreviousYear counts every contact
            // with messages last year, also those with none this year (who have no label, but no longest message
            // either, so their name is never shown).
            string together = Card(S.Card.EveryoneName, myName,
                                   Together(counts.Select(kv => (label.GetValueOrDefault(kv.Key, ""), kv.Value)), p.Months), p, rank: null);
            var pageCharts = new List<PageSvg> { SaveSvg(folder, S.Files.Everyone, together) };
            WriteCharts(folder, MakeChartData([.. ranked.Select(kv => (names.Shown(kv.Key), kv.Value))], labels, myName, p, daysThis, daysBefore),
                        pageCharts, status);
            // One page with them all.
            status?.Invoke(S.Guide.Page, false);
            File.WriteAllText(Path.Combine(folder, S.Files.WrappedPage(p.Name)),
                Page(p, S.Possessive(myName is null ? null : FirstName(myName)), pageCharts, pageCards), Utf8NoBom);
        }
        return new Result(p.Name, ranked.Count, messages, folder);
    }

    /// <summary>
    /// Deletes the text files, SVGs and PNGs an earlier run left in the folders, so people no longer in the period and
    /// files under an old rank don't stay behind.
    /// </summary>
    static void ClearOldFiles(params string[] folders)
    {
        foreach (string folder in folders)
            foreach (string pattern in new[] { "*.txt", "*.svg", "*.png" })
                foreach (string old in Directory.GetFiles(folder, pattern))
                    File.Delete(old);
    }

    /// <summary>
    /// The newest message's year, up to its last message; or <paramref name="forYear"/> up to 31 December; or all time,
    /// from the first counted message. Null when no message has a date, or for all time none counts.
    /// </summary>
    static Period? FindPeriod(SqliteConnection db, int? forYear, bool allTime)
    {
        if (Db.Scalar(db, "SELECT MAX(sent_at) FROM messages") is not string newest) return null;
        DateTime lastDay = DateTime.Parse(newest, En);
        if (forYear is int y && y != lastDay.Year)
        {
            if (y > lastDay.Year) throw new UserError(S.Errors.NoWrappedYet(lastDay.Year, y));
            lastDay = new DateTime(y, 12, 31);
        }
        DateTime start = new(lastDay.Year, 1, 1);
        if (allTime)
        {
            if (Db.Scalar(db, $"SELECT MIN(m.sent_at) FROM {OneOnOne} AND {WithText} AND m.sent_at >= '{WhatsAppBegan}'") is not string first)
                return null;
            start = DateTime.Parse(first, En).Date;
        }
        return new Period(start, lastDay, allTime);
    }

    /// <summary>Per contact with counted messages: how many per month of the period and per kind, and last year's total.</summary>
    static Dictionary<long, Counts> ReadCounts(SqliteConnection db, Period p)
    {
        var counts = new Dictionary<long, Counts>();
        Db.ForEachRow(db, $"""
            SELECT c.contact_id,
                   CAST(strftime('%Y', m.sent_at) AS INTEGER),
                   CAST(strftime('%m', m.sent_at) AS INTEGER),
                   m.from_me,
                   m.type,
                   COUNT(*)
            FROM {OneOnOne} AND {WithText} AND m.sent_at >= $from AND m.sent_at < $to
            GROUP BY 1, 2, 3, 4, 5
            """, r =>
        {
            long contact = r.GetInt64(0);
            if (!counts.TryGetValue(contact, out var c)) counts[contact] = c = new Counts(p.Months);
            long n = r.GetInt64(5);
            if (!p.AllTime && r.GetInt32(1) != p.Year) { c.PreviousYear += n; return; }
            int month = p.MonthIndex(r.GetInt32(1), r.GetInt32(2));
            if (r.GetInt64(3) == 1) c.Me[month] += n;
            else c.Them[month] += n;
            string kind = Kind(r.GetString(4));
            c.ByKind[kind] = c.ByKind.GetValueOrDefault(kind) + n;
        },
        // A year, and last year's total; all time from its start.
        ("$from", p.AllTime ? p.From : $"{p.Year - 1}-01-01"), ("$to", p.To));
        return counts;
    }

    /// <summary>The media sent each way in the period. Second copies (copy_of_id) are left out.</summary>
    static void ReadMedia(SqliteConnection db, Period p, Dictionary<long, Counts> counts) =>
        Db.ForEachRow(db, $"""
            SELECT c.contact_id, m.type, m.from_me, COUNT(*)
            FROM {OneOnOne}
              AND m.type IN ({string.Join(", ", MediaKinds.Select(k => $"'{k.Type}'"))}) AND m.copy_of_id IS NULL
              AND m.sent_at >= $from AND m.sent_at < $to
            GROUP BY 1, 2, 3
            """, r =>
        {
            if (!counts.TryGetValue(r.GetInt64(0), out var c)) return; // no file without messages with text
            var (them, me) = c.Media.GetValueOrDefault(r.GetString(1));
            long n = r.GetInt64(3);
            c.Media[r.GetString(1)] = r.GetInt64(2) == 1 ? (them, me + n) : (them + n, me);
        }, ("$from", p.From), ("$to", p.To));

    /// <summary>
    /// The last messages of each 1-on-1 chat (all of a contact's chats together) up to the period's end. System
    /// messages, album headers and second copies are left out: they repeat or say nothing of their own.
    /// </summary>
    static void ReadLastLines(SqliteConnection db, Period p, Dictionary<long, Counts> counts) =>
        Db.ForEachRow(db, $"""
            SELECT contact_id, sent_at, from_me, type, text, media_name FROM (
              SELECT c.contact_id, m.sent_at, m.from_me, m.type, m.text, m.media_name,
                     ROW_NUMBER() OVER (PARTITION BY c.contact_id ORDER BY m.sent_at DESC, m.sent_at_ms DESC, m.id DESC) AS n
              FROM {OneOnOne} AND m.sent_at IS NOT NULL
                AND m.type NOT IN ('system', 'album') AND m.copy_of_id IS NULL
                AND m.sent_at < $to)
            WHERE n <= {LastCount}
            ORDER BY contact_id, n DESC
            """, r =>
        {
            if (counts.TryGetValue(r.GetInt64(0), out var c))
                c.Last.Add(new Line(DateTime.Parse(r.GetString(1), En), r.GetInt64(2) == 1, r.GetString(3),
                                    r.GetStringOrNull(4), r.GetStringOrNull(5)));
        }, ("$to", p.To));

    /// <summary>
    /// The period's counted messages one by one: words, emoji, days and hours. A contact card's text is the card's
    /// name, not something anyone typed, so it counts for days and hours but not for words and emoji.
    /// </summary>
    static void ReadWordsAndDays(SqliteConnection db, Period p, Dictionary<long, Counts> counts) =>
        Db.ForEachRow(db, $"""
            SELECT c.contact_id, m.sent_at, m.from_me, m.type, m.text
            FROM {OneOnOne} AND {WithText} AND m.sent_at >= $from AND m.sent_at < $to
            ORDER BY m.sent_at, m.id
            """, r =>
        {
            if (!counts.TryGetValue(r.GetInt64(0), out var c)) return;
            DateTime at = DateTime.Parse(r.GetString(1), En);
            bool fromMe = r.GetInt64(2) == 1;
            var (them, me) = c.Days.GetValueOrDefault(at.Date);
            c.Days[at.Date] = fromMe ? (them, me + 1) : (them + 1, me);
            (fromMe ? c.MyHours : c.TheirHours)[at.Hour]++;
            if (IsContactCard(r.GetString(3))) return;

            var side = fromMe ? c.MySide : c.TheirSide;
            string text = r.GetString(4);
            long words = TextStats.Words(text).Count();
            foreach (var (key, shown) in TextStats.Emoji(text))
            {
                side.EmojiCounts[key] = side.EmojiCounts.GetValueOrDefault(key) + 1;
                side.EmojiShown.TryAdd(key, shown);
            }
            side.Messages++;
            side.Words += words;
            if (words > side.Longest) (side.Longest, side.LongestAt) = (words, at); // rows come oldest first
        }, ("$from", p.From), ("$to", p.To));

    /// <summary>The contacts' names, as each kind of output shows them.</summary>
    sealed class Names
    {
        /// <summary>contacts.name: in the text files and their file names.</summary>
        public readonly Dictionary<long, string> Name = [];
        /// <summary>"First Last" from the .vcf's N, where the name came from it.</summary>
        public readonly Dictionary<long, string> Full = [];
        /// <summary>The .vcf's whole given name, where it gave one.</summary>
        public readonly Dictionary<long, string> First = [];
        /// <summary>On the cards and charts: first and last name where known, else the name.</summary>
        public string Shown(long contact) => Full.GetValueOrDefault(contact) ?? Name.GetValueOrDefault(contact, S.Files.Unknown);
    }

    static Names ReadNames(SqliteConnection db)
    {
        var names = new Names();
        Db.ForEachRow(db, "SELECT id, name, first_name, last_name FROM contacts", r =>
        {
            long id = r.GetInt64(0);
            names.Name[id] = r.GetString(1);
            string given = r.GetStringOrNull(2)?.Trim() ?? "", family = r.GetStringOrNull(3)?.Trim() ?? "";
            string full = string.Join(' ', new[] { given, family }.Where(n => n.Length > 0));
            if (full.Length > 0) names.Full[id] = full;
            if (given.Length > 0) names.First[id] = given;
        });
        return names;
    }

    /// <summary>
    /// Counted messages per day across all contacts, in the period and every year before it in the backup (from
    /// 2009, when WhatsApp began), for the calendar and the comparison of the years.
    /// </summary>
    static (Dictionary<DateTime, long> This, Dictionary<DateTime, long> Before) ReadDays(SqliteConnection db, Period p)
    {
        var daysThis = new Dictionary<DateTime, long>();
        var daysBefore = new Dictionary<DateTime, long>();
        Db.ForEachRow(db, $"""
            SELECT date(m.sent_at), COUNT(*)
            FROM {OneOnOne} AND {WithText} AND m.sent_at >= '{WhatsAppBegan}' AND m.sent_at < $to
            GROUP BY 1
            """, r =>
        {
            DateTime day = DateTime.Parse(r.GetString(0), En);
            (day >= p.Start ? daysThis : daysBefore)[day] = r.GetInt64(1);
        }, ("$to", p.To));
        return (daysThis, daysBefore);
    }

    /// <summary>A person's text file, section by section.</summary>
    static string Report(string name, Identity? who, Counts c, Period p, int rank, int contacts)
    {
        var s = new StringBuilder();
        s.AppendLine(S.Txt.Heading(p.AllTime, p.Year, name));
        if (p.AllTime) s.AppendLine(S.Txt.FromTo(p.Start, p.LastDay));
        else if (p.UpToLastDay) s.AppendLine(S.Txt.UpTo(p.LastDay));
        s.AppendLine();
        if (who is not null) ReportIdentity(s, name, who);
        ReportCounts(s, c, p, rank, contacts);
        ReportShares(s, name, c);
        ReportMedia(s, name, c);
        WordsAndRhythm(s, name, c);
        ReportBars(s, c, p);
        ReportLast(s, name, c);
        return s.ToString();
    }

    /// <summary>
    /// Who the person is: their names, then each number and privacy ID on a line of its own with when it was first and
    /// last used. A masked number is shown next to its privacy ID rather than as a name, and a name that is just one of
    /// their numbers is left out of "Known as", since it's under "Numbers".
    /// </summary>
    static void ReportIdentity(StringBuilder s, string name, Identity who)
    {
        string Label(Id i) => i.Kind == "phone" ? "+" + i.Jid.Split('@')[0]
                            : i.Mask is null ? i.Jid : S.Txt.ShownAs(i.Jid, i.Mask);
        var shown = who.Ids.Select(Label).Concat(who.Ids.Select(i => i.Mask)).OfType<string>().ToHashSet();
        var knownAs = new[] { name }
            .Concat(who.Names.OrderBy(n => n.Source == "masked number").Select(n => n.Name))
            .Where(n => !shown.Contains(n)).Distinct().ToList();
        int idWidth = who.Ids.Select(i => Label(i).Length).DefaultIfEmpty(0).Max();
        DateTime Day(string at) => DateTime.Parse(at, En);
        string Used(Id i) => i.Last is null ? S.Txt.NeverUsed
                           : i.First is null ? S.Txt.LastUsed(Day(i.Last))
                           : S.Txt.Used(Day(i.First), Day(i.Last));
        // The labels in a column as wide as the widest, plus a space: 13 in English.
        int headWidth = Math.Max(13, new[] { S.Txt.KnownAs, S.Txt.Numbers, S.Txt.PrivacyIds }.Max(h => h.Length) + 1);
        void Ids(string heading, string kind)
        {
            foreach (var i in who.Ids.Where(i => i.Kind == kind).OrderByDescending(i => i.Last, StringComparer.Ordinal))
            {
                s.AppendLine($"{heading.PadRight(headWidth)}{Label(i).PadRight(idWidth)}  {Used(i)}");
                heading = "";
            }
        }
        if (knownAs.Count > 0) s.AppendLine($"{S.Txt.KnownAs.PadRight(headWidth)}{string.Join(", ", knownAs)}");
        Ids(S.Txt.Numbers, "phone");
        Ids(S.Txt.PrivacyIds, "privacy id");
        if (knownAs.Count > 0 || who.Ids.Count > 0) s.AppendLine();
    }

    /// <summary>The messages with text, by kind, against the year before (or since when, for all time), and the rank.</summary>
    static void ReportCounts(StringBuilder s, Counts c, Period p, int rank, int contacts)
    {
        s.AppendLine(S.Txt.MessagesWithText(c.Total));
        if (c.ByKind.Keys.Any(k => k != S.Txt.KindText))
        {
            // Text messages first, then the rest by count.
            var kinds = c.ByKind.Where(kv => kv.Value > 0)
                .OrderBy(kv => kv.Key != S.Txt.KindText).ThenByDescending(kv => kv.Value)
                .ThenBy(kv => Array.IndexOf(KindOrder, kv.Key)).ToList();
            int kindWidth = kinds.Max(kv => kv.Key.Length);
            int countWidth = kinds.Max(kv => kv.Value.ToString("N0", S.Culture).Length);
            foreach (var (kind, n) in kinds)
                s.AppendLine($"  {kind.PadRight(kindWidth)}  {n.ToString("N0", S.Culture).PadLeft(countWidth)}");
        }
        if (p.AllTime)
        {
            if (c.Days.Count > 0) s.AppendLine(S.Txt.FirstMessage(c.Days.Keys.Min()));
        }
        else s.AppendLine(S.Txt.Compared(p.Year, c.Total, c.PreviousYear));
        s.AppendLine(S.Txt.Rank(rank, contacts));
        s.AppendLine();
    }

    /// <summary>Who sent what share, in tenths of a percent, so the two add up to 100.0.</summary>
    static void ReportShares(StringBuilder s, string name, Counts c)
    {
        long themTenths = (long)Math.Round(1000.0 * c.Them.Sum() / c.Total);
        string byThem = S.Txt.SentBy(name), byMe = S.Txt.SentByMe;
        int width = Math.Max(byThem.Length, byMe.Length);
        s.AppendLine($"{byThem.PadRight(width)} {(themTenths / 10.0).ToString("0.0", S.Culture),5}%");
        s.AppendLine($"{byMe.PadRight(width)} {((1000 - themTenths) / 10.0).ToString("0.0", S.Culture),5}%");
        s.AppendLine();
    }

    /// <summary>The media sent each way: a row per kind, the busiest first, with the total, theirs and mine.</summary>
    static void ReportMedia(StringBuilder s, string name, Counts c)
    {
        var media = MediaKinds.Where(k => c.Media.ContainsKey(k.Type))
            .Select(k => (k.Label, c.Media[k.Type].Them, c.Media[k.Type].Me))
            .OrderByDescending(k => k.Them + k.Me).ToList();
        if (media.Count == 0) s.AppendLine(S.Txt.NoMedia);
        else
        {
            string theirs = ColumnName(name);
            int labelWidth = Math.Max(S.Txt.MediaHeading.Length, media.Max(k => k.Label.Length + 2));
            string N(long n) => n.ToString("N0", S.Culture);
            int col = Math.Max(S.Txt.Total.Length, media.Max(k => N(k.Them + k.Me).Length));
            int colThem = Math.Max(theirs.Length, col), colMe = Math.Max(S.Txt.MyColumn.Length, col);
            s.AppendLine($"{S.Txt.MediaHeading.PadRight(labelWidth)}  {S.Txt.Total.PadLeft(col)}  {theirs.PadLeft(colThem)}  {S.Txt.MyColumn.PadLeft(colMe)}");
            foreach (var (label, t, m) in media)
                s.AppendLine($"{("  " + label).PadRight(labelWidth)}  {N(t + m).PadLeft(col)}  {N(t).PadLeft(colThem)}  {N(m).PadLeft(colMe)}");
        }
        s.AppendLine();
    }

    /// <summary>Messages per month (per year for all time) and per hour of the day, as bars.</summary>
    static void ReportBars(StringBuilder s, Counts c, Period p)
    {
        if (p.AllTime)
        {
            // A bar per year: months would be too many lines.
            s.AppendLine(S.Txt.PerYear);
            Bars(s, Enumerable.Range(p.Start.Year, p.LastDay.Year - p.Start.Year + 1).Select(y => (y.ToString(En),
                Enumerable.Range(1, p.Months).Where(m => p.MonthStart(m).Year == y).Sum(m => c.Them[m] + c.Me[m]))));
        }
        else
        {
            s.AppendLine(S.Txt.PerMonth);
            // Month names padded to the longest, so the counts line up in any language.
            var months = Enumerable.Range(1, p.LastDay.Month).Select(m => new DateTime(p.Year, m, 1).ToString(S.Dates.MonthShort, S.Culture)).ToList();
            int monthWidth = months.Max(m => m.Length);
            Bars(s, Enumerable.Range(1, p.LastDay.Month).Select(m => (months[m - 1].PadRight(monthWidth), c.Them[m] + c.Me[m])));
        }
        s.AppendLine();
        s.AppendLine(S.Txt.PerHour);
        Bars(s, Enumerable.Range(0, 24).Select(h => (h.ToString("00", En), c.TheirHours[h] + c.MyHours[h])));
    }

    /// <summary>The chat's last messages, each "  &lt;stamp&gt;  &lt;name&gt;:" with the names padded so the messages line up.</summary>
    static void ReportLast(StringBuilder s, string name, Counts c)
    {
        if (c.Last.Count == 0) return;
        s.AppendLine();
        s.AppendLine(S.Txt.Last(c.Last.Count));
        int nameWidth = Math.Max(name.Length, S.Txt.Me.Length) + 1;
        foreach (var line in c.Last)
        {
            string head = $"  {line.At.ToString(S.Dates.Stamp, S.Culture).PadRight(StampWidth)}  {(line.FromMe ? S.Txt.Me : name) + ":"}"
                .PadRight(2 + StampWidth + 2 + nameWidth);
            // Multi-line messages keep their lines, indented under the first.
            string[] body = Show(line).Replace("\r\n", "\n").Split('\n');
            s.AppendLine($"{head}  {body[0]}".TrimEnd());
            foreach (string more in body.Skip(1))
                s.AppendLine($"{new string(' ', head.Length)}  {more}".TrimEnd());
        }
    }

    sealed record Id(string Kind, string Jid, string? Mask, string? First, string? Last);
    sealed record Identity(List<(string Name, string Source)> Names, List<Id> Ids);

    /// <summary>Per contact, the names (contact_names) and IDs (contact_ids) they are known by.</summary>
    static Dictionary<long, Identity> Identities(SqliteConnection db)
    {
        var result = new Dictionary<long, Identity>();
        Identity For(long contact) => result.TryGetValue(contact, out var i) ? i : result[contact] = new Identity([], []);
        Db.ForEachRow(db, "SELECT contact_id, name, source FROM contact_names",
                      r => For(r.GetInt64(0)).Names.Add((r.GetString(1), r.GetString(2))));
        Db.ForEachRow(db, "SELECT contact_id, kind, jid, masked_number, first_used_at, last_used_at FROM contact_ids",
                      r => For(r.GetInt64(0)).Ids.Add(new Id(r.GetString(1), r.GetString(2), r.GetStringOrNull(3), r.GetStringOrNull(4), r.GetStringOrNull(5))));
        return result;
    }

    /// <summary>
    /// Each person's words (average and longest message), their top emoji, and the
    /// busiest day and longest streak. Rows and sections with nothing to show are left out.
    /// </summary>
    static void WordsAndRhythm(StringBuilder s, string name, Counts c)
    {
        string theirs = ColumnName(name);
        Side them = c.TheirSide, me = c.MySide;

        // Each person's figures, in two columns.
        var rows = new List<(string Label, string Them, string Me)>();
        if (them.Messages > 0 || me.Messages > 0)
        {
            string Average(Side x) => x.Messages == 0 ? "-" : S.Txt.AverageWords((double)x.Words / x.Messages);
            string Longest(Side x) => x.Messages == 0 ? "-" : S.Txt.Longest(x.Longest, x.LongestAt);
            rows.Add((S.Txt.AverageMessage, Average(them), Average(me)));
            rows.Add((S.Txt.LongestMessage, Longest(them), Longest(me)));
        }
        if (rows.Count > 0) TwoColumns(s, S.Txt.Words, theirs, rows);

        // Top emoji, a line per person: emoji widths differ, so columns wouldn't line up.
        var emoji = new[] { (theirs, them), (S.Txt.MyColumn, me) }
            .Select(x => (x.Item1, Top(x.Item2.EmojiCounts, TopEmoji).Select(e => $"{x.Item2.EmojiShown[e.Key]} {e.N.ToString("N0", S.Culture)}").ToList()))
            .Where(x => x.Item2.Count > 0).ToList();
        if (emoji.Count > 0)
        {
            s.AppendLine(S.Txt.TopEmoji(TopEmoji));
            int w = emoji.Max(x => x.Item1.Length);
            foreach (var (who, list) in emoji) s.AppendLine($"  {who.PadRight(w)}  {string.Join(", ", list)}");
            s.AppendLine();
        }

        // Busiest day, and the longest run of days on which both of you wrote.
        if (Busiest(c) is var (day, n))
        {
            s.AppendLine(S.Txt.Busiest(day, n));
            if (Streak(c) is var (start, days)) s.AppendLine(S.Txt.Streak(start, days));
            s.AppendLine();
        }
    }

    /// <summary>The day with the most counted messages, both of you together; the earliest on a tie.</summary>
    static (DateTime Day, long N)? Busiest(Counts c) =>
        c.Days.Count == 0 ? null
        : c.Days.Select(d => (d.Key, d.Value.Them + d.Value.Me)).OrderByDescending(d => d.Item2).ThenBy(d => d.Key).First();

    /// <summary>The longest run of consecutive days on which both of you wrote; the earliest on a tie.</summary>
    static (DateTime Start, int Days)? Streak(Counts c)
    {
        var both = c.Days.Where(d => d.Value.Them > 0 && d.Value.Me > 0).Select(d => d.Key).Order().ToList();
        if (both.Count == 0) return null;
        DateTime bestStart = both[0], start = both[0];
        int best = 1, run = 1;
        for (int i = 1; i < both.Count; i++)
        {
            if (both[i] == both[i - 1].AddDays(1)) run++;
            else (start, run) = (both[i], 1);
            if (run > best) (best, bestStart) = (run, start);
        }
        return (bestStart, best);
    }

    /// <summary>A heading with "them" and "me" columns, then the rows under it.</summary>
    static void TwoColumns(StringBuilder s, string heading, string theirs, List<(string Label, string Them, string Me)> rows)
    {
        int labelWidth = Math.Max(heading.Length, rows.Max(r => r.Label.Length + 2));
        int themWidth = Math.Max(theirs.Length, rows.Max(r => r.Them.Length));
        s.AppendLine($"{heading.PadRight(labelWidth)}  {theirs.PadRight(themWidth)}  {S.Txt.MyColumn}");
        foreach (var (label, them, me) in rows)
            s.AppendLine($"{("  " + label).PadRight(labelWidth)}  {them.PadRight(themWidth)}  {me}".TrimEnd());
        s.AppendLine();
    }

    /// <summary>The most used, by count, ties in ordinal order.</summary>
    static List<(string Key, long N)> Top(Dictionary<string, long> counts, int take) =>
        counts.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal)
              .Take(take).Select(kv => (kv.Key, kv.Value)).ToList();

    /// <summary>A bar chart: label, count, and a bar of up to <see cref="TextBarWidth"/> '#' (at least one for any count).</summary>
    static void Bars(StringBuilder s, IEnumerable<(string Label, long N)> rows)
    {
        var list = rows.ToList();
        long most = Math.Max(1, list.Max(r => r.N));
        foreach (var (label, n) in list)
        {
            int bar = n == 0 ? 0 : Math.Max(1, (int)Math.Round(TextBarWidth * (double)n / most));
            s.AppendLine($"  {label}  {n.ToString("N0", S.Culture),7}  {new string('#', bar)}".TrimEnd());
        }
    }

    /// <summary>A message as one line of text: the text itself, or what was sent in brackets with its caption.</summary>
    static string Show(Line line)
    {
        if (line.Type == "text") return line.Text ?? "";
        string what = line.Type switch
        {
            "image" => S.Txt.SentPhoto,
            "video" => S.Txt.SentVideo,
            "audio" => S.Txt.SentAudio,
            "gif" => S.Txt.SentGif,
            "document" => line.FileName is null ? S.Txt.SentFile : S.Txt.SentFileNamed(line.FileName),
            "view-once image" => S.Txt.SentViewOncePhoto,
            "view-once video" => S.Txt.SentViewOnceVideo,
            "deleted" or "deleted by admin" => S.Txt.SentDeleted,
            _ => line.Type,
        };
        return line.Text is null ? $"[{what}]" : $"[{what}] {line.Text}";
    }

    /// <summary>
    /// The first word of a name, for the cards and charts: "Anna" for "Anna de Vries". A phone number or masked number ("+31 6…")
    /// stays whole.
    /// </summary>
    static string FirstName(string name)
    {
        name = name.Trim();
        if (name.Length == 0 || name[0] == '+' || char.IsDigit(name[0])) return name;
        int space = name.IndexOf(' ');
        return space > 0 ? name[..space] : name;
    }

    /// <summary>The contact's name as a safe, unique file name, without extension: forbidden characters become _, repeats get " (2)".</summary>
    static string FileName(string name, HashSet<string> used)
    {
        var invalid = Path.GetInvalidFileNameChars();
        string safe = new string(name.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray()).Trim().TrimEnd('.');
        if (safe.Length > 100) safe = safe[..100].Trim();
        if (safe.Length == 0) safe = S.Files.Unknown;
        string stem = safe.Split('.')[0].ToUpperInvariant();
        if (stem is "CON" or "PRN" or "AUX" or "NUL" || (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) && char.IsDigit(stem[3])))
            safe += "_";

        string candidate = safe;
        for (int i = 2; !used.Add(candidate); i++)
            candidate = $"{safe} ({i})";
        return candidate;
    }
}
