using System.Text;

namespace WaTool;

/// <summary>
/// The calendar (Calendar.svg in the Wrapped folder): every day of the year as a square, weeks as columns from Monday,
/// coloured by how many counted messages it had, in 5 steps of one green; days after the backup are outlines. For all
/// time a strip like that per year, the newest on top, days before the first counted message outlined too. Beside it
/// the person of the day: the same grid, each day in the colour of the person with the most messages that day.
/// </summary>
static partial class Wrapped
{
    // Light to dark, one hue; no messages is the grey.
    static readonly string[] CalendarSteps = ["#c7e9b4", "#8fd07a", "#55b24a", "#2a8a2c", "#0e5c18"];
    const string CalendarNone = "#ebedf0";

    const int CalendarX0 = 90, CalendarPitch = 20, CalendarCell = 17;

    /// <summary>
    /// The period's days as squares, weeks as columns from Monday, a strip per year in all time (newest on top); days
    /// outside the period outlined. Each day's fill, tooltip and class (or none) come from day. Gives the y under the
    /// last strip.
    /// </summary>
    static int CalendarGrid(StringBuilder s, ChartData d, Func<DateTime, (string Fill, string Tip, string? Class)> day)
    {
        const int x0 = CalendarX0, pitch = CalendarPitch, cell = CalendarCell;
        DateTime firstDay = d.P.Start, lastDay = d.P.LastDay.Date;
        var years = d.P.AllTime ? Enumerable.Range(firstDay.Year, lastDay.Year - firstDay.Year + 1).Reverse().ToList() : [d.P.Year];
        var weekdays = MondayFirst.Select(S.Culture.DateTimeFormat.GetAbbreviatedDayName).ToArray();
        int gridTop = ChartPlotTop + 20, stripPitch = 7 * pitch + 36;
        foreach (int year in years)
        {
            // A year's grid: the weekdays (for all time the year) on the left, month names above.
            var first = new DateTime(year, 1, 1);
            var monday = first.AddDays(-WeekdayIndex(first));
            if (d.P.AllTime) s.Append(Text(x0 - 12, gridTop + 3 * pitch + 14, year.ToString(En), Font, 15, bold: true, anchor: "end"));
            else for (int r = 0; r < 7; r++) s.Append(Text(x0 - 10, gridTop + r * pitch + 13, weekdays[r], Font, 11, fill: "#555", anchor: "end"));
            for (var t = first; t.Year == year; t = t.AddDays(1))
            {
                int col = (t - monday).Days / 7, r = WeekdayIndex(t);
                double x = x0 + col * pitch, y = gridTop + r * pitch;
                if (t.Day == 1) s.Append(Text((int)x, gridTop - 8, t.ToString(S.Dates.MonthShort, S.Culture).ToUpper(S.Culture), Font, 12, bold: true));
                if (t > lastDay || t < firstDay)
                {
                    s.Append($"""<rect x="{F(x + 0.5)}" y="{F(y + 0.5)}" width="{cell - 1}" height="{cell - 1}" rx="3" fill="none" stroke="#dddddd"/>""" + "\n");
                    continue;
                }
                var (fill, tip, cls) = day(t);
                string attr = cls is null ? "" : $" class=\"{cls}\"";
                s.Append($"""<rect{attr} x="{F(x)}" y="{F(y)}" width="{cell}" height="{cell}" rx="3" fill="{fill}"><title>{Esc(tip)}</title></rect>""" + "\n");
            }
            gridTop += stripPitch;
        }
        return gridTop - stripPitch + 7 * pitch;
    }

    static string Calendar(ChartData d)
    {
        const int x0 = CalendarX0, cell = CalendarCell;
        long N(DateTime day) => d.DaysThis.GetValueOrDefault(day);
        DateTime firstDay = d.P.Start, lastDay = d.P.LastDay.Date;
        var shown = Enumerable.Range(0, (lastDay - firstDay).Days + 1).Select(i => firstDay.AddDays(i)).ToList();

        // Steps by fifths of the days that had messages, so the colours spread over the period whatever the numbers.
        var counted = shown.Where(day => N(day) > 0).Select(N).Order().ToList();
        long[] limits = [.. Enumerable.Range(1, 4).Select(q => counted.Count == 0 ? 0 : counted[(int)Math.Floor((counted.Count - 1) * q / 5.0)])];
        int Step(long n) => limits.Count(l => n > l);
        // The steps' ranges, for the key: from just above the step below to the step's limit.
        var ranges = Enumerable.Range(0, 5).Select(i =>
        {
            long low = i == 0 ? 1 : limits[i - 1] + 1, high = i == 4 ? (counted.Count == 0 ? 0 : counted[^1]) : limits[i];
            return low >= high ? (low > high ? "" : Plain(low)) : $"{low}-{high}";
        }).ToList();

        var s = new StringBuilder();
        int gridEnd = CalendarGrid(s, d, day => (N(day) == 0 ? CalendarNone : CalendarSteps[Step(N(day))],
                                                  S.Charts.CalendarTip(d.P.Day(day, S.Dates.Weekday, S.Dates.WeekdayLong), N(day)), null));

        // The key: fewer, the grey and the 5 steps with their ranges, more.
        int keyY = gridEnd + 34;
        double kx = x0;
        s.Append(Text((int)kx, keyY + 13, S.Charts.Fewer, Font, 12, fill: "#555"));
        kx += Width(S.Charts.Fewer, 12, false) + 10;
        foreach (var (fill, range) in new[] { (CalendarNone, "0") }.Concat(CalendarSteps.Zip(ranges)))
        {
            s.Append($"""<rect x="{F(kx)}" y="{keyY}" width="{cell}" height="{cell}" rx="3" fill="{fill}"/>""" + "\n");
            s.Append(Text((int)Math.Round(kx + cell / 2.0), keyY + cell + 14, range, Font, 10, fill: "#555", anchor: "middle"));
            kx += Math.Max(cell + 6, Width(range, 10, false) + 10);
        }
        s.Append(Text((int)kx + 4, keyY + 13, S.Charts.MoreKey, Font, 12, fill: "#555"));

        // The busiest day and the quiet ones, on the right of the key.
        var top = shown.OrderByDescending(N).ThenBy(day => day).First();
        int none = shown.Count(day => N(day) == 0);
        s.Append(Text(ChartWidth - 50, keyY + 13, S.Charts.CalendarBusiest(d.P.Day(top, S.Dates.Weekday, S.Dates.WeekdayLong), N(top), none), Font, 13, anchor: "end"));

        return Frame(d, S.Charts.CalendarTitle(d.P.AllTime, d.P.Year, d.P.Day(firstDay)), S.Charts.CalendarSubtitle(d.Mine),
            s.ToString(), keyY + cell + 20, S.Charts.HoverDay);
    }
}
