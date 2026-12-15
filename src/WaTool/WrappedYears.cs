using System.Text;

namespace WaTool;

/// <summary>
/// This year against the years before it ("2026 vs earlier years.svg" in the Wrapped folder): the running total of all
/// counted messages day by day through each year in the backup, on the same axes, this year in colour and the others
/// in greys that fade with age, and how far ahead or behind last year this year is on its last day.
/// </summary>
static partial class Wrapped
{
    /// <param name="log">The values on a logarithmic scale, for the twin beside it.</param>
    static string YearsChart(ChartData d, bool log)
    {
        int prev = d.P.Year - 1;
        const int x0 = 80, plotBottom = 720;
        var thisStart = new DateTime(d.P.Year, 1, 1);
        long[] Running(Dictionary<DateTime, long> perDay, DateTime start, int count)
        {
            var totals = new long[count + 1]; // totals[i]: the days before day i
            for (int i = 0; i < count; i++) totals[i + 1] = totals[i] + perDay.GetValueOrDefault(start.AddDays(i));
            return totals;
        }

        // Every year from the first in the backup, newest last so this year is drawn on top; last year always, even
        // without messages, for the headline; only this year when the backup has nothing earlier. For all time the
        // period's days hold the earlier years too.
        var days = d.DaysBefore.Concat(d.DaysThis).ToDictionary(kv => kv.Key, kv => kv.Value);
        bool alone = !days.Keys.Any(k => k.Year < d.P.Year);
        int first = alone ? d.P.Year : Math.Min(prev, days.Keys.Min().Year);
        var lines = new List<(string Label, long[] Totals, DateTime Start, string Colour, double Width)>();
        for (int y = first; y <= d.P.Year; y++)
        {
            var start = new DateTime(y, 1, 1);
            int count = y == d.P.Year ? (d.P.LastDay.Date - start).Days + 1 : DateTime.IsLeapYear(y) ? 366 : 365;
            // Greys from last year's #9e9e9e, lighter by the year, to #cfcfcf for the oldest.
            int age = d.P.Year - y, oldest = Math.Max(1, d.P.Year - first);
            int grey = 0x9e + (int)Math.Round((0xcf - 0x9e) * (age - 1) / Math.Max(1.0, oldest - 1));
            var (colour, width) = y == d.P.Year ? (ChartColours[0], 2.5) : ($"#{grey:x2}{grey:x2}{grey:x2}", age == 1 ? 2 : 1.5);
            lines.Add((y.ToString(En), Running(days, start, count), start, colour, width));
        }
        var now = lines[^1].Totals;

        double x1 = PlotRight(lines.Select(l => (l.Label, Plain(l.Totals[^1]))));
        long most = lines.Max(l => l.Totals[^1]);
        var yearEnd = thisStart.AddYears(1);
        double X(double day) => x0 + (x1 - x0) * day / (yearEnd - thisStart).TotalDays;

        var s = new StringBuilder();
        var Y = ValueAxis(s, most, log, ChartPlotTop, plotBottom, x0, x1);
        MonthAxis(s, t => X((t - thisStart).TotalDays), thisStart, yearEnd, ChartPlotTop, plotBottom);

        // Oldest first, this year on top; a dot every 7 days with its total.
        var ends = lines.Select(l => (l.Label, X: X(l.Totals.Length - 1), Y: Y(l.Totals[^1]))).ToList();
        foreach (var (label, totals, start, colour, width) in lines)
        {
            string line = string.Join(" ", totals.Select((v, i) => $"{F(X(i))},{F(Y(v))}"));
            s.Append($"""<g class="p"><title>{Esc(S.Charts.YearsTip(label, totals[^1]))}</title>""" + "\n");
            s.Append($"""<polyline class="l" points="{line}" fill="none" stroke="{colour}" stroke-width="{F(width)}" stroke-linejoin="round"/>""" + "\n");
            for (int i = 7; i < totals.Length; i += 7)
                s.Append($"""<circle cx="{F(X(i))}" cy="{F(Y(totals[i]))}" r="5" fill="transparent"><title>{Esc(S.Charts.YearsPointTip(label, start.AddDays(i - 1).ToString(S.Dates.DayMonth, S.Culture), totals[i]))}</title></circle>""" + "\n");
            s.Append("</g>\n");
        }
        // The names: this year's beside where its line stops, the others at the right; apart if they'd meet.
        var at = Spread(ends.Select((e, i) => (i, e.Y)), ChartPlotTop - 6, plotBottom + 4);
        for (int i = 0; i < lines.Count; i++)
            EndLabel(s, ends[i].X, ends[i].Y, at[i], lines[i].Colour, lines[i].Label, Plain(lines[i].Totals[^1]),
                     i == lines.Count - 1 || i == lines.Count - 2 ? "#000" : "#666");

        // The headline: this year so far against last year to the same date.
        // At the top left, where the lines are still low; on a log scale they rise at once, so at the bottom.
        if (!alone)
        {
            int headY = log ? plotBottom - 100 : ChartPlotTop + 56;
            var then = lines[^2].Totals;
            int sameDay = Math.Min(now.Length - 1, then.Length - 1);
            long diff = now[^1] - then[sameDay];
            string onDay = lines[^2].Start.AddDays(sameDay - 1).ToString(S.Dates.Long, S.Culture);
            if (diff == 0) Boxed(s, x0 + 20, headY, 22, 32, Parts(S.Charts.YearsSame(onDay)));
            else Boxed(s, x0 + 20, headY, 22, 32,
                       Parts(diff > 0 ? S.Charts.YearsMore(onDay) : S.Charts.YearsFewer(onDay), ("n", Plain(Math.Abs(diff)), Box)));
        }

        bool prevMissing = !days.Keys.Any(k => k.Year == prev);
        string title = S.Charts.YearsTitle(d.P.Year, first, prev, alone);
        return Frame(d, log ? S.Charts.LogTitle(title) : title, S.Charts.YearsSubtitle(d.Mine, alone, prevMissing, prev),
            s.ToString(), plotBottom, (log ? S.Charts.LinesLog : "") + S.Charts.HoverLine);
    }
}
