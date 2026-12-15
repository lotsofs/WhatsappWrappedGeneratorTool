using System.Text;

namespace WaTool;

/// <summary>
/// The timeline (Timeline.svg in the Wrapped folder): per contact, the running total of counted messages week by week
/// (month by month in all time), for everyone who was in the top 10 at the end of any of them, and in grey the rest of
/// the period's top 25. Names at the lines' ends, a tooltip per point; hovering a line brings it forward in a browser.
/// </summary>
static partial class Wrapped
{
    /// <param name="log">The values on a logarithmic scale, for the twin beside it.</param>
    static string Timeline(ChartData d, bool log)
    {
        var everyone = d.People.Concat(d.Grey).ToList();
        const int plotBottom = 720, x0 = 80;
        double x1 = PlotRight(everyone.Select(k => (d.Label[k], Plain(d.Running[k][^1]))));
        long most = everyone.Count == 0 ? 1 : everyone.Max(k => d.Running[k][^1]);
        double X(DateTime t) => d.X(t, x0, x1);

        var s = new StringBuilder();
        var Y = ValueAxis(s, most, log, ChartPlotTop, plotBottom, x0, x1);
        MonthAxis(s, X, d.Start, d.End, ChartPlotTop, plotBottom);
        var at = Spread(everyone.Select(k => (k, Y(d.Running[k][^1]))), ChartPlotTop - 6, plotBottom + 4);

        // The grey lines first, then the softer ones, the top 8 over them, number 1 on top.
        foreach (int k in d.Grey.Concat(Enumerable.Reverse(d.People)))
        {
            var (colour, lineWidth, ink, _) = d.Style(k);
            string line = string.Join(" ", d.Points.Select((t, i) => $"{F(X(t))},{F(Y(d.Running[k][i]))}"));
            long total = d.Running[k][^1];
            s.Append($"""<g class="p"><title>{Esc(S.Charts.TimelineTip(d.Label[k], total, d.P.Day(d.P.LastDay), d.RankAt(k, d.Points.Count - 1)))}</title>""" + "\n");
            s.Append($"""<polyline class="l" points="{line}" fill="none" stroke="{colour}" stroke-width="{F(lineWidth)}" stroke-linejoin="round" stroke-linecap="round"/>""" + "\n");
            s.Append($"""<polyline points="{line}" fill="none" stroke="transparent" stroke-width="12"/>""" + "\n");
            for (int i = 1; i < d.Points.Count; i++)
                s.Append($"""<circle cx="{F(X(d.Points[i]))}" cy="{F(Y(d.Running[k][i]))}" r="5" fill="transparent"><title>{Esc(S.Charts.TimelinePointTip(d.Label[k], d.Before(d.Points[i]), d.Running[k][i], d.RankAt(k, i)))}</title></circle>""" + "\n");
            EndLabel(s, x1, Y(total), at[k], colour, d.Label[k], Plain(total), ink);
            s.Append("</g>\n");
        }

        string title = S.Charts.TimelineTitle(d.P.AllTime, d.P.Year, d.P.Start.Year);
        return Frame(d, log ? S.Charts.LogTitle(title) : title, S.Charts.TimelineSubtitle(d.P.AllTime, d.Mine, PeriodTop),
            s.ToString(), plotBottom, (log ? S.Charts.LinesLog : "") + S.Charts.HoverLine);
    }
}
