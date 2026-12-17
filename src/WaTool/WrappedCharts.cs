using System.Text;

namespace WaTool;

/// <summary>
/// The charts at the top of the Wrapped folder (the per-person files are in its People folder): the timeline, ranks,
/// the bar race, the bars growing in a fixed order, the calendar and the person of the day, and this year against the
/// years before. Beside them is the card of everyone (see <see cref="Write"/>). What the charts share: each contact's
/// running totals (weekly in a year, monthly in all time, and day by day), who was ever in the top 10 and their
/// colours, names, and the charts' frame, month axis and names at the lines' ends.
/// </summary>
static partial class Wrapped
{
    const int ChartWidth = 1200;

    // The dataviz skill's validated categorical order for a white surface; the year-end top 8 of the top-10-ever
    // people get these, the others the same hues mixed half with white, and the rest of the year's top 25 grey.
    static readonly string[] ChartColours =
        ["#257de0", "#f47230", "#00b894", "#f2a600", "#ee7fac", "#008a17", "#6a4ce2", "#ec4647"];
    const string ChartGrey = "#bdbdbd";
    /// <summary>The period's top 25: grey on the timeline when never in a top 10, and the bars of growth.</summary>
    const int PeriodTop = 25;

    /// <summary>The period's figures the charts are drawn from: a year, or all time.</summary>
    sealed class ChartData
    {
        public required Period P;
        public required string Mine; // "my", or "Sam's"
        public required List<(string Name, Counts C)> Contacts; // everyone with counted messages in the period
        /// <summary>
        /// Midnight on the period's first day, every 7 days after it (for all time the 1st of every month after it),
        /// and the end of the last day.
        /// </summary>
        public required List<DateTime> Points;
        /// <summary>Per contact, the running total at each point: the counted messages of the days before it.</summary>
        public required List<long[]> Running;
        /// <summary>Per point, the top 10 in order (ties by the period's total, then by name); empty at the first point.</summary>
        public required List<List<int>> Top10;
        /// <summary>Everyone ever in a point's top 10, by their total at the end.</summary>
        public required List<int> People;
        /// <summary>The rest of the period's top 25, never in a point's top 10.</summary>
        public required List<int> Grey;
        public required IReadOnlyList<string> Label; // per contact: first name, and a last-name initial when two share one
        public required Dictionary<DateTime, long> DaysThis, DaysBefore; // counted messages per day, all contacts: the period, the years before
        /// <summary>The day-by-day totals (see <see cref="Daily"/>), made once for the charts that use them.</summary>
        public DailyTotals? DailyTotals;

        public DateTime Start => Points[0];
        public DateTime End => Points[^1];

        /// <summary>A time's x on a plot from x0 to x1, the first point at x0 and the last at x1.</summary>
        public double X(DateTime t, double x0, double x1) => x0 + (x1 - x0) * (t - Start).TotalDays / (End - Start).TotalDays;

        /// <summary>The rank at a point among all contacts; ties share a rank, as on the cards.</summary>
        public int RankAt(int k, int i) => 1 + Running.Count(t => t[i] > Running[k][i]);

        /// <summary>A person's line colour and width, the ink of their name, and whether they're in the top 8 by the end.</summary>
        public (string Colour, double Width, string Ink, bool Top8) Style(int k)
        {
            int r = People.IndexOf(k);
            return r < 0 ? (ChartGrey, 1.2, "#666", false)
                 : r < ChartColours.Length ? (ChartColours[r], 2.5, "#000", true)
                 : (Soft(ChartColours[r % ChartColours.Length]), 1.5, "#000", false);
        }

        /// <summary>"8 March" (with the year for all time), the last day before a point.</summary>
        public string Before(DateTime point) => P.Day(point.AddDays(-1));
    }

    /// <param name="labels">Per contact, the name on the charts (see <see cref="ShortNames"/>).</param>
    static ChartData MakeChartData(List<(string Name, Counts C)> contacts, IReadOnlyList<string> labels, string? myName,
                                   Period period, Dictionary<DateTime, long> daysThis, Dictionary<DateTime, long> daysBefore)
    {
        var start = period.Start;
        DateTime end = period.LastDay.Date.AddDays(1);
        var points = new List<DateTime> { start };
        if (period.AllTime)
            for (var d = new DateTime(start.Year, start.Month, 1).AddMonths(1); d < end; d = d.AddMonths(1)) points.Add(d);
        else
            for (var d = start.AddDays(7); d < end; d = d.AddDays(7)) points.Add(d);
        points.Add(end);

        // Each day's messages go in the first point after it; added up, a point holds the days before it.
        var running = contacts.Select(p =>
        {
            var totals = new long[points.Count];
            foreach (var (day, n) in p.C.Days)
            {
                int at = points.BinarySearch(day.AddTicks(1));
                at = at < 0 ? ~at : at;
                if (at > 0 && at < points.Count) totals[at] += n.Them + n.Me;
            }
            for (int i = 1; i < totals.Length; i++) totals[i] += totals[i - 1];
            return totals;
        }).ToList();

        var top10 = points.Select((_, i) => i == 0 ? [] : Enumerable.Range(0, contacts.Count).Where(k => running[k][i] > 0)
            .OrderByDescending(k => running[k][i]).ThenByDescending(k => contacts[k].C.Total)
            .ThenBy(k => contacts[k].Name, StringComparer.Ordinal).Take(10).ToList()).ToList();
        var ever = top10.SelectMany(t => t).ToHashSet();
        var people = ever.OrderByDescending(k => running[k][^1]).ThenBy(k => contacts[k].Name, StringComparer.Ordinal).ToList();
        var grey = Enumerable.Range(0, contacts.Count).Where(k => running[k][^1] > 0)
            .OrderByDescending(k => running[k][^1]).ThenBy(k => contacts[k].Name, StringComparer.Ordinal)
            .Take(PeriodTop).Where(k => !ever.Contains(k)).ToList();

        return new ChartData
        {
            P = period, Mine = S.Possessive(myName is null ? null : FirstName(myName)),
            Contacts = contacts, Points = points, Running = running, Top10 = top10, People = people, Grey = grey,
            Label = labels, DaysThis = daysThis, DaysBefore = daysBefore,
        };
    }

    /// <summary>
    /// First names, like the cards, with the initial of the last name for people who share a first name ("Anna B."),
    /// or as many of its first letters as it takes when those initials are the same too ("Tom Vi.", "Tom Vr."). The
    /// first name is the .vcf's whole given name where there is one ("Mary Ann"), else the name's first word.
    /// </summary>
    static List<string> ShortNames(IReadOnlyList<string> names, IReadOnlyList<string?>? firstNames = null)
    {
        var result = names.Select((name, k) => firstNames?[k] ?? FirstName(name)).ToList();
        foreach (var group in Enumerable.Range(0, names.Count).GroupBy(k => result[k]).Where(g => g.Count() > 1).ToList())
        {
            string first = group.Key;
            var last = group.ToDictionary(k => k, k => names[k].Split(' ', StringSplitOptions.RemoveEmptyEntries) is var w
                && w.Length > 1 && char.IsLetter(w[^1][0]) ? w[^1] : null);
            string Label(int k, int letters) => last[k] is { } l
                ? $"{first} {char.ToUpperInvariant(l[0])}{l[1..Math.Min(letters, l.Length)]}." : first;
            int most = last.Values.Max(l => l?.Length ?? 0), n = 1;
            while (n < most && group.Select(k => Label(k, n)).Distinct().Count() < group.Count()) n++;
            foreach (int k in group) result[k] = Label(k, n);
        }
        return result;
    }

    /// <summary>Writes the charts into the Wrapped folder, an SVG and a PNG each, and adds them to the page's list.</summary>
    static void WriteCharts(string folder, ChartData d, List<PageSvg> page, Action<string, bool>? status)
    {
        void Chart(string name, Func<string> svg, Func<string>? pngSvg = null)
        {
            status?.Invoke(S.Guide.Chart(name), false);
            page.Add(SaveSvg(folder, name, svg(), pngSvg?.Invoke()));
        }
        // A chart with a value scale, then its twin on a logarithmic one.
        void Both(string name, Func<bool, string> svg, Func<bool, string>? pngSvg = null)
        {
            Chart(name, () => svg(false), pngSvg is null ? null : () => pngSvg(false));
            Chart(S.Files.LogScale(name), () => svg(true), pngSvg is null ? null : () => pngSvg(true));
        }
        Both(S.Files.Timeline, log => Timeline(d, log));
        Chart(S.Files.Ranks, () => Ranks(d));
        Both(S.Files.Race, log => Race(d, animated: true, log), log => Race(d, animated: false, log));
        Both(S.Files.Growth, log => Growth(d, animated: true, log), log => Growth(d, animated: false, log));
        Chart(S.Files.Calendar, () => Calendar(d));
        Chart(S.Files.PersonOfTheDay, () => PersonOfTheDay(d));
        Both(d.P.AllTime ? S.Files.EveryYear : S.Files.YearsAgainst(d.P.Year), log => YearsChart(d, log));
    }

    const int ChartHeaderEnd = 110, ChartPlotTop = 160;

    /// <summary>
    /// A chart in the cards' look: the title and a line under it on the header block, the body on a white block that
    /// ends 40 px under plotBottom, and the small print. Hovering a ".p" group in a browser brings it forward; css adds
    /// the chart's own rules.
    /// </summary>
    static string Frame(ChartData d, string title, string subtitle, string body, int plotBottom, string footNote, string css = "")
    {
        var s = new StringBuilder();
        s.Append(Text(40, 58, title, Font, 28, bold: true));
        // Smaller when a long name would push it, or the small print, past the edge.
        s.Append(Text(40, 88, subtitle, Font, Fit(subtitle, 14, ChartWidth - 80), fill: SecondaryInk));
        s.Append(body);
        int footTop = plotBottom + 50;
        int footEnd = SmallPrint(s, footTop, ChartWidth, d.P.Counted(d.Mine, oneChat: false) + (footNote == "" ? "" : " " + footNote), d.Mine);

        const int Left = 10, Right = ChartWidth - 10;
        string panels = Panel(Left, 10, Right, ChartHeaderEnd, HeaderPanel) + Panel(Left, ChartHeaderEnd + 10, Right, plotBottom + 40, "#ffffff")
                      + Panel(Left, footTop, Right, footEnd, FooterPanel);
        return SvgDocument(ChartWidth, footEnd + 10, S.Wrapped.Title(d.P.AllTime, d.P.Year, title), HoverCss + css, panels + s);
    }

    /// <summary>Hovering a ".p" group in a browser thickens its line (".l") and fades the others.</summary>
    const string HoverCss = """
        .p .l { transition: stroke-width 0.1s; }
        .p:hover .l { stroke-width: 4; }
        svg:has(.p:hover) .p:not(:hover) { opacity: 0.2; }

        """;

    /// <summary>
    /// A faint line at each month's start between plotTop and plotBottom, and the month's name under it in the middle
    /// of its stretch. Over more than a year, years instead: a line at each 1 January, the year in the middle of its
    /// stretch.
    /// </summary>
    static void MonthAxis(StringBuilder s, Func<DateTime, double> x, DateTime start, DateTime end, int plotTop, int plotBottom)
    {
        bool years = (end - start).TotalDays > 400;
        DateTime Next(DateTime t) => years ? t.AddYears(1) : t.AddMonths(1);
        for (var from = new DateTime(start.Year, years ? 1 : start.Month, 1); from < end; from = Next(from))
        {
            DateTime to = Next(from) < end ? Next(from) : end, shownFrom = from < start ? start : from;
            if (from > start)
                s.Append($"""<line x1="{F(x(from))}" y1="{plotTop}" x2="{F(x(from))}" y2="{plotBottom + 6}" stroke="{(years ? "#e3e3e3" : "#ececec")}" stroke-width="1"/>""" + "\n");
            if ((to - shownFrom).TotalDays >= (years ? 120 : 10))
                s.Append(Text((int)Math.Round((x(shownFrom) + x(to)) / 2), plotBottom + 22,
                              years ? from.Year.ToString(En) : from.ToString(S.Dates.MonthShort, S.Culture).ToUpper(S.Culture),
                              Font, 12, bold: true, anchor: "middle"));
        }
    }

    /// <summary>
    /// Where names go beside the ends of lines: as near each wanted height as they can be, at least a line's height
    /// apart, between top and bottom.
    /// </summary>
    static Dictionary<int, double> Spread(IEnumerable<(int K, double Y)> wanted, double top, double bottom)
    {
        var list = wanted.OrderBy(w => w.Y).ToList();
        double gap = Math.Min(16, (bottom - top) / Math.Max(1, list.Count));
        var at = new Dictionary<int, double>();
        double last = double.NegativeInfinity;
        foreach (var (k, y) in list) last = at[k] = Math.Max(y, last + gap);
        double next = bottom;
        foreach (var (k, _) in Enumerable.Reverse(list)) next = (at[k] = Math.Min(at[k], next)) - gap;
        return at;
    }

    /// <summary>A name at a line's end: a leader when it had to move, a short stroke in the line's colour, the name in
    /// bold and its number.</summary>
    static void EndLabel(StringBuilder s, double x, double endY, double labelY, string colour, string name, string value, string ink)
    {
        if (Math.Abs(labelY - endY) > 1)
            s.Append($"""<polyline points="{F(x)},{F(endY)} {F(x + 8)},{F(labelY)}" fill="none" stroke="#999" stroke-width="1"/>""" + "\n");
        s.Append($"""<line x1="{F(x + 10)}" y1="{F(labelY)}" x2="{F(x + 24)}" y2="{F(labelY)}" stroke="{colour}" stroke-width="4" stroke-linecap="round"/>""" + "\n");
        s.Append($"""<text x="{F(x + 30)}" y="{F(labelY + 4.5)}" font-family="{Font}" font-size="13" fill="{ink}"><tspan font-weight="bold">{Esc(name)}</tspan> {Esc(value)}</text>""" + "\n");
    }

    /// <summary>How wide EndLabel's name and number are.</summary>
    static double EndLabelWidth(string name, string value) => 30 + Width(name, 13, true) + Width(" " + value, 13, false);

    /// <summary>Where a plot stops on the right, leaving room for the widest of these names and numbers at its lines' ends.</summary>
    static double PlotRight(IEnumerable<(string Name, string Value)> ends) =>
        ChartWidth - 20 - 12 - ends.Select(e => EndLabelWidth(e.Name, e.Value)).DefaultIfEmpty(0).Max();

    /// <summary>
    /// A line chart's value axis, 0 at plotBottom, with light grid lines and their numbers on the left. Straight up to
    /// a round maximum at plotTop, a line every round step; or logarithmic (of 1 + the value, so 0 stays at the bottom)
    /// up to most at plotTop, a line at 0, 1, 10, 100... Gives each value's y.
    /// </summary>
    static Func<long, double> ValueAxis(StringBuilder s, long most, bool log, int plotTop, int plotBottom, double x0, double x1)
    {
        most = Math.Max(1, most);
        long step = NiceStep(most), max = NiceMax(most, step);
        Func<long, double> y = log
            ? v => plotBottom - (plotBottom - plotTop) * Math.Log(1 + v) / Math.Log(1 + most)
            : v => plotBottom - (plotBottom - plotTop) * (double)v / max;
        var lines = log ? new[] { 0L }.Concat(Powers(most)) : Enumerable.Range(0, (int)(max / step) + 1).Select(i => i * step);
        foreach (long v in lines)
        {
            s.Append($"""<line x1="{F(x0)}" y1="{F(y(v))}" x2="{F(x1)}" y2="{F(y(v))}" stroke="{(v == 0 ? "#999" : "#e3e3e3")}" stroke-width="1"/>""" + "\n");
            s.Append(Text((int)x0 - 8, (int)Math.Round(y(v) + 4), Plain(v), Font, 12, fill: "#555", anchor: "end"));
        }
        return y;
    }

    /// <summary>1, 10, 100... up to most.</summary>
    static IEnumerable<long> Powers(long most)
    {
        for (long v = 1; v <= most; v *= 10) yield return v;
    }

    /// <summary>A round step for about 4 or 5 grid lines up to most: 1, 2 or 5 times a power of ten.</summary>
    static long NiceStep(long most)
    {
        for (long power = 1; ; power *= 10)
            foreach (long f in new[] { 1, 2, 5 })
                if (most / (f * power) <= 5) return f * power;
    }

    /// <summary>A round maximum for the grid, at least most.</summary>
    static long NiceMax(long most, long step) => Math.Max(step, (most + step - 1) / step * step);

    /// <summary>A colour mixed half with white: the softer line for those past the top 8.</summary>
    static string Soft(string hex)
    {
        int Mix(int at) => (Convert.ToInt32(hex.Substring(at, 2), 16) + 255) / 2;
        return $"#{Mix(1):x2}{Mix(3):x2}{Mix(5):x2}";
    }
}
