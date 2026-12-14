using System.Text;

namespace WaTool;

/// <summary>
/// The ranks chart (Ranks.svg in the Wrapped folder): everyone ever in a weekly top 10 (monthly in all time), their
/// place 1 to 10 at the end of each week, dropping into a "below 10" band while they're out. The timeline's colours,
/// thicker; overtakes are crossings.
/// </summary>
static partial class Wrapped
{
    static string Ranks(ChartData d)
    {
        const int x0 = 90, row = 48;
        double belowY = ChartPlotTop + 10 * row + 10;
        var finalTop = d.Top10[^1];
        double x1 = PlotRight(finalTop.Select(k => (d.Label[k], Plain(d.Running[k][^1]))));
        double X(DateTime t) => d.X(t, x0, x1);
        double SlotY(int slot) => ChartPlotTop + (slot - 1) * row; // slot 1-10
        var slots = d.People.ToDictionary(k => k, k => d.Points.Select((_, i) => d.Top10[i].IndexOf(k) + 1).ToArray()); // 0: out

        // Those out of the top 10 at the end are named under the band, centred where their line drops out (kept inside
        // the plot), in the first row with room, as many rows as that takes.
        var rowEnds = new List<double>();
        var labels = new StringBuilder();
        foreach (var (k, x) in d.People.Where(k => slots[k][^1] == 0)
                     .Select(k => (k, X(d.Points[Array.FindLastIndex(slots[k], v => v != 0) + 1]))).OrderBy(l => l.Item2))
        {
            double w = Width(d.Label[k], 11, true), left = Math.Min(x - w / 2, x1 - w);
            int r = rowEnds.FindIndex(e => left > e + 6);
            if (r < 0) { r = rowEnds.Count; rowEnds.Add(0); }
            rowEnds[r] = left + w;
            labels.Append(Text((int)Math.Round(left), (int)Math.Round(belowY + 30 + r * 15), d.Label[k], Font, 11, bold: true, fill: "#333"));
        }
        int plotBottom = (int)belowY + 40 + 15 * Math.Max(2, rowEnds.Count);

        var s = new StringBuilder();
        for (int slot = 1; slot <= 10; slot++)
        {
            s.Append($"""<line x1="{x0}" y1="{F(SlotY(slot))}" x2="{F(x1)}" y2="{F(SlotY(slot))}" stroke="#eeeeee" stroke-width="1"/>""" + "\n");
            s.Append(Text(x0 - 12, (int)SlotY(slot) + 5, slot.ToString(En), Font, 14, bold: true, fill: "#555", anchor: "end"));
        }
        s.Append($"""<rect x="{x0}" y="{F(belowY - 12)}" width="{F(x1 - x0)}" height="24" fill="#f3f3f3"/>""" + "\n");
        s.Append(Text(x0 - 12, (int)belowY + 4, S.Charts.Below10, Font, 11, fill: "#777", anchor: "end"));
        MonthAxis(s, X, d.Start, d.End, ChartPlotTop - 10, plotBottom);

        foreach (int k in Enumerable.Reverse(d.People))
        {
            var (colour, _, ink, top8) = d.Style(k);
            string width = top8 ? "3.5" : "2.5";
            var slot = slots[k];
            s.Append($"""<g class="p"><title>{Esc(S.Charts.RanksTip(d.Label[k], d.RankAt(k, d.Points.Count - 1), d.P.Day(d.P.LastDay), d.Running[k][^1]))}</title>""" + "\n");
            // Runs of points in the top 10, each with the point before and after it in the band, so the line drops out.
            double Y(int i) => slot[i] == 0 ? belowY : SlotY(slot[i]);
            for (int i = 1; i < d.Points.Count; i++)
            {
                if (slot[i] == 0 || (i > 1 && slot[i - 1] != 0)) continue;
                int from = i > 1 ? i - 1 : i, to = i;
                while (to + 1 < d.Points.Count && slot[to + 1] != 0) to++;
                if (to + 1 < d.Points.Count) to++;
                string line = string.Join(" ", Enumerable.Range(from, to - from + 1).Select(j => $"{F(X(d.Points[j]))},{F(Y(j))}"));
                s.Append($"""<polyline class="l" points="{line}" fill="none" stroke="{colour}" stroke-width="{width}" stroke-linejoin="round" stroke-linecap="round"/>""" + "\n");
            }
            for (int i = 1; i < d.Points.Count; i++)
                if (slot[i] != 0)
                    s.Append($"""<circle cx="{F(X(d.Points[i]))}" cy="{F(SlotY(slot[i]))}" r="4.5" fill="{colour}"><title>{Esc(S.Charts.RanksPointTip(d.Label[k], d.Before(d.Points[i]), d.RankAt(k, i), d.Running[k][i]))}</title></circle>""" + "\n");

            if (slot[^1] != 0)
                EndLabel(labels, x1, SlotY(slot[^1]), SlotY(slot[^1]), colour, d.Label[k], Plain(d.Running[k][^1]), ink);
            s.Append("</g>\n");
        }
        s.Append(labels);

        return Frame(d, S.Charts.RanksTitle(d.P.AllTime, d.P.Year, d.P.Start.Year),
            S.Charts.RanksSubtitle(d.P.AllTime, d.Mine),
            s.ToString(), plotBottom, S.Charts.RanksTies(d.P.AllTime) + " " + S.Charts.HoverDot);
    }
}
