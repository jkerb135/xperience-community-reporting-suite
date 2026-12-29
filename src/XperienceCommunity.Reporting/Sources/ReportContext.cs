using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Traffic;

namespace XperienceCommunity.Reporting;

/// <summary>
/// What one tile load asks a data source or widget for: the date range, the previous period of equal length, its filter values, and the
/// contact model in use.
/// </summary>
public sealed class ReportContext
{
    /// <summary>Creates a context and works out the previous period. The library creates the contexts of tiles; create one yourself to test a data source or widget.</summary>
    /// <param name="from">First day of the range, in the server's time zone.</param>
    /// <param name="to">Last day of the range; not before <paramref name="from"/>.</param>
    /// <param name="filters">Selected values of the filters it declared, by filter identifier; a filter left at "All" is absent, any other has at least one value.</param>
    /// <param name="customerDataPlatform">Whether Customer Data Platform is on.</param>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="to"/> is before <paramref name="from"/>, or the previous period would start before <see cref="DateOnly.MinValue"/>.</exception>
    public ReportContext(DateOnly from, DateOnly to, IReadOnlyDictionary<string, IReadOnlyList<string>> filters, bool customerDataPlatform)
    {
        ArgumentNullException.ThrowIfNull(filters);
        ArgumentOutOfRangeException.ThrowIfLessThan(to, from);
        From = from;
        To = to;
        Filters = filters;
        CustomerDataPlatform = customerDataPlatform;

        // The previous period is as long as the range and ends the day before it starts.
        int days = to.DayNumber - from.DayNumber + 1;
        PreviousTo = from.AddDays(-1);
        PreviousFrom = from.AddDays(-days);
    }

    /// <summary>Gets the first day of the range, in the server's time zone, included.</summary>
    public DateOnly From { get; }

    /// <summary>Gets the last day of the range, in the server's time zone, included; never after today.</summary>
    public DateOnly To { get; }

    /// <summary>Gets the first day of the previous period, which has as many days as the range.</summary>
    public DateOnly PreviousFrom { get; }

    /// <summary>Gets the last day of the previous period: the day before <see cref="From"/>.</summary>
    public DateOnly PreviousTo { get; }

    /// <summary>Gets the first day of the same period last year: <see cref="From"/> one year earlier, with February 28 for February 29.</summary>
    /// <exception cref="ArgumentOutOfRangeException">When the range starts in the year 1.</exception>
    public DateOnly LastYearFrom => From.AddYears(-1);

    /// <summary>Gets the last day of the same period last year: <see cref="To"/> one year earlier, with February 28 for February 29.</summary>
    /// <exception cref="ArgumentOutOfRangeException">When the range ends in the year 1.</exception>
    public DateOnly LastYearTo => To.AddYears(-1);

    /// <summary>
    /// Gets the selected values of each filter it declared, by filter identifier (case-insensitive); data that matches any of them is shown.
    /// A filter left at "All" has no entry, any other has at least one value, and filters it didn't declare never appear. Every value is one
    /// of the filter's own options.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Filters { get; }

    /// <summary>
    /// Gets whether Customer Data Platform is on. With it, people are profiles (each linked to one contact) and some data, such as custom
    /// activities and emails, isn't recorded; branch on it when the two models need different queries.
    /// </summary>
    public bool CustomerDataPlatform { get; }

    /// <summary>What <see cref="Date"/> holds for a tile that ignores the range.</summary>
    public const string AllDates = "";

    /// <summary>
    /// Gets the identifier of the date the tile follows, when it isn't the data source's time dimension: one declared with <c>AdditionalDate</c>,
    /// or <see cref="AllDates"/> for a tile that ignores the range. Null for the time dimension, and for a widget.
    /// </summary>
    public string? Date { get; init; }

    /// <summary>Gets the extenders of the data source being loaded with the tile's settings of each, in the order they run; none for a context created in a test.</summary>
    internal IReadOnlyList<AppliedExtender> Extenders { get; init; } = [];

    /// <summary>Gets the workspaces and channels whose single records the person may see; null for all. Totals ignore it, so that they are the same for everyone.</summary>
    internal IReadOnlyList<ReportWorkspace>? VisiblePlaces { get; init; }

    /// <summary>Gets the rule for the test traffic to leave out; null for none, for a data source it doesn't apply to and for a context created in a test.</summary>
    internal TrafficRule? TestTraffic { get; init; }

    /// <summary>Gives the context of the previous period, for a comparison query.</summary>
    /// <returns>The same filters and contact model over <see cref="PreviousFrom"/> to <see cref="PreviousTo"/>.</returns>
    internal ReportContext ForPreviousPeriod() => With(PreviousFrom, PreviousTo, Date);

    /// <summary>Gives the context of the same period last year, for a comparison query.</summary>
    /// <returns>The same filters and contact model over <see cref="LastYearFrom"/> to <see cref="LastYearTo"/>.</returns>
    internal ReportContext ForLastYear() => With(LastYearFrom, LastYearTo, Date);

    /// <summary>
    /// Works out how much of a monthly amount, such as a target, falls into the range: each month counts by the share of its days in the range. For 7
    /// days of a month with 30 days, 3,000 per month is 700.
    /// </summary>
    /// <param name="perMonth">The amount per month.</param>
    /// <returns>The amount for the range.</returns>
    public decimal ShareOfMonthly(decimal perMonth)
    {
        decimal share = 0;
        for (var day = From; day <= To;)
        {
            int daysInMonth = DateTime.DaysInMonth(day.Year, day.Month);
            int counted = Math.Min(daysInMonth - day.Day, To.DayNumber - day.DayNumber) + 1;
            share += perMonth * counted / daysInMonth;
            day = day.AddDays(counted);
        }

        return share;
    }

    /// <summary>Gives this context for a part of its range.</summary>
    /// <param name="from">The first day; one before the range counts as the range's first.</param>
    /// <param name="to">The last day; one after the range counts as the range's last.</param>
    /// <returns>The same filters, contact model and date over the days both have.</returns>
    internal ReportContext ForPart(DateOnly from, DateOnly to) =>
        With(from > From ? from : From, to < To ? to : To, Date);

    /// <summary>Gives this context for a tile that follows a date.</summary>
    /// <param name="date">What <see cref="Date"/> holds.</param>
    /// <returns>The same range, filters and contact model.</returns>
    internal ReportContext For(string? date) => date == Date ? this : With(From, To, date);

    /// <summary>Gives this context over other days.</summary>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day.</param>
    /// <param name="date">What <see cref="Date"/> holds.</param>
    /// <returns>Everything else as here.</returns>
    private ReportContext With(DateOnly from, DateOnly to, string? date) =>
        new(from, to, Filters, CustomerDataPlatform) { Date = date, Extenders = Extenders, VisiblePlaces = VisiblePlaces, TestTraffic = TestTraffic };
}
