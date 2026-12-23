using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Sources;

/// <summary>
/// How to read a described source's fields from its rows, and the shaping that needs it: narrowing to the range and filters, and answering
/// queries the way SQL Server answers an SQL source's.
/// </summary>
/// <typeparam name="TRow">The class of a row.</typeparam>
internal sealed class RowPlan<TRow>
{
    /// <summary>Gets or sets the identifier of the time dimension; null for a source that ignores the range unless a tile picks a date.</summary>
    public string? Time { get; set; }

    /// <summary>Gets what reads each date a tile can follow, the time dimension included, by identifier.</summary>
    public Dictionary<string, Func<TRow, object?>> Dates { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets what reads a row's value of each field a query may group by, the time dimension left out, by identifier.</summary>
    public Dictionary<string, Func<TRow, object?>> Groups { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets what computes each measure from the rows of a group, by identifier.</summary>
    public Dictionary<string, Func<IReadOnlyList<TRow>, decimal?>> Measures { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the detail columns in declaration order.</summary>
    public List<(ReportColumn Column, Func<TRow, object?> Read)> Columns { get; } = [];

    /// <summary>Gets what tells whether a row matches a filter's selected values, with the filter's identifier.</summary>
    public List<(string Filter, Func<TRow, IReadOnlyList<string>, bool> Matches)> Filters { get; } = [];

    /// <summary>Gets what reads the ID of the workspace or channel a row belongs to.</summary>
    public List<(ReportPlaceField Field, Func<TRow, int?> Id)> Places { get; } = [];

    /// <summary>Keeps the rows in the range and matching every filter that has values. A row without a date is in no range.</summary>
    /// <param name="rows">The rows, as loaded.</param>
    /// <param name="context">The range and the selected filter values.</param>
    /// <returns>The rows that count.</returns>
    /// <exception cref="InvalidOperationException">When a row's date isn't a date, or the source doesn't describe the date the tile follows.</exception>
    public List<TRow> Narrow(IEnumerable<TRow> rows, ReportContext context)
    {
        if (DateOf(context) is { } date)
        {
            var read = Dates.GetValueOrDefault(date) ?? throw Unknown("a date");
            rows = rows.Where(row => read(row) is { } value && ReportViews.Day(value) is var day && day >= context.From && day <= context.To);
        }

        foreach (var (filter, matches) in Filters)
        {
            if (context.Filters.TryGetValue(filter, out var values))
            {
                rows = rows.Where(row => matches(row, values));
            }
        }

        return [.. rows];
    }

    /// <summary>Gives the date a tile follows.</summary>
    /// <param name="context">What the tile asks for.</param>
    /// <returns>The identifier; null when the tile ignores the range.</returns>
    private string? DateOf(ReportContext context) => context.Date == ReportContext.AllDates ? null : context.Date ?? Time;

    /// <summary>Answers a query from rows already narrowed.</summary>
    /// <param name="query">What to read.</param>
    /// <param name="rows">The rows that count.</param>
    /// <returns>The query's result columns, sorted, with at most the query's limit of rows.</returns>
    /// <exception cref="InvalidOperationException">When the query names a field the source didn't describe, or sorts by a column it doesn't return.</exception>
    public ReportRows Answer(ReportQuery query, IReadOnlyList<TRow> rows)
    {
        if (query.VisiblePlaces is { } places)
        {
            var allowed = Places.Select(place => (place.Id, Ids: place.Field.Ids(places))).ToList();
            rows = [.. rows.Where(row => allowed.Exists(place => place.Id(row) is { } id && place.Ids.Contains(id)))];
        }

        if (query.IsForRecords)
        {
            rows = Records(query, rows);
        }

        if (query.IsCount)
        {
            return new ReportRows(query.ResultColumns, [[rows.Count]]);
        }

        var answer = query.Kind == ReportQueryKind.Rows ? Details(query, rows) : Aggregates(query, rows);
        if (query.Sort is { } sort)
        {
            int column = query.ResultColumns.ToList().FindIndex(identifier => string.Equals(identifier, sort.Identifier, StringComparison.OrdinalIgnoreCase));
            if (column < 0)
            {
                throw new InvalidOperationException("The query sorts by a column it doesn't return.");
            }

            answer = sort.Descending ? answer.OrderByDescending(row => row[column], ValueOrder.Instance) : answer.OrderBy(row => row[column], ValueOrder.Instance);
        }

        return new ReportRows(query.ResultColumns, [.. answer.Take(query.Limit)]);
    }

    /// <summary>Keeps the rows of the group a user selected, newest first by the date the tile follows, or else the first one the source has.</summary>
    /// <param name="query">The query, for its selection.</param>
    /// <param name="rows">The rows.</param>
    /// <returns>The records.</returns>
    /// <exception cref="InvalidOperationException">When the selection names a field that isn't described.</exception>
    private List<TRow> Records(ReportQuery query, IReadOnlyList<TRow> rows)
    {
        IEnumerable<TRow> found = rows;
        foreach (var (identifier, value) in query.Selection)
        {
            var read = Groups.GetValueOrDefault(identifier) ?? throw Unknown("a dimension");
            found = found.Where(row => string.Equals(RecordsKeys.Text(read(row)), value, StringComparison.OrdinalIgnoreCase));
        }

        return (DateOf(query.Context) is { } date ? Dates.GetValueOrDefault(date) : Dates.Values.FirstOrDefault()) is { } day
            ? [.. found.OrderByDescending(day, ValueOrder.Instance)]
            : [.. found];
    }

    /// <summary>Reads the detail columns of each row.</summary>
    /// <param name="query">The query, for its columns.</param>
    /// <param name="rows">The rows.</param>
    /// <returns>One row of values per row.</returns>
    /// <exception cref="InvalidOperationException">When a column isn't described.</exception>
    private IEnumerable<IReadOnlyList<object?>> Details(ReportQuery query, IReadOnlyList<TRow> rows)
    {
        var read = query.Columns
            .Select(identifier => Columns.Find(column => string.Equals(column.Column.Identifier, identifier, StringComparison.OrdinalIgnoreCase)).Read ?? throw Unknown("a column"))
            .ToList();
        return rows.Select<TRow, IReadOnlyList<object?>>(row => [.. read.Select(value => value(row))]);
    }

    /// <summary>Groups the rows and computes the measures of each group. Without groupings there is always one group, even of no rows.</summary>
    /// <param name="query">The query, for its groupings and measures.</param>
    /// <param name="rows">The rows.</param>
    /// <returns>One row of group values and measure values per group.</returns>
    /// <exception cref="InvalidOperationException">When a grouping or measure isn't described.</exception>
    private IEnumerable<IReadOnlyList<object?>> Aggregates(ReportQuery query, IReadOnlyList<TRow> rows)
    {
        var measures = query.Measures.Select(measure => Measures.GetValueOrDefault(measure) ?? throw Unknown("a measure")).ToList();
        IReadOnlyList<object?> Values(IEnumerable<object?> group, IReadOnlyList<TRow> members) => [.. group, .. measures.Select(measure => measure(members))];
        if (query.GroupBy.Count == 0)
        {
            return [Values([], rows)];
        }

        var groupings = query.GroupBy.Select(grouping => Reader(grouping, DateOf(query.Context))).ToList();
        return rows.GroupBy(row => [.. groupings.Select(value => value(row))], SameValues.Instance)
            .Select(group => Values(group.Key, [.. group]));
    }

    /// <summary>
    /// Gives what reads a row's group value: the first day of its time bucket, or the dimension's value. Texts that differ only in case get
    /// the spelling of the first one read, so they are one group in every query over the same rows.
    /// </summary>
    /// <param name="grouping">The grouping.</param>
    /// <param name="date">The identifier of the date the tile follows, the only one it can group by.</param>
    /// <returns>The reader, for the rows of one query in their order.</returns>
    /// <exception cref="InvalidOperationException">When the source didn't describe the field.</exception>
    private Func<TRow, object?> Reader(ReportGrouping grouping, string? date)
    {
        if (Groups.TryGetValue(grouping.Identifier, out var read))
        {
            var spellings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            return row =>
            {
                object? value = read(row);
                return value is not string text ? value
                    : spellings.TryGetValue(text, out string? first) ? first
                    : spellings[text] = text;
            };
        }

        // Rows without a date were left out when the rows were narrowed.
        return string.Equals(date, grouping.Identifier, StringComparison.OrdinalIgnoreCase) && Dates.TryGetValue(grouping.Identifier, out var day)
            ? row => ReportGrains.BucketStart(ReportViews.Day(day(row)), grouping.Grain ?? ReportGrain.Day)
            : throw Unknown("a grouping");
    }

    /// <summary>Gives the exception for a query that names a field the source didn't describe.</summary>
    /// <param name="role">What the query uses the field as.</param>
    /// <returns>The exception, to throw.</returns>
    private static InvalidOperationException Unknown(string role) => new($"The query names {role} the data source doesn't describe.");

    /// <summary>Compares two groups' values one by one.</summary>
    private sealed class SameValues : IEqualityComparer<IReadOnlyList<object?>>
    {
        /// <summary>Gets the comparer.</summary>
        public static SameValues Instance { get; } = new();

        /// <summary>Tells whether two groups have equal values in the same order.</summary>
        /// <param name="x">One group's values.</param>
        /// <param name="y">The other's.</param>
        /// <returns>True when they are the same group.</returns>
        public bool Equals(IReadOnlyList<object?>? x, IReadOnlyList<object?>? y) => ReferenceEquals(x, y) || (x is not null && y is not null && x.SequenceEqual(y));

        /// <summary>Gives a hash of a group's values.</summary>
        /// <param name="obj">The values.</param>
        /// <returns>The hash.</returns>
        public int GetHashCode(IReadOnlyList<object?> obj)
        {
            var hash = new HashCode();
            foreach (object? value in obj)
            {
                hash.Add(value);
            }

            return hash.ToHashCode();
        }
    }

    /// <summary>Orders the values of one column as SQL Server does: null first, and texts without regard to case.</summary>
    private sealed class ValueOrder : IComparer<object?>
    {
        /// <summary>Gets the comparer.</summary>
        public static ValueOrder Instance { get; } = new();

        /// <summary>Compares two values of the same type.</summary>
        /// <param name="x">One value.</param>
        /// <param name="y">The other.</param>
        /// <returns>Negative when <paramref name="x"/> comes first, positive when it comes last, 0 when either may.</returns>
        /// <exception cref="ArgumentException">When the values can't be compared, for example because their types differ.</exception>
        public int Compare(object? x, object? y) => x is string left && y is string right
            ? StringComparer.InvariantCultureIgnoreCase.Compare(left, right)
            : Comparer<object?>.Default.Compare(x, y);
    }
}
