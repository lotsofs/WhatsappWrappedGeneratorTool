using System.IO.Compression;
using System.Text;

namespace WaTool;

/// <summary>
/// The picture card beside each Wrapped text file: an SVG with the year's total, the change from the year before, the
/// rank, who sent what share (a pie), messages per month and per hour, the media table, each person's top emoji and
/// words per message, the busiest day and the longest streak. Plain SVG, so any browser opens it, and a PNG drawn
/// from it for sharing. People are shown by first name; the font (Fredoka) and the emoji (Noto images) are built into
/// the exe, so they look the same everywhere.
/// </summary>
static partial class Wrapped
{
    const int CardWidth = 844;
    const string Background = "#93c47d", Box = "#6aa84f", OtherBox = "#8e7cc3", TheirColour = "#f6b26b", MyColour = "#8ab4f8";
    // The blocks' colours: Google Sheets' light tints, like the colours above.
    const string HeaderPanel = "#b6d7a8", ChartsPanel = "#d9ead3", MediaPanel = "#fce5cd", EmojiPanel = "#f4cccc",
                 OtherPanel = "#d9d2e9", FooterPanel = "#d0e0e3";
    const string EmojiFont = "'Segoe UI Emoji', 'Apple Color Emoji', 'Noto Color Emoji', sans-serif";
    const int CardEmoji = 5;

    /// <summary>
    /// The row of each kind in the card's media table, by messages.type (see MediaKinds). View-once photos and videos
    /// count with photos and videos; the text file keeps them apart.
    /// </summary>
    static readonly Dictionary<string, string> MediaLabels = new()
    {
        ["image"] = S.Card.Photos, ["video"] = S.Card.Videos, ["audio"] = S.Card.VoiceNotes, ["sticker"] = S.Card.Stickers,
        ["gif"] = S.Card.Gifs, ["document"] = S.Card.Files, ["video note"] = S.Card.VideoNotes,
        ["view-once image"] = S.Card.Photos, ["view-once video"] = S.Card.Videos,
    };
    const int CardMediaRows = 5; // more kinds than this: the busiest 4, then "other"
    const int TableRowPitch = 28;

    /// <param name="myName">The user's own name, from input\myName.txt; null writes "me" and "I".</param>
    /// <param name="rank">Null for the card of everyone together: no rank line, and "chats" in the small print.</param>
    /// <param name="fullHeader">The name is first and last name from the .vcf: the headline shows it whole, the rest of
    /// the card the first name.</param>
    /// <param name="firstName">The .vcf's whole given name, where it gave one; else the name's first word is used.</param>
    static string Card(string fullName, string? myName, Counts c, Period p, int? rank, bool fullHeader = false,
                       string? firstName = null)
    {
        var s = new StringBuilder();
        string name = firstName ?? FirstName(fullName);
        if (myName is not null) myName = FirstName(myName);
        string me = myName ?? S.You, meCapital = myName ?? S.YouCapital;

        // Every part keeps its room when it's short or missing (the media table always that of CardMediaRows rows, the
        // emoji two people), so all cards are the same size.
        CardHeadline(s, fullHeader ? Shorten(fullName, 28) : Shorten(name, 16), myName, c, p, rank);
        CardWhoSent(s, name, me, c);
        CardTimes(s, name, me, c, p);
        int mediaEnd = CardMedia(s, name, me, c, p);
        int bottomTop = mediaEnd + 10;
        int bottomEnd = CardWordsAndEmoji(s, bottomTop, name, me, meCapital, c, p, everyone: rank is null);

        string mine = S.Possessive(myName);
        int footTop = bottomEnd + 10, footEnd = SmallPrint(s, footTop, CardWidth, p.Counted(mine, oneChat: rank is not null), mine);

        // The blocks, each on its own colour, drawn under everything else. The charts' block runs down the right
        // beside the media table, where the weekday chart is.
        const int Left = 10, Split = 457, Right = CardWidth - 10;
        string panels = Panel(Left, 10, Right, 252, HeaderPanel) + Panel(Left, 262, Right, 830, ChartsPanel)
                      + Panel(Split + 10, 815, Right, mediaEnd, ChartsPanel) + Panel(Left, 840, Split, mediaEnd, MediaPanel)
                      + Panel(Left, bottomTop, Split, bottomEnd, OtherPanel) + Panel(Split + 10, bottomTop, Right, bottomEnd, EmojiPanel)
                      + Panel(Left, footTop, Right, footEnd, FooterPanel);
        return SvgDocument(CardWidth, footEnd + 10, S.Wrapped.Title(p.AllTime, p.Year, fullName), "", panels + s);
    }

    /// <summary>
    /// "&lt;name&gt; and &lt;me&gt; exchanged / [N] WhatsApp messages in &lt;year&gt; / [N] fewer than last year / Rank [r]".
    /// Headline names boxed in their chart colours; smaller when two long names wouldn't fit the card. The title, the
    /// change and the rank are centred.
    /// </summary>
    static void CardHeadline(StringBuilder s, string nameShown, string? myName, Counts c, Period p, int? rank)
    {
        var title = Parts(S.Card.Headline, ("them", nameShown, TheirColour), ("me", Shorten(myName ?? S.YouSubject, 16), MyColour));
        double titleSize = 30, titleWidth = BoxedWidth(30, 30, boldText: true, title);
        if (titleWidth > CardWidth - 100) titleSize *= (CardWidth - 100) / titleWidth;
        Centred(s, 52, titleSize, titleSize, (int)Math.Round(titleSize * 1.4), boldText: true, title);
        long total = c.Total, diff = total - c.PreviousYear;
        Boxed(s, 60, 132, 64, 32, 80, boldText: false, Parts(S.Card.Total(p.AllTime, p.Year, p.Start.Year), ("n", Plain(total), Box)));
        if (p.AllTime) // no year before to compare with: since when instead
            Centred(s, 199, 24, 24, 36, boldText: false, Parts(S.Card.ChattingSince,
                    ("date", (rank is null || c.Days.Count == 0 ? p.Start : c.Days.Keys.Min()).ToString(S.Dates.Long, S.Culture), Box)));
        else if (diff == 0) Centred(s, 199, 24, 24, 36, boldText: false, Parts(S.Card.Same));
        else Centred(s, 199, 24, 24, 36, boldText: false, Parts(diff > 0 ? S.Card.More : S.Card.Fewer, ("n", Plain(Math.Abs(diff)), Box)));
        if (rank is { } r)
            Centred(s, 233, 20, 20, 28, boldText: false, Parts(S.Card.Rank(myName), ("rank", Plain(r), Box)));
    }

    /// <summary>
    /// Who sent them: a pie, the other person's share clockwise from twelve o'clock, in tenths of a percent so the two
    /// labels add up to 100.0, as in the text file.
    /// </summary>
    static void CardWhoSent(StringBuilder s, string name, string me, Counts c)
    {
        s.Append(Text(40, 302, S.Card.WhoSent, Font, 20, bold: true));
        s.Append($"""<circle cx="47" cy="325" r="6" fill="{TheirColour}"/>""" + "\n");
        s.Append(Text(60, 330, S.Card.SentBy(Shorten(name, 8)), Font, 13, bold: true));
        s.Append($"""<circle cx="47" cy="349" r="6" fill="{MyColour}"/>""" + "\n");
        s.Append(Text(60, 354, S.Card.SentBy(Shorten(me, 8)), Font, 13, bold: true));
        Pie(s, 226, 470, 110, Math.Round(1000.0 * c.Them.Sum() / c.Total) / 1000);
    }

    /// <summary>Messages per month, and per hour of the day: their bar and mine side by side.</summary>
    static void CardTimes(StringBuilder s, string name, string me, Counts c, Period p)
    {
        s.Append(Text(395, 302, S.Card.PerMonth, Font, 20, bold: true));
        Legend(s, 810, 300, name, me);
        // A year's 12 months by name; all time's months as thin bars, labelled by year at each January (and at the
        // start when its year has room for a label before the next).
        CardBars(s, 395, 810, 535, 210, name, me, Enumerable.Range(1, p.Months).Select(m =>
        {
            DateTime month = p.MonthStart(m);
            string label = !p.AllTime ? month.ToString(S.Dates.MonthShort, S.Culture).ToUpper(S.Culture)
                         : month.Month == 1 || (m == 1 && month.Month <= 4) ? month.Year.ToString(En) : "";
            return (label, month.ToString(p.AllTime ? S.Dates.MonthYear : S.Dates.Month, S.Culture), c.Them[m], c.Me[m]);
        }).ToList(), 12);
        s.Append(Text(40, 630, S.Card.PerHour, Font, 20, bold: true));
        Legend(s, 804, 628, name, me);
        CardBars(s, 40, 804, 800, 140, name, me, Enumerable.Range(0, 24).Select(h =>
            (h.ToString("00", En), S.Card.HourTip(h), c.TheirHours[h], c.MyHours[h])).ToList(), 11);
    }

    /// <summary>Media (left) and messages per weekday (right, so the four charts form one block).</summary>
    /// <returns>Where the block ends.</returns>
    static int CardMedia(StringBuilder s, string name, string me, Counts c, Period p)
    {
        const int y = 870;
        s.Append(Text(40, y, S.Card.Media, Font, 20, bold: true));
        var media = MediaKinds.Where(k => c.Media.ContainsKey(k.Type))
            .GroupBy(k => MediaLabels.GetValueOrDefault(k.Type, k.Label))
            .Select(g => (Label: g.Key, Them: g.Sum(k => c.Media[k.Type].Them), Me: g.Sum(k => c.Media[k.Type].Me)))
            .OrderByDescending(k => k.Them + k.Me).ToList();
        if (media.Count > CardMediaRows)
        {
            var rest = media.Skip(CardMediaRows - 1).ToList();
            media = [.. media.Take(CardMediaRows - 1), (S.Card.OtherMedia, rest.Sum(k => k.Them), rest.Sum(k => k.Me))];
        }
        if (media.Count == 0) s.Append(Text(40, y + 32, p.AllTime ? S.Card.NoMedia : S.Card.NoMediaYear, Font, 14));
        else // kind, then total (bold), theirs and mine
            Table(s, y + 34, [(S.Card.TotalColumn, null, 250), (Shorten(name, 8), TheirColour, 340), (Shorten(me, 8), MyColour, 430)],
                media.Select(k => (k.Label, new[] { Plain(k.Them + k.Me), Plain(k.Them), Plain(k.Me) })).ToList(), boldColumn: 0);

        s.Append(Text(490, y, S.Card.PerWeekday, Font, 20, bold: true));
        CardBars(s, 490, 815, y + 160, 125, name, me, MondayFirst.Select(d =>
            (S.Culture.DateTimeFormat.GetAbbreviatedDayName(d).ToUpper(S.Culture), S.Culture.DateTimeFormat.GetDayName(d),
             c.Days.Where(e => e.Key.DayOfWeek == d).Sum(e => e.Value.Them),
             c.Days.Where(e => e.Key.DayOfWeek == d).Sum(e => e.Value.Me))).ToList(), 12);
        return y + 34 + 4 + CardMediaRows * TableRowPitch + 20;
    }

    /// <summary>
    /// Words per message (a table like the media one), busiest day and longest streak (left), top emoji (right).
    /// </summary>
    /// <param name="everyone">The card of everyone: under the longest messages, whose chat they were in.</param>
    /// <returns>Where the block ends.</returns>
    static int CardWordsAndEmoji(StringBuilder s, int top, string name, string me, string meCapital, Counts c, Period p,
                                 bool everyone)
    {
        int y = top + 28;
        s.Append(Text(490, y, S.Card.TopEmoji, Font, 20, bold: true));
        int ey = y + 20;
        foreach (var (who, side) in new[] { (Shorten(name, 9), c.TheirSide), (Shorten(meCapital, 9), c.MySide) })
        {
            var emoji = Top(side.EmojiCounts, CardEmoji);
            s.Append(Text(490, ey + 30, who, Font, 14, bold: true));
            if (emoji.Count == 0) s.Append(Text(583, ey + 30, S.Card.NoEmoji, Font, 14));
            for (int i = 0; i < emoji.Count; i++)
            {
                int x = 600 + i * 46;
                string shown = side.EmojiShown[emoji[i].Key];
                if (EmojiImage(shown) is { } png)
                    s.Append($"""<image x="{x - 17}" y="{ey + 4}" width="34" height="34" href="{png}"><title>{Esc(shown)}</title></image>""" + "\n");
                else s.Append(Text(x, ey + 34, shown, EmojiFont, 30, anchor: "middle"));
                s.Append(Text(x, ey + 54, Plain(emoji[i].N), Font, 12, anchor: "middle"));
            }
            ey += 70;
        }

        if (c.TheirSide.Messages + c.MySide.Messages > 0)
        {
            string Each(Side d, Func<Side, string> value) => d.Messages == 0 ? "-" : value(d);
            string Average(Side d) => ((double)d.Words / d.Messages).ToString("0.0", S.Culture);
            string Longest(Side d) => $"{Plain(d.Longest)} ({p.Day(d.LongestAt, S.Dates.DayMonthShort, S.Dates.Short)})";
            Table(s, y, [(Shorten(name, 8), TheirColour, 320), (Shorten(me, 8), MyColour, 430)],
                [(S.Card.WordsPerMessage, [Each(c.TheirSide, Average), Each(c.MySide, Average)]),
                 (S.Card.LongestMessage, [Each(c.TheirSide, Longest), Each(c.MySide, Longest)])]);
            // On the card of everyone, who wrote the longest message and who got mine, small under them in the space
            // below the table.
            int under = y + 4 + 2 * TableRowPitch + 15;
            if (everyone && c.TheirSide.Messages > 0 && c.TheirSide.LongestBy is { } by)
                s.Append(Text(320, under, S.Card.By(Shorten(by, 14)), Font, 11, fill: "#555", anchor: "end"));
            if (everyone && c.MySide.Messages > 0 && c.MySide.LongestBy is { } to)
                s.Append(Text(430, under, S.Card.To(Shorten(to, 14)), Font, 11, fill: "#555", anchor: "end"));
        }
        y += 4 + 2 * TableRowPitch + 46;
        if (Busiest(c) is var (day, n))
            Boxed(s, 40, y, 18, 28, Parts(S.Card.Busiest(n), ("date", p.Day(day, S.Dates.DayMonth, S.Dates.Short), OtherBox)));
        y += 40;
        if (Streak(c) is var (start, days))
        {
            DateTime end = start.AddDays(days - 1);
            // Short months, so the line fits its block.
            string Short(DateTime day) => p.Day(day, S.Dates.DayMonthShort, S.Dates.Short);
            string when = days == 1 ? Short(start)
                        : start.Month == end.Month && start.Year == end.Year ? S.Card.SameMonth(start.Day, Short(end))
                        : p.AllTime && start.Year != end.Year ? S.Card.Range(start.ToString(S.Dates.MonthYearShort, S.Culture), end.ToString(S.Dates.MonthYearShort, S.Culture))
                        : S.Card.Range(start.ToString(S.Dates.DayMonthShort, S.Culture), Short(end));
            Boxed(s, 40, y, 18, 28, Parts(S.Card.Streak, ("days", S.Card.Days(days), OtherBox), ("when", when, null)));
        }
        else Boxed(s, 40, y, 18, 28, Parts(S.Card.NoStreak, ("none", S.Card.None, OtherBox)));
        return Math.Max(y + 18, ey + 4);
    }

    /// <summary>
    /// A table across the card's left half: a label per row, then values right-aligned at each column's x. Heads in
    /// bold, a person's head led by their chart colour; a thin rule under the heads, and a light band on every other
    /// row. Returns the last row's baseline.
    /// </summary>
    static int Table(StringBuilder s, int headBaseline, (string Head, string? Colour, int X)[] columns,
                     List<(string Label, string[] Values)> rows, int boldColumn = -1)
    {
        const int left = 40, right = 440, rowPitch = TableRowPitch;
        int row = headBaseline;
        foreach (var (head, colour, x) in columns)
        {
            if (colour is null) s.Append(Text(x, row, head, Font, 13, bold: true, anchor: "end"));
            else // the dot is a character in the same text, so it sits right before the name however wide that is
                s.Append($"""<text x="{x}" y="{row}" font-family="{Font}" font-size="13" font-weight="bold" fill="#000" text-anchor="end">{Dot(colour)}{"\u00A0"}{Esc(head)}</text>""" + "\n");
        }
        s.Append($"""<line x1="{left}" y1="{row + 9}" x2="{right}" y2="{row + 9}" stroke="{SecondaryInk}" stroke-opacity="0.5" stroke-width="1"/>""" + "\n");
        row += 4;
        for (int i = 0; i < rows.Count; i++)
        {
            row += rowPitch;
            if (i % 2 == 0)
                s.Append($"""<rect x="{left}" y="{row - 19}" width="{right - left}" height="{rowPitch - 2}" rx="4" fill="#fff" fill-opacity="0.22"/>""" + "\n");
            s.Append(Text(left + 10, row, rows[i].Label, Font, 14));
            for (int c = 0; c < columns.Length; c++)
                s.Append(Text(columns[c].X, row, rows[i].Values[c], Font, 14, bold: c == boldColumn, anchor: "end"));
        }
        return row;
    }

    /// <summary>
    /// A template from Strings.cs as the pieces of a boxed line: each {key} becomes its value, on a box of the given
    /// colour (or plain where the colour is null); the text between them is plain, trimmed of the spaces beside it.
    /// </summary>
    static (string Text, string? Box)[] Parts(string template, params (string Key, string Value, string? Box)[] fills)
    {
        var parts = new List<(string Text, string? Box)>();
        foreach (var (key, value, box) in fills.Where(f => f.Box is null)) template = template.Replace("{" + key + "}", value);
        var boxed = fills.Where(f => f.Box is not null).ToList();
        int at = 0;
        while (true)
        {
            var next = boxed.Select(f => (f, i: template.IndexOf("{" + f.Key + "}", at, StringComparison.Ordinal)))
                            .Where(x => x.i >= 0).OrderBy(x => x.i).FirstOrDefault();
            string plain = (next.f.Key is null ? template[at..] : template[at..next.i]).Trim(' ');
            if (plain.Length > 0) parts.Add((plain, null));
            if (next.f.Key is null) break;
            parts.Add((next.f.Value, next.f.Box));
            at = next.i + next.f.Key.Length + 2;
        }
        return [.. parts];
    }

    /// <summary>
    /// A line of text pieces on one baseline, each boxed piece bold on a coloured box, as in the headline. SVG can't
    /// measure text, so the pieces are measured in the card's font (see Width) and placed one after another.
    /// </summary>
    static void Boxed(StringBuilder s, int x, int baseline, double size, int boxHeight, params (string Text, string? Box)[] parts) =>
        Boxed(s, x, baseline, size, size, boxHeight, boldText: false, parts);

    /// <summary>Boxed, centred on the card.</summary>
    static void Centred(StringBuilder s, int baseline, double boxSize, double textSize, int boxHeight, bool boldText,
                        params (string Text, string? Box)[] parts) =>
        Boxed(s, (int)Math.Round((CardWidth - BoxedWidth(boxSize, textSize, boldText, parts)) / 2),
              baseline, boxSize, textSize, boxHeight, boldText, parts);

    /// <summary>How wide a line of Boxed would be.</summary>
    static double BoxedWidth(double boxSize, double textSize, bool boldText, params (string Text, string? Box)[] parts) =>
        Boxed(null, 0, 0, boxSize, textSize, 0, boldText, parts);

    /// <param name="s">Where to draw, or null only to measure.</param>
    /// <param name="boxSize">Font size of the boxed pieces.</param>
    /// <param name="textSize">Font size of the plain pieces.</param>
    /// <param name="boldText">The plain pieces in bold too.</param>
    /// <param name="parts">Each piece with the colour of its box, or null for plain text. The text is white on the
    /// green and purple boxes, dark on a person's colour.</param>
    /// <returns>The line's width.</returns>
    static double Boxed(StringBuilder? s, int x, int baseline, double boxSize, double textSize, int boxHeight, bool boldText,
                        params (string Text, string? Box)[] parts)
    {
        double at = x, gap = textSize * 0.3;
        for (int i = 0; i < parts.Length; i++)
        {
            var (text, box) = parts[i];
            if (i > 0) at += text.StartsWith(',') ? 0 : gap; // a comma sits against the box before it
            if (box is not null)
            {
                double w = Width(text, boxSize, bold: true) + boxSize * 0.5;
                double top = baseline - boxHeight + (boxHeight - boxSize) / 2 + boxSize * 0.2;
                s?.Append($"""<rect x="{F(at)}" y="{F(top)}" width="{F(w)}" height="{boxHeight}" fill="{box}"/>""" + "\n");
                s?.Append(Text((int)Math.Round(at + w / 2), baseline, text, Font, boxSize, bold: true, fill: box is Box or OtherBox ? "#fff" : "#000", anchor: "middle"));
                at += w;
            }
            else
            {
                s?.Append(Text((int)Math.Round(at), baseline, text, Font, textSize, bold: boldText));
                at += Width(text, textSize, boldText);
            }
        }
        return at - x;
    }

    /// <summary>A pie of two slices: the other person's share clockwise from twelve o'clock, then yours.</summary>
    static void Pie(StringBuilder s, double cx, double cy, double r, double theirShare)
    {
        double myShare = 1 - theirShare;
        (double X, double Y) At(double share, double radius) =>
            (cx + radius * Math.Sin(2 * Math.PI * share), cy - radius * Math.Cos(2 * Math.PI * share));
        if (theirShare <= 0 || myShare <= 0)
            s.Append($"""<circle cx="{F(cx)}" cy="{F(cy)}" r="{F(r)}" fill="{(theirShare > 0 ? TheirColour : MyColour)}"/>""" + "\n");
        else
        {
            var (ex, ey) = At(theirShare, r);
            int large = theirShare > 0.5 ? 1 : 0;
            s.Append($"""<path d="M{F(cx)},{F(cy)} L{F(cx)},{F(cy - r)} A{F(r)},{F(r)} 0 {large} 1 {F(ex)},{F(ey)} Z" fill="{TheirColour}"/>""" + "\n");
            s.Append($"""<path d="M{F(cx)},{F(cy)} L{F(ex)},{F(ey)} A{F(r)},{F(r)} 0 {1 - large} 1 {F(cx)},{F(cy - r)} Z" fill="{MyColour}"/>""" + "\n");
        }
        // Each slice's share, in its middle (one decimal, so the two add up to 100.0).
        foreach (var (from, share) in new[] { (0.0, theirShare), (theirShare, myShare) })
        {
            if (share <= 0) continue;
            var (lx, ly) = share >= 1 ? (cx, cy) : At(from + share / 2, 0.6 * r);
            s.Append(Text((int)lx, (int)ly + 5, $"{(share * 100).ToString("0.0", S.Culture)}%", Font, 14, anchor: "middle"));
        }
    }

    /// <summary>
    /// A bar chart between x0 and x1 on a baseline: per slot one bar, the other person's part at the bottom and mine
    /// stacked on it, scaled to the tallest, each part with its count as a tooltip ("March: 12 from Anna").
    /// </summary>
    static void CardBars(StringBuilder s, int x0, int x1, int baseline, int maxHeight, string name, string me,
                         List<(string Label, string Tip, long Them, long Me)> slots, int labelSize)
    {
        double slot = (double)(x1 - x0) / slots.Count, width = slot * 0.66;
        long most = Math.Max(1, slots.Max(b => b.Them + b.Me));
        for (int i = 0; i < slots.Count; i++)
        {
            var (label, tip, them, mine) = slots[i];
            double x = x0 + i * slot + (slot - width) / 2, top = baseline;
            foreach (var (n, colour, who) in new[] { (them, TheirColour, name), (mine, MyColour, me) })
            {
                double h = n == 0 ? 0 : Math.Max(2, maxHeight * (double)n / most);
                if (h == 0) continue;
                top -= h;
                s.Append($"""<rect x="{F(x)}" y="{F(top)}" width="{F(width)}" height="{F(h)}" fill="{colour}"><title>{Esc(S.Card.BarTip(tip, n, who))}</title></rect>""" + "\n");
            }
            s.Append(Text((int)(x + width / 2), baseline + 18, label, Font, labelSize, bold: true, anchor: "middle"));
        }
    }

    /// <summary>The bar colours' key, a dot in each person's colour with their name, ending at x on this baseline.</summary>
    static void Legend(StringBuilder s, int right, int baseline, string name, string me) =>
        // One right-aligned text, the dots characters in it, so the renderer spaces everything however wide the names.
        s.Append($"""<text x="{right}" y="{baseline}" font-family="{Font}" font-size="13" font-weight="bold" fill="#000" text-anchor="end">{Dot(TheirColour)}{"\u00A0"}{Esc(Shorten(name, 10))}{"\u00A0\u00A0\u00A0\u00A0"}{Dot(MyColour)}{"\u00A0"}{Esc(Shorten(me, 10))}</text>""" + "\n");

    /// <summary>A coloured dot as a character, to sit right before a name in the same text.</summary>
    static string Dot(string colour) => $"""<tspan font-family="Arial, sans-serif" fill="{colour}" font-size="18">●</tspan>""";

    static ZipArchive? emojiZip;
    static readonly Dictionary<string, string?> EmojiImages = [];

    /// <summary>
    /// The Noto image of an emoji as a data: URI for an SVG image, or null when Noto has none. The emoji are Google's
    /// 72-pixel PNGs, named by code point without U+FE0F (emoji_u1f44d_1f3fb.png); flags come from region-flags by
    /// country code (flags/NL.png), England and the like by code and subdivision (flags/GB-ENG.png).
    /// </summary>
    static string? EmojiImage(string emoji)
    {
        if (EmojiImages.TryGetValue(emoji, out var known)) return known;
        emojiZip ??= new ZipArchive(typeof(Wrapped).Assembly.GetManifestResourceStream("emoji/noto-emoji.zip")
                                    ?? throw new InvalidOperationException(S.Errors.EmojiMissing));
        int[] points = [.. emoji.EnumerateRunes().Select(r => r.Value).Where(p => p != 0xFE0F)];
        string entry;
        if (points.Length == 2 && points.All(p => p is >= 0x1F1E6 and <= 0x1F1FF))
            entry = $"flags/{(char)('A' + points[0] - 0x1F1E6)}{(char)('A' + points[1] - 0x1F1E6)}.png";
        else if (points.Length > 3 && points[0] == 0x1F3F4 && points[^1] == 0xE007F && points[1..^1].All(p => p is >= 0xE0061 and <= 0xE007A))
        {
            string tag = new([.. points[1..^1].Select(p => (char)('A' + p - 0xE0061))]);
            entry = $"flags/{tag[..2]}-{tag[2..]}.png";
        }
        else entry = "emoji_u" + string.Join("_", points.Select(p => p.ToString("x4", En))) + ".png";

        string? uri = null;
        if (emojiZip.GetEntry(entry) is { } e)
        {
            using var stream = e.Open();
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            uri = "data:image/png;base64," + Convert.ToBase64String(bytes.ToArray());
        }
        return EmojiImages[emoji] = uri;
    }
}
