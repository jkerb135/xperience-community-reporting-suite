namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>When a report is due and which days it covers. All times are wall-clock times of the server.</summary>
/// <param name="Frequency">How often.</param>
/// <param name="Weekday">The day of a weekly report; other frequencies ignore it.</param>
/// <param name="Hour">The hour, 0 to 23.</param>
internal sealed record ReportSchedule(ReportFrequency Frequency, DayOfWeek Weekday, int Hour)
{
    /// <summary>Finds the latest moment, up to now, a report was due.</summary>
    /// <param name="now">The server's time.</param>
    /// <returns>The moment, on the hour.</returns>
    public DateTime LastDue(DateTime now)
    {
        // Wall-clock times on purpose: when clocks go back the repeated hour is the same moment, so nothing is due twice; when they go forward
        // a report of the missing hour is due as soon as the clock is past it.
        var today = now.Date.AddHours(Hour);
        switch (Frequency)
        {
            case ReportFrequency.Daily:
                return today <= now ? today : today.AddDays(-1);
            case ReportFrequency.Weekly:
                var thatDay = today.AddDays(-(((int)now.DayOfWeek - (int)Weekday + 7) % 7));
                return thatDay <= now ? thatDay : thatDay.AddDays(-7);
            case ReportFrequency.Monthly:
                var first = today.AddDays(1 - now.Day);
                return first <= now ? first : first.AddMonths(-1);
            default:
                throw new InvalidOperationException($"{Frequency} isn't a report frequency.");
        }
    }

    /// <summary>Gives the days a report covers. They end the day before it is due, because that day isn't over.</summary>
    /// <param name="due">When the report was due.</param>
    /// <returns>The first and last day.</returns>
    public (DateOnly From, DateOnly To) Period(DateTime due)
    {
        var day = DateOnly.FromDateTime(due);
        var from = Frequency switch
        {
            ReportFrequency.Daily => day.AddDays(-1),
            ReportFrequency.Weekly => day.AddDays(-7),
            ReportFrequency.Monthly => day.AddMonths(-1),
            _ => throw new InvalidOperationException($"{Frequency} isn't a report frequency."),
        };
        return (from, day.AddDays(-1));
    }
}
