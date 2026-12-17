using System.Text;

namespace WaTool;

/// <summary>
/// The person of the day ("Person of the day.svg" in the Wrapped folder): the calendar's grid, each day in the colour
/// of the person with the most counted messages that day, as on the other charts (ties to the bigger period total).
/// Those the other charts grey, and anyone else, share the grey. Under it, a key with how many days each person led.
/// </summary>
static partial class Wrapped
{
    static string PersonOfTheDay(ChartData d)
    {
        var (days, running, order, _) = Daily(d);
        long On(int k, int i) => running[k][i] - (i == 0 ? 0 : running[k][i - 1]);
        // Each day's person (the first of the most in the tie order) and their count and the day's, or -1 without messages.
        var winner = new int[days];
        var counts = new (long Theirs, long All)[days];
        for (int i = 0; i < days; i++)
        {
            int best = -1; long most = 0, all = 0;
            foreach (int k in order)
            {
                long n = On(k, i);
                all += n;
                if (n > most) (best, most) = (k, n);
            }
            winner[i] = best;
            counts[i] = (most, all);
        }
        // Each day's group: its coloured person, -1 for anyone else, -2 without messages. The key lists the groups by
        // how many days each had, the coloured people first (most first), then anyone else and the days without messages.
        int Group(int k) => k < 0 ? -2 : d.People.Contains(k) ? k : -1;
        var led = winner.GroupBy(Group).ToDictionary(g => g.Key, g => g.Count());
        var groups = led.Keys.Where(k => k >= 0).OrderByDescending(k => led[k]).ThenBy(k => order.IndexOf(k))
            .Concat(new[] { -1, -2 }.Where(led.ContainsKey)).ToList();
        var cls = groups.Select((g, n) => (g, n)).ToDictionary(x => x.g, x => $"k{x.n}"); // a group's class; every day and key entry also has "pd"
        string Fill(int g) => g == -2 ? CalendarNone : g == -1 ? ChartGrey : d.Style(g).Colour;
        string Name(int g) => g == -2 ? S.Charts.NoMessages : g == -1 ? S.Charts.AnyoneElse : d.Label[g];

        var s = new StringBuilder();
        int gridEnd = CalendarGrid(s, d, day =>
        {
            int i = (day - d.Start).Days, k = winner[i], g = Group(k);
            string when = d.P.Day(day, S.Dates.Weekday, S.Dates.WeekdayLong);
            return (Fill(g), k < 0 ? S.Charts.DayNoMessages(when) : S.Charts.DayPersonTip(when, d.Label[k], counts[i].Theirs, counts[i].All), "pd " + cls[g]);
        });

        int y = gridEnd + 30;
        s.Append(Text(CalendarX0, y + 13, S.Charts.DaysLedKey, Font, 13, bold: true));
        double x = CalendarX0 + Width(S.Charts.DaysLedKey, 13, true) + 14, right = ChartWidth - 50;
        foreach (int g in groups)
        {
            string label = S.Charts.DaysLed(Name(g), led[g]);
            double w = CalendarCell + 6 + Width(label, 12, false) + 18;
            if (x + w > right) { x = CalendarX0; y += 26; }
            s.Append($"""<g class="pd {cls[g]}"><rect x="{F(x)}" y="{y}" width="{CalendarCell}" height="{CalendarCell}" rx="3" fill="{Fill(g)}"/>""" + "\n");
            s.Append(Text((int)Math.Round(x + CalendarCell + 6), y + 13, label, Font, 12, fill: "#333") + "</g>\n");
            x += w;
        }

        // Hovering a day or a key's entry in a browser fades every day and entry of the other groups.
        var css = new StringBuilder(".pd { transition: opacity 0.1s; }\n");
        foreach (string c in cls.Values)
            css.Append($"svg:has(.{c}:hover) .pd:not(.{c}) {{ opacity: 0.15; }}\n");

        return Frame(d, S.Charts.PersonOfTheDayTitle(d.P.AllTime, d.P.Year, d.P.Day(d.P.Start)), S.Charts.PersonOfTheDaySubtitle(d.Mine),
            s.ToString(), y + CalendarCell + 16, S.Charts.RanksTies(d.P.AllTime) + " " + S.Charts.HoverDay, css.ToString());
    }
}
