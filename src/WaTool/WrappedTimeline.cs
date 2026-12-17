using System.Text;

namespace WaTool;

/// <summary>
/// The timeline (Timeline.svg in the Wrapped folder): per contact, the running total of counted messages day by day,
/// for everyone who was in the top 10 at the end of any week (any month in all time), and in grey the rest of the
/// period's top 25. Names at the lines' ends, a tooltip per day (per month in all time); hovering a line brings it
/// forward in a browser.
/// </summary>
static partial class Wrapped
{
    /// <param name="log">The values on a logarithmic scale, for the twin beside it.</param>
    static string Timeline(ChartData d, bool log)
    {
        var (days, running, _, _) = Daily(d);
        var everyone = d.People.Concat(d.Grey).ToList();
        const int plotBottom = 720, x0 = 80;
        double x1 = PlotRight(everyone.Select(k => (d.Label[k], Plain(d.Running[k][^1]))));
        long most = everyone.Count == 0 ? 1 : everyone.Max(k => d.Running[k][^1]);
        // Day i's total is drawn at the end of that day; the line starts at 0 at the start of the first.
        double X(int i) => d.X(d.Start.AddDays(i + 1), x0, x1);
        int RankOn(int k, int i) => 1 + running.Count(t => t[i] > running[k][i]);
        // A tooltip every day; in all time on each month's last day, as many days won't fit apart.
        var tipDays = d.P.AllTime ? d.Points.Skip(1).Select(t => (t - d.Start).Days - 1).ToList() : Enumerable.Range(0, days).ToList();

        var s = new StringBuilder();
        var Y = ValueAxis(s, most, log, ChartPlotTop, plotBottom, x0, x1);
        MonthAxis(s, t => d.X(t, x0, x1), d.Start, d.End, ChartPlotTop, plotBottom);
        var at = Spread(everyone.Select(k => (k, Y(d.Running[k][^1]))), ChartPlotTop - 6, plotBottom + 4);

        // The grey lines first, then the softer ones, the top 8 over them, number 1 on top.
        foreach (int k in d.Grey.Concat(Enumerable.Reverse(d.People)))
        {
            var (colour, lineWidth, ink, _) = d.Style(k);
            var r = running[k];
            // Days in the middle of a flat stretch add nothing to the line, so they're left out.
            var points = new List<string> { $"{F(d.X(d.Start, x0, x1))},{F(Y(0))}" };
            for (int i = 0; i < days; i++)
                if (i == days - 1 || r[i] != (i == 0 ? 0 : r[i - 1]) || r[i] != r[i + 1])
                    points.Add($"{F(X(i))},{F(Y(r[i]))}");
            string line = string.Join(" ", points);
            long total = d.Running[k][^1];
            s.Append($"""<g class="p"><title>{Esc(S.Charts.TimelineTip(d.Label[k], total, d.P.Day(d.P.LastDay), d.RankAt(k, d.Points.Count - 1)))}</title>""" + "\n");
            s.Append($"""<polyline class="l" points="{line}" fill="none" stroke="{colour}" stroke-width="{F(lineWidth)}" stroke-linejoin="round" stroke-linecap="round"/>""" + "\n");
            s.Append($"""<polyline points="{line}" fill="none" stroke="transparent" stroke-width="12"/>""" + "\n");
            foreach (int i in tipDays)
                s.Append($"""<circle cx="{F(X(i))}" cy="{F(Y(r[i]))}" r="5" fill="transparent"><title>{Esc(S.Charts.TimelinePointTip(d.Label[k], d.P.Day(d.Start.AddDays(i)), r[i], RankOn(k, i)))}</title></circle>""" + "\n");
            EndLabel(s, x1, Y(total), at[k], colour, d.Label[k], Plain(total), ink);
            s.Append("</g>\n");
        }

        string title = S.Charts.TimelineTitle(d.P.AllTime, d.P.Year, d.P.Start.Year);
        return Frame(d, log ? S.Charts.LogTitle(title) : title, S.Charts.TimelineSubtitle(d.P.AllTime, d.Mine, PeriodTop),
            s.ToString(), plotBottom, (log ? S.Charts.LinesLog : "") + S.Charts.HoverLine);
    }
}
