using System.Text;

namespace WaTool;

/// <summary>
/// Growth.svg in the Wrapped folder: the race without the swapping. A bar per person in their order at the end: the
/// period's top 25, and below them anyone else who was in the top 10 on some day (everyone the race shows). All are on
/// one scale, growing day by day from the period's start. The SVG holds each day's totals and a script that plays them
/// in a browser at the race's pace; without the script, and in the PNG, it shows the last day.
/// </summary>
static partial class Wrapped
{
    /// <param name="animated">False leaves the script out: the last day, for the PNG.</param>
    /// <param name="log">The bars on a logarithmic scale, for the twin beside it.</param>
    static string Growth(ChartData d, bool animated, bool log)
    {
        const int row = 26, barHeight = 20, extraGap = 26;
        int top = ChartPlotTop + 40; // the date above the bars

        // Each day's top 10 as on the race: who was ever in it, and who led and on how many days.
        var (days, running, order, top10) = Daily(d);
        var ledDays = new Dictionary<int, int>();
        var everTop10 = new HashSet<int>();
        foreach (var dayTop in top10)
        {
            everTop10.UnionWith(dayTop);
            if (dayTop.Count > 0) ledDays[dayTop[0]] = ledDays.GetValueOrDefault(dayTop[0]) + 1;
        }
        int last = days - 1;
        var bars = order.Where(k => running[k][last] > 0).Take(PeriodTop).ToList();
        var extra = order.Where(k => everTop10.Contains(k) && !bars.Contains(k)).ToList();
        var all = bars.Concat(extra).ToList();
        // Each shown person's rank among all contacts at the end of each day (ties share one, as on the cards); 0 while
        // they have no messages yet.
        var ranks = all.ToDictionary(k => k, k => new int[days]);
        for (int i = 0; i < days; i++)
            foreach (int k in all)
                ranks[k][i] = running[k][i] == 0 ? 0 : 1 + running.Count(t => t[i] > running[k][i]);

        long most = Math.Max(1, all.Count == 0 ? 1 : all.Max(k => running[k][last]));
        double BarWidth(double v) => (BarsRight - BarsLeft) * BarShare(v, most, log);
        int RowY(int b) => top + b * row + (b >= bars.Count ? extraGap : 0);
        int plotBottom = Math.Max(ChartPlotTop + 200, RowY(all.Count) + (log ? 12 : -10));

        var s = new StringBuilder();
        // On a log scale a faint line at 1, 10, 100... with its number under the bars, to read them by.
        if (log && all.Count > 0)
            foreach (long tick in Powers(most))
            {
                double x = BarsLeft + BarWidth(tick);
                s.Append($"""<line x1="{F(x)}" y1="{top - 4}" x2="{F(x)}" y2="{RowY(all.Count) - 2}" stroke="#e3e3e3" stroke-width="1"/>""" + "\n");
                s.Append(Text((int)Math.Round(x), RowY(all.Count) + 12, tick.ToString("N0", S.Culture), Font, 11, fill: "#777", anchor: "middle"));
            }
        if (extra.Count > 0)
            s.Append(Text(BarsLeft, RowY(bars.Count) - 9, S.Charts.GrowthExtras(PeriodTop), Font, 12, fill: "#555"));
        for (int b = 0; b < all.Count; b++)
        {
            int k = all[b];
            var (colour, _, ink, _) = d.Style(k);
            long total = running[k][last];
            s.Append($"""<g id="g{b}" transform="translate(0,{RowY(b)})"><title>{Esc(S.Charts.GrowthTip(d.Label[k], total, ledDays.GetValueOrDefault(k)))}</title>""" + "\n");
            s.Append(Text(BarsLeft - 10, barHeight / 2 + 5, d.Label[k], Font, 14, bold: true, fill: ink, anchor: "end"));
            s.Append($"""<rect x="{BarsLeft}" y="0" width="{F(BarWidth(total))}" height="{barHeight}" rx="4" fill="{colour}"/>""" + "\n");
            s.Append($"""<text class="v" x="{F(BarsLeft + BarWidth(total) + 8)}" y="{barHeight / 2 + 5}" font-family="{Font}" font-size="13" fill="#000">{Esc(S.Charts.GrowthValue(total, ranks[k][last]))}</text>""" + "\n");
            s.Append("</g>\n");
        }
        s.Append(DateText(d, top));

        if (animated && all.Count > 0)
        {
            string values = string.Join(",", all.Select(k => $"[{string.Join(",", running[k])}]"));
            string places = string.Join(",", all.Select(k => $"[{string.Join(",", ranks[k])}]"));
            s.Append($$"""
                <script><![CDATA[
                (function () {
                  const V = [{{values}}];
                  const R = [{{places}}];
                  const days = {{days}}, msPerDay = {{RaceMsPerDay}}, hold = {{RaceHoldMs}};
                  const dates = {{DayLabelsJs(d, days)}};
                  const x0 = {{BarsLeft}}, length0 = {{F(BarsRight - BarsLeft)}}, most = {{most}};
                  {{BarShareJs(log)}}
                  const bars = V.map((v, b) => {
                    const g = document.getElementById("g" + b);
                    return { v: v, r: R[b], rect: g.querySelector("rect"), num: g.querySelector("text.v") };
                  });
                  const date = document.getElementById("date");
                  const length = days * msPerDay + hold;
                  let start = null;
                  function frame(now) {
                    if (start === null) start = now;
                    const f = Math.min(((now - start) % length) / msPerDay, days - 1);
                    const i = Math.floor(f), j = Math.min(i + 1, days - 1), a = f - i, shown = Math.round(f);
                    bars.forEach(b => {
                      const value = b.v[i] + (b.v[j] - b.v[i]) * a, w = length0 * share(value, most);
                      b.rect.setAttribute("width", w.toFixed(1));
                      b.num.setAttribute("x", (x0 + w + 8).toFixed(1));
                      const rank = b.r[shown];
                      b.num.textContent = {{S.Charts.GrowthValueJs}};
                    });
                    date.textContent = dates[Math.round(f)];
                    requestAnimationFrame(frame);
                  }
                  requestAnimationFrame(frame);
                })();
                ]]></script>

                """);
        }

        return Frame(d, BarsTitle(S.Charts.GrowthTitle(d.P.AllTime, d.P.Year, d.P.Start.Year), log), S.Charts.GrowthSubtitle(d.P.AllTime, d.Mine, PeriodTop),
            s.ToString(), plotBottom, (log ? S.Charts.BarsLog : "") + S.Charts.Play);
    }
}
