using System.Text;
using System.Text.Json;

namespace WaTool;

/// <summary>
/// The bar race (Race.svg in the Wrapped folder): the top 10 as bars that grow and swap places day by day, the date in
/// the corner. The SVG holds each day's numbers and a small script that plays them when it's opened in a browser
/// (about 40 seconds for a year, a pause, then again); without the script, and in the PNG, it shows the last day.
/// Here too what the race and growth (WrappedGrowth.cs) share: the bars' scale and each day's totals.
/// </summary>
static partial class Wrapped
{
    const int RaceMsPerDay = 114, RaceHoldMs = 3000; // 0.8 s a week
    const int RaceSwapMs = 200; // time constant of a change of place: most of the way in 0.6 s
    /// <summary>Where the race's and growth's bars start (their names to the left) and their longest ends.</summary>
    const int BarsLeft = 230, BarsRight = ChartWidth - 20 - 120;
    /// <summary>
    /// How much of the bars' length a count gets, against the biggest, on a straight scale or (log) a logarithmic one
    /// of 1 + the count; the same sum in the scripts.
    /// </summary>
    static double BarShare(double v, double max, bool log) => log ? Math.Log(1 + v) / Math.Log(1 + max) : v / max;
    static string BarShareJs(bool log) => $"const share = (v, max) => {(log ? "Math.log(1 + v) / Math.log(1 + max)" : "v / max")};";
    static string BarsTitle(string title, bool log) => log ? S.Charts.LogTitle(title) : title;

    /// <summary>Each day's date as the race and growth show it, as a script's array.</summary>
    static string DayLabelsJs(ChartData d, int days) =>
        JsonSerializer.Serialize(Enumerable.Range(0, days).Select(i => d.P.Day(d.Start.AddDays(i))).ToList());

    /// <summary>
    /// The days from the period's start to its last day; each contact's running total to the end of each day; everyone
    /// in the order that breaks a tie on a day (the period's total, then the name, as on the other charts); and each
    /// day's top 10 in that order.
    /// </summary>
    sealed record DailyTotals(int Days, List<long[]> Running, List<int> Order, List<List<int>> Top10);

    static DailyTotals Daily(ChartData d) => d.DailyTotals ??= MakeDaily(d);

    static DailyTotals MakeDaily(ChartData d)
    {
        int days = (d.P.LastDay.Date - d.Start).Days + 1;
        var running = d.Contacts.Select(p =>
        {
            var totals = new long[days];
            foreach (var (day, n) in p.C.Days)
                if ((day - d.Start).Days is var i && i >= 0 && i < days) totals[i] += n.Them + n.Me;
            for (int i = 1; i < days; i++) totals[i] += totals[i - 1];
            return totals;
        }).ToList();
        var order = Enumerable.Range(0, d.Contacts.Count)
            .OrderByDescending(k => d.Contacts[k].C.Total).ThenBy(k => d.Contacts[k].Name, StringComparer.Ordinal).ToList();
        var top10 = Enumerable.Range(0, days) // a stable sort: ties keep the order
            .Select(i => order.Where(k => running[k][i] > 0).OrderByDescending(k => running[k][i]).Take(10).ToList()).ToList();
        return new DailyTotals(days, running, order, top10);
    }

    /// <summary>The date above the bars, the last day's; the scripts change it as they play.</summary>
    static string DateText(ChartData d, int top) =>
        $"""<text id="date" x="{ChartWidth - 50}" y="{top - 16}" font-family="{Font}" font-size="44" font-weight="bold" fill="#c8c8c8" text-anchor="end">{Esc(d.P.Day(d.P.LastDay))}</text>""" + "\n";

    /// <param name="animated">False leaves the script out: the last day, for the PNG.</param>
    /// <param name="log">The bars on a logarithmic scale, for the twin beside it.</param>
    static string Race(ChartData d, bool animated, bool log)
    {
        const int row = 50, barHeight = 38;
        int top = ChartPlotTop + 40, plotBottom = top + 10 * row - 20; // the date above the bars

        // Each contact's place on each day, and everyone who's ever in the top 10.
        var (days, running, order, top10) = Daily(d);
        var slots = d.Contacts.Select(_ => new int[days]).ToList(); // 0-9, or 10 for out of the top 10
        var racers = new HashSet<int>();
        for (int i = 0; i < days; i++)
        {
            foreach (var k in order) slots[k][i] = 10;
            for (int place = 0; place < top10[i].Count; place++) { slots[top10[i][place]][i] = place; racers.Add(top10[i][place]); }
        }
        var bars = racers.OrderBy(k => slots[k][^1]).ThenByDescending(k => running[k][^1]).ToList();

        int last = days - 1;
        long leader = Math.Max(1, bars.Max(k => running[k][last]));
        double BarWidth(int k) => (BarsRight - BarsLeft) * BarShare(running[k][last], leader, log);

        var s = new StringBuilder();
        s.Append($"""<clipPath id="bars"><rect x="20" y="{top - 4}" width="{ChartWidth - 40}" height="{10 * row + 4}"/></clipPath>""" + "\n");
        s.Append("""<g clip-path="url(#bars)">""" + "\n");
        for (int b = bars.Count - 1; b >= 0; b--)
        {
            int k = bars[b];
            string colour = d.Style(k).Colour;
            s.Append($"""<g id="b{b}" transform="translate(0,{top + slots[k][last] * row})">""" + "\n");
            s.Append(Text(BarsLeft - 10, barHeight / 2 + 6, d.Label[k], Font, 16, bold: true, anchor: "end"));
            s.Append($"""<rect x="{BarsLeft}" y="0" width="{F(BarWidth(k))}" height="{barHeight}" rx="4" fill="{colour}"/>""" + "\n");
            s.Append($"""<text class="v" x="{F(BarsLeft + BarWidth(k) + 8)}" y="{barHeight / 2 + 6}" font-family="{Font}" font-size="15" fill="#000">{Plain(running[k][last])}</text>""" + "\n");
            s.Append("</g>\n");
        }
        s.Append("</g>\n");
        s.Append(DateText(d, top));

        if (animated)
        {
            // Per bar, each day's total and place; the script moves between days smoothly.
            string people = string.Join(",", bars.Select(k =>
                $"[[{string.Join(",", running[k])}],[{string.Join(",", slots[k])}]]"));
            s.Append($$"""
                <script><![CDATA[
                (function () {
                  const P = [{{people}}];
                  const days = {{days}}, msPerDay = {{RaceMsPerDay}}, hold = {{RaceHoldMs}};
                  const dates = {{DayLabelsJs(d, days)}};
                  const x0 = {{BarsLeft}}, right = {{BarsRight}}, top = {{top}}, row = {{row}};
                  {{BarShareJs(log)}}
                  const bars = P.map((p, b) => {
                    const g = document.getElementById("b" + b);
                    return { v: p[0], s: p[1], g: g, rect: g.querySelector("rect"), num: g.querySelector("text.v") };
                  });
                  const date = document.getElementById("date");
                  const length = days * msPerDay + hold;
                  let start = null, before = null;
                  function frame(now) {
                    if (start === null) start = now;
                    // Places glide over about 0.6 s rather than jumping within one day.
                    const ease = before === null ? 1 : 1 - Math.exp(-(now - before) / {{RaceSwapMs}});
                    before = now;
                    const f = Math.min(((now - start) % length) / msPerDay, days - 1);
                    const i = Math.floor(f), j = Math.min(i + 1, days - 1), a = f - i;
                    const values = bars.map(b => b.v[i] + (b.v[j] - b.v[i]) * a);
                    const leader = Math.max(1, ...values);
                    bars.forEach((b, n) => {
                      const w = (right - x0) * share(values[n], leader);
                      const target = top + (b.s[i] + (b.s[j] - b.s[i]) * a) * row;
                      const y = b.y === undefined ? target : b.y + (target - b.y) * ease;
                      b.y = y;
                      b.g.setAttribute("transform", "translate(0," + y.toFixed(1) + ")");
                      b.rect.setAttribute("width", w.toFixed(1));
                      b.num.setAttribute("x", (x0 + w + 8).toFixed(1));
                      b.num.textContent = Math.round(values[n]);
                    });
                    date.textContent = dates[Math.round(f)];
                    requestAnimationFrame(frame);
                  }
                  requestAnimationFrame(frame);
                })();
                ]]></script>

                """);
        }

        return Frame(d, BarsTitle(S.Charts.RaceTitle(d.P.AllTime, d.P.Year, d.P.Start.Year), log), S.Charts.RaceSubtitle(d.P.AllTime, d.Mine),
            s.ToString(), plotBottom, (log ? S.Charts.BarsLog : "") + S.Charts.Play);
    }
}
