namespace XperienceCommunity.Reporting;

/// <summary>What one tile load asks a widget for: the date range, the previous period of equal length, and the widget's filter values.</summary>
public sealed class ReportContext
{
    /// <summary>Creates a context and works out the previous period.</summary>
    /// <param name="from">First day of the range, UTC.</param>
    /// <param name="to">Last day of the range, UTC; not before <paramref name="from"/>.</param>
    /// <param name="filters">Selected values of the filters the widget declared, by filter identifier; a filter left at "All" is absent.</param>
    /// <exception cref="ArgumentOutOfRangeException">When the previous period would start before <see cref="DateOnly.MinValue"/>.</exception>
    internal ReportContext(DateOnly from, DateOnly to, IReadOnlyDictionary<string, string> filters)
    {
        From = from;
        To = to;
        Filters = filters;

        // The previous period is as long as the range and ends the day before it starts.
        var days = to.DayNumber - from.DayNumber + 1;
        PreviousTo = from.AddDays(-1);
        PreviousFrom = from.AddDays(-days);
    }

    /// <summary>Gets the first day of the range, UTC, included.</summary>
    public DateOnly From { get; }

    /// <summary>Gets the last day of the range, UTC, included; never after today.</summary>
    public DateOnly To { get; }

    /// <summary>Gets the first day of the previous period, which has as many days as the range.</summary>
    public DateOnly PreviousFrom { get; }

    /// <summary>Gets the last day of the previous period: the day before <see cref="From"/>.</summary>
    public DateOnly PreviousTo { get; }

    /// <summary>
    /// Gets the selected value of each filter the widget declared, by filter identifier (case-insensitive). A filter left at "All" has
    /// no entry, and filters the widget didn't declare never appear. Every value is one of the filter's own options.
    /// </summary>
    public IReadOnlyDictionary<string, string> Filters { get; }
}
