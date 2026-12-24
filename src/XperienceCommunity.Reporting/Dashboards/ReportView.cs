using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting;

/// <summary>
/// How a data source tile created in code shows its data. Measures and fields are named by the identifiers the data source declares in
/// <c>Describe</c>; <see cref="DashboardProvisioner.Ensure"/> checks them against the data source.
/// </summary>
public sealed class ReportView
{
    /// <summary>Wraps a view.</summary>
    /// <param name="view">The view as a tile stores it.</param>
    internal ReportView(TileView view) => View = view;

    /// <summary>Gets the view as a tile stores it; never changed after creation.</summary>
    internal TileView View { get; }

    /// <summary>Gives this view following another date of its data source than the time dimension.</summary>
    /// <param name="date">The identifier of a date the data source declares with <c>AdditionalDate</c>.</param>
    /// <returns>A new view; this one doesn't change.</returns>
    /// <exception cref="ArgumentException">When <paramref name="date"/> is empty.</exception>
    public ReportView ByDate(string date)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(date);
        return With(date);
    }

    /// <summary>Gives this view ignoring the dashboard's range. Only a data source that is an SQL data source, or has no time dimension, offers it.</summary>
    /// <returns>A new view; this one doesn't change.</returns>
    public ReportView ForAllDates() => With(ReportContext.AllDates);

    /// <summary>Copies the view with a date.</summary>
    /// <param name="date">What the view stores.</param>
    /// <returns>The copy.</returns>
    private ReportView With(string date)
    {
        ReportViews.TryRead(ReportViews.Write(View), out var copy);
        copy!.Date = date;
        return new(copy);
    }

    /// <summary>Shows one measure as a big number.</summary>
    /// <param name="measure">The measure's identifier.</param>
    /// <param name="compare">Whether to also show the change from the previous period.</param>
    /// <returns>The view.</returns>
    public static ReportView Number(string measure, bool compare = false) =>
        new(new TileView { Kind = ReportViewKind.Number, Measures = [measure], Compare = compare ? ReportComparison.PreviousPeriod : ReportComparison.None });

    /// <summary>Shows one measure as a big number, compared with another period or a target.</summary>
    /// <param name="measure">The measure's identifier.</param>
    /// <param name="compareWith">What the number is compared with.</param>
    /// <param name="target">
    /// The number to reach, greater than 0, for <see cref="ReportComparison.Target"/>; ignored otherwise. It has the measure's own unit, so 0.25 for 25%.
    /// It is per month, and the range takes its share by days, unless the measure is declared with <c>additive: false</c>, such as an average.
    /// </param>
    /// <returns>The view.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="compareWith"/> isn't a comparison, or there is no target greater than 0 to compare with.</exception>
    public static ReportView Number(string measure, ReportComparison compareWith, decimal? target = null)
    {
        if (!Enum.IsDefined(compareWith))
        {
            throw new ArgumentOutOfRangeException(nameof(compareWith), compareWith, null);
        }

        bool hasTarget = compareWith == ReportComparison.Target;
        if (hasTarget && target is not > 0)
        {
            throw new ArgumentOutOfRangeException(nameof(target), target, "A target must be greater than 0.");
        }

        return new(new TileView { Kind = ReportViewKind.Number, Measures = [measure], Compare = compareWith, Target = hasTarget ? target : null });
    }

    /// <summary>Shows 1 to 6 measures over time, one line each. The data source needs a time dimension.</summary>
    /// <param name="measures">The measures' identifiers.</param>
    /// <param name="grain">The time buckets.</param>
    /// <returns>The view.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="measures"/> is null.</exception>
    public static ReportView Line(IEnumerable<string> measures, ReportGrain grain = ReportGrain.Day)
    {
        ArgumentNullException.ThrowIfNull(measures);
        return new(new TileView { Kind = ReportViewKind.Line, Measures = [.. measures], Grain = grain });
    }

    /// <summary>
    /// Shows one measure over time, split into a line for each of the 5 largest values of a dimension and one for the rest. The data
    /// source needs a time dimension.
    /// </summary>
    /// <param name="measure">The measure's identifier.</param>
    /// <param name="splitBy">The dimension's identifier.</param>
    /// <param name="grain">The time buckets.</param>
    /// <returns>The view.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="splitBy"/> is null.</exception>
    public static ReportView Line(string measure, string splitBy, ReportGrain grain = ReportGrain.Day)
    {
        ArgumentNullException.ThrowIfNull(splitBy);
        return new(new TileView { Kind = ReportViewKind.Line, Measures = [measure], SplitBy = splitBy, Grain = grain });
    }

    /// <summary>Shows one measure by one field as horizontal bars, largest first; grouped by the date, every period of the range in date order.</summary>
    /// <param name="groupBy">The field's identifier.</param>
    /// <param name="measure">The measure's identifier.</param>
    /// <param name="topN">The most groups shown, from 5 to 50 including "Other"; ignored when grouped by the date.</param>
    /// <param name="other">Whether to add the remaining groups up as "Other"; ignored when grouped by the date.</param>
    /// <param name="grain">The time buckets when grouped by the time dimension; ignored otherwise.</param>
    /// <param name="splitBy">
    /// The identifier of another dimension that splits every bar into parts: its 5 largest values and, for a measure that adds up, one for the rest. Null for no split.
    /// </param>
    /// <param name="arrangement">How the parts stand together; only a measure that adds up can be stacked. Ignored without <paramref name="splitBy"/>.</param>
    /// <returns>The view.</returns>
    public static ReportView Bar(string groupBy, string measure, int topN = 10, bool other = false, ReportGrain grain = ReportGrain.Day, string? splitBy = null,
        ReportArrangement arrangement = ReportArrangement.Clustered) =>
        new(new TileView { Kind = ReportViewKind.Bar, GroupBy = [groupBy], Measures = [measure], TopN = topN, Other = other, Grain = grain, SplitBy = splitBy, Arrangement = arrangement });

    /// <summary>Shows one measure by one field as vertical columns, largest first; grouped by the date, every period of the range in date order.</summary>
    /// <param name="groupBy">The field's identifier.</param>
    /// <param name="measure">The measure's identifier.</param>
    /// <param name="topN">The most groups shown, from 5 to 50 including "Other"; ignored when grouped by the date.</param>
    /// <param name="other">Whether to add the remaining groups up as "Other"; ignored when grouped by the date.</param>
    /// <param name="grain">The time buckets when grouped by the time dimension; ignored otherwise.</param>
    /// <param name="splitBy">
    /// The identifier of another dimension that splits every bar into parts: its 5 largest values and, for a measure that adds up, one for the rest. Null for no split.
    /// </param>
    /// <param name="arrangement">How the parts stand together; only a measure that adds up can be stacked. Ignored without <paramref name="splitBy"/>.</param>
    /// <returns>The view.</returns>
    public static ReportView Column(string groupBy, string measure, int topN = 10, bool other = false, ReportGrain grain = ReportGrain.Day, string? splitBy = null,
        ReportArrangement arrangement = ReportArrangement.Clustered) =>
        new(new TileView { Kind = ReportViewKind.Column, GroupBy = [groupBy], Measures = [measure], TopN = topN, Other = other, Grain = grain, SplitBy = splitBy, Arrangement = arrangement });

    /// <summary>Shows one measure by one field as a donut, largest first.</summary>
    /// <param name="groupBy">The field's identifier.</param>
    /// <param name="measure">The measure's identifier.</param>
    /// <param name="topN">The most groups shown, from 5 to 50 including "Other".</param>
    /// <param name="other">Whether to add the remaining groups up as "Other".</param>
    /// <param name="grain">The time buckets when grouped by the time dimension; ignored otherwise.</param>
    /// <returns>The view.</returns>
    public static ReportView Donut(string groupBy, string measure, int topN = 10, bool other = false, ReportGrain grain = ReportGrain.Day) =>
        new(new TileView { Kind = ReportViewKind.Donut, GroupBy = [groupBy], Measures = [measure], TopN = topN, Other = other, Grain = grain });

    /// <summary>Shows one measure by a dimension that holds countries as a shaded world map of every country.</summary>
    /// <param name="groupBy">The identifier of a dimension the data source shows on a map.</param>
    /// <param name="measure">The measure's identifier.</param>
    /// <returns>The view.</returns>
    public static ReportView Map(string groupBy, string measure) =>
        new(new TileView { Kind = ReportViewKind.Map, GroupBy = [groupBy], Measures = [measure] });

    /// <summary>Shows 1 to 6 measures grouped by up to 2 fields as a table.</summary>
    /// <param name="groupBy">The fields' identifiers; empty for one row of totals.</param>
    /// <param name="measures">The measures' identifiers.</param>
    /// <param name="sortBy">The identifier of the grouping or measure sorted by; null for the first measure.</param>
    /// <param name="sortDescending">Whether the largest comes first.</param>
    /// <param name="topN">The most rows shown, from 1 to 500.</param>
    /// <param name="grain">The time buckets when grouped by the time dimension; ignored otherwise.</param>
    /// <returns>The view.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="groupBy"/> or <paramref name="measures"/> is null.</exception>
    public static ReportView Table(IEnumerable<string> groupBy, IEnumerable<string> measures, string? sortBy = null, bool sortDescending = true, int topN = 10,
        ReportGrain grain = ReportGrain.Day)
    {
        ArgumentNullException.ThrowIfNull(groupBy);
        ArgumentNullException.ThrowIfNull(measures);
        return new(new TileView
        {
            Kind = ReportViewKind.Table,
            GroupBy = [.. groupBy],
            Measures = [.. measures],
            SortBy = sortBy,
            SortDescending = sortDescending,
            TopN = topN,
            Grain = grain,
        });
    }

    /// <summary>Shows the data source's detail rows as a table. The data source must offer rows.</summary>
    /// <param name="sortBy">The identifier of the row column sorted by; null, or a column the data source doesn't have, leaves the data source's own order.</param>
    /// <param name="sortDescending">Whether the largest comes first.</param>
    /// <param name="topN">The most rows shown, from 1 to 500.</param>
    /// <returns>The view.</returns>
    public static ReportView Rows(string? sortBy = null, bool sortDescending = true, int topN = 50) =>
        new(new TileView { Kind = ReportViewKind.Rows, SortBy = sortBy, SortDescending = sortDescending, TopN = topN });
}
