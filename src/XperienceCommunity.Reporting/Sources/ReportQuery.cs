namespace XperienceCommunity.Reporting;

/// <summary>
/// What the library asks a data source for, built from a tile's view: either measures grouped by up to four fields (<see cref="ReportQueryKind.Aggregate"/>)
/// or detail rows (<see cref="ReportQueryKind.Rows"/>). Every identifier in it comes from the source's own description or row columns.
/// </summary>
public sealed class ReportQuery
{
    /// <summary>Creates a query. The library creates the queries of tiles; create one yourself to test a data source.</summary>
    /// <param name="context">The range, previous range, filter values and contact model.</param>
    /// <param name="kind">Aggregate or rows.</param>
    /// <param name="groupBy">The fields to group by; empty for rows.</param>
    /// <param name="measures">The measures; empty for rows.</param>
    /// <param name="columns">The row columns; empty for aggregates.</param>
    /// <param name="sort">The order, or null for any.</param>
    /// <param name="limit">The most rows to return.</param>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="limit"/> is less than 1.</exception>
    public ReportQuery(ReportContext context, ReportQueryKind kind, IReadOnlyList<ReportGrouping> groupBy, IReadOnlyList<string> measures,
        IReadOnlyList<string> columns, ReportSort? sort, int limit)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(groupBy);
        ArgumentNullException.ThrowIfNull(measures);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        Context = context;
        Kind = kind;
        GroupBy = groupBy;
        Measures = measures;
        Columns = columns;
        Sort = sort;
        Limit = limit;
    }

    /// <summary>
    /// Gets the range to read (<see cref="ReportContext.From"/> to <see cref="ReportContext.To"/>, whole days, inclusive), the previous range, the values
    /// of the filters the source declared, and whether Customer Data Platform is on.
    /// </summary>
    public ReportContext Context { get; }

    /// <summary>Gets whether the query asks for aggregates or detail rows.</summary>
    public ReportQueryKind Kind { get; }

    /// <summary>
    /// Gets the fields to group by, 0 to 4; the time dimension carries its grain. A tile groups by at most two fields its editor picked, and a
    /// dimension linked to a filter or shown on a map brings the grouping of its filter values or country codes with it, which only a source over SQL or rows can declare. Empty for rows.
    /// </summary>
    public IReadOnlyList<ReportGrouping> GroupBy { get; }

    /// <summary>Gets the identifiers of the measures, 1 to 6. Empty for rows.</summary>
    public IReadOnlyList<string> Measures { get; }

    /// <summary>Gets the identifiers of the row columns. Empty for aggregates.</summary>
    public IReadOnlyList<string> Columns { get; }

    /// <summary>Gets the order to return rows in, or null when any order will do.</summary>
    public ReportSort? Sort { get; }

    /// <summary>Gets the most rows to return.</summary>
    public int Limit { get; }

    /// <summary>
    /// Gets what narrows detail rows to the bar, slice, line or country whose records a user asked for: every one of these must match. Empty for a tile,
    /// and when they asked for the records behind a whole number. A period they selected is the range of the <see cref="Context"/>.
    /// </summary>
    public IReadOnlyList<ReportSelectedValue> Selection { get; init; } = [];

    /// <summary>Gets whether the query is for the records behind a number, which the library sorts newest first.</summary>
    internal bool IsForRecords { get; init; }

    /// <summary>Gets whether the query is for how many rows there are, in one column, instead of the rows. Only sources that say where their rows belong are asked.</summary>
    internal bool IsCount { get; init; }

    /// <summary>Gets whether every row counts, also those the person may not see. Only ever set together with <see cref="IsCount"/>.</summary>
    internal bool IsForEveryone { get; init; }

    /// <summary>Gets the workspaces and channels single rows may come from; null for no limit, which a total never has.</summary>
    internal IReadOnlyList<ReportWorkspace>? VisiblePlaces => Kind == ReportQueryKind.Rows && !IsForEveryone ? Context.VisiblePlaces : null;

    /// <summary>Gets the columns the answer must have, in order: the groupings, then the measures; or the row columns.</summary>
    public IReadOnlyList<string> ResultColumns => IsCount ? ["Count"] : Kind == ReportQueryKind.Rows ? Columns : [.. GroupBy.Select(group => group.Identifier), .. Measures];
}
