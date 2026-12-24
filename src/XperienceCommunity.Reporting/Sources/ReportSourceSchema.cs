namespace XperienceCommunity.Reporting.Sources;

/// <summary>A validated data source description: its fields, whether it offers detail rows, and the table of an SQL source.</summary>
internal sealed class ReportSourceSchema
{
    private readonly Dictionary<string, ReportField> byIdentifier;

    /// <summary>The fields in declaration order, with every date.</summary>
    private readonly IReadOnlyList<ReportField> all;

    /// <summary>Writes the <c>FROM</c> clause of an SQL source; null for other sources.</summary>
    private readonly Func<string?, string>? sqlFrom;

    /// <summary>Creates a description from fields with distinct identifiers.</summary>
    /// <param name="fields">The fields, in declaration order, with every date.</param>
    /// <param name="hasRows">Whether the source offers the Rows view.</param>
    /// <param name="sqlFrom">Writes the <c>FROM</c> clause of an SQL source; null for other sources.</param>
    /// <param name="filterColumns">The filters the library applies itself, each with the SQL expression of an SQL source.</param>
    public ReportSourceSchema(IReadOnlyList<ReportField> fields, bool hasRows, Func<string?, string>? sqlFrom, IReadOnlyList<(string Filter, string? Sql)> filterColumns)
    {
        all = fields;
        Fields = [.. fields.Where(field => !field.IsAdditional)];
        HasRows = hasRows;
        this.sqlFrom = sqlFrom;
        FilterColumns = filterColumns;
        byIdentifier = Fields.ToDictionary(field => field.Identifier, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Gets the fields a view can use, in declaration order. Of the dates, that is only the one the range filters on.</summary>
    public IReadOnlyList<ReportField> Fields { get; }

    /// <summary>Gets whether the source offers the Rows view.</summary>
    public bool HasRows { get; }

    /// <summary>Gets whether the source has detail rows to list behind a number, also when it doesn't offer them as the Rows view.</summary>
    public bool HasRecords { get; init; }

    /// <summary>Gets whether detail rows are narrowed to the group a user selected, by the library or by the source itself.</summary>
    public bool AppliesSelection { get; init; }

    /// <summary>Gets what tells which workspace or channel a row belongs to; empty when the source doesn't say.</summary>
    public IReadOnlyList<ReportPlaceField> Places { get; init; } = [];

    /// <summary>Gets the detail columns extenders add after the source's own.</summary>
    public IReadOnlyList<ReportRowColumn> RowColumns { get; init; } = [];

    /// <summary>Gets the filters the library applies itself, each with the SQL expression its values are compared with; null for other sources.</summary>
    public IReadOnlyList<(string Filter, string? Sql)> FilterColumns { get; }

    /// <summary>Gets the empty hint as declared, which may be the key of a localized text; null when the source has none.</summary>
    internal string? DeclaredEmptyHint { get; init; }

    /// <summary>Gets what a tile without data suggests instead of a longer range, in the user's language; null for that suggestion.</summary>
    public string? EmptyHint => DeclaredEmptyHint is null ? null : ReportingText.Resolve(DeclaredEmptyHint);

    /// <summary>Writes the <c>FROM</c> clause of an SQL source. Reads table names from Kentico's classes, so call it only to query.</summary>
    /// <param name="replacement">What to read instead of the declared tables; null for those. What extenders joined follows either.</param>
    /// <returns>The clause, without the keyword.</returns>
    /// <exception cref="InvalidOperationException">When the source isn't an SQL source with a table.</exception>
    public string SqlFrom(string? replacement) => sqlFrom?.Invoke(replacement) ?? throw new InvalidOperationException("The data source declares no table.");

    /// <summary>Gets the date the range filters on, or null when the source ignores the range.</summary>
    public ReportField? TimeDimension => Fields.FirstOrDefault(candidate => candidate.Kind == ReportFieldKind.Time);

    /// <summary>Gets every date a tile can follow, in declaration order.</summary>
    public IReadOnlyList<ReportField> Dates => [.. all.Where(candidate => candidate.Kind == ReportFieldKind.Time)];

    /// <summary>
    /// Gets whether a tile can ignore the range: always for a source without a time dimension, and for every SQL source. Another source is
    /// asked for the rows of a range, so the library can't promise all of them.
    /// </summary>
    public bool OffersAllDates => TimeDimension is null || sqlFrom is not null;

    /// <summary>Gives the description a tile's view works with: the date it follows is the time dimension, and there is no other.</summary>
    /// <param name="date">The date's identifier; null for the source's own time dimension, <see cref="ReportContext.AllDates"/> for none.</param>
    /// <returns>The description; null when the source doesn't offer that choice.</returns>
    public ReportSourceSchema? ForDate(string? date)
    {
        if (date is null || (date.Length == 0 && TimeDimension is null))
        {
            return this;
        }

        bool isOffered = date.Length == 0 ? OffersAllDates : Dates.Any(field => Is(field, date));
        return !isOffered ? null
            : With(all.Select(field => field.Kind == ReportFieldKind.Time ? field with { IsAdditional = !Is(field, date) } : field));

        static bool Is(ReportField field, string identifier) => string.Equals(field.Identifier, identifier, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gives the description the properties form offers fields from. With several dates it has one field for grouping by a date, which stands
    /// for the date the tile follows, because the choices of one drop-down can't depend on another.
    /// </summary>
    /// <returns>The description; its time dimension is the first date.</returns>
    public ReportSourceSchema ForForm() => Dates.Count == 0 ? this
        : Dates.Count == 1 ? ForDate(Dates[0].Identifier)!
        : With(ForDate(Dates[0].Identifier)!.Fields.Select(field => field.Kind == ReportFieldKind.Time ? field with { DisplayName = ReportingText.Get("tileproperties.date.group") } : field));

    /// <summary>Reads the columns of the detail rows: the source's own, then those of its extenders.</summary>
    /// <param name="source">The data source described here. It may read the database.</param>
    /// <param name="settings">The tile's settings; null for the defaults.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The columns.</returns>
    /// <exception cref="InvalidOperationException">When an extender's column has the identifier of one of the source's own, which can depend on the settings.</exception>
    public async Task<IReadOnlyList<ReportColumn>> ReadRowColumns(ReportDataSource source, object? settings, CancellationToken cancellationToken)
    {
        var own = await source.GetRowColumnsWithSettings(settings, cancellationToken) ?? [];
        var both = RowColumns.FirstOrDefault(added => own.Any(column => string.Equals(column.Identifier, added.Column.Identifier, StringComparison.OrdinalIgnoreCase)));
        return both is null
            ? [.. own, .. RowColumns.Select(added => added.Column)]
            : throw new InvalidOperationException($"An extender adds the row column '{both.Column.Identifier}', which the data source has too. Give the extender's column another identifier.");
    }

    /// <summary>Fills in the site's currency in measures and added detail columns that show amounts of it.</summary>
    /// <param name="currencyCode">The site's ISO 4217 code.</param>
    /// <returns>The description with formats ready to show.</returns>
    public ReportSourceSchema InCurrency(string? currencyCode) =>
        With(all.Select(field => field with { Format = field.Format?.InCurrency(currencyCode) }),
            [.. RowColumns.Select(added => added with { Column = added.Column with { Format = added.Column.Format.InCurrency(currencyCode) } })]);

    /// <summary>Gives the same description with other fields.</summary>
    /// <param name="fields">The fields, with every date.</param>
    /// <param name="rowColumns">The detail columns extenders add; null for the same ones.</param>
    /// <returns>The description.</returns>
    private ReportSourceSchema With(IEnumerable<ReportField> fields, IReadOnlyList<ReportRowColumn>? rowColumns = null) =>
        new([.. fields], HasRows, sqlFrom, FilterColumns)
        {
            HasRecords = HasRecords,
            AppliesSelection = AppliesSelection,
            Places = Places,
            DeclaredEmptyHint = DeclaredEmptyHint,
            RowColumns = rowColumns ?? RowColumns,
        };

    /// <summary>Finds a field by identifier, ignoring case.</summary>
    /// <param name="identifier">The identifier, for example from a stored view.</param>
    /// <returns>The field, or null when the source has none by that identifier.</returns>
    public ReportField? Find(string? identifier) => identifier is null ? null : byIdentifier.GetValueOrDefault(identifier);

    /// <summary>Finds the dimension that offers a filter to dashboards.</summary>
    /// <param name="filter">The filter's identifier, whose case doesn't matter.</param>
    /// <returns>The dimension; null when none offers the filter, also when it is a registered one.</returns>
    public ReportField? FindOffered(string filter) =>
        Fields.FirstOrDefault(field => field.OfferedAs is not null && string.Equals(field.Filter, filter, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Gives the description for a tile that reads only some of the filters its dimensions offer. The others count as plain dimensions, so that a chart
    /// isn't split by the values of a filter its dashboard doesn't have.
    /// </summary>
    /// <param name="filters">The identifiers of the filters the tile reads.</param>
    /// <returns>The description.</returns>
    public ReportSourceSchema Offering(IEnumerable<string> filters)
    {
        var read = filters.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return With(all.Select(field => field.OfferedAs is null || read.Contains(field.Filter!) ? field
            : field with { Filter = null, FilterSql = null, OfferedAs = null, IsAdded = false }));
    }

    /// <summary>Finds a field a query may group by: a declared field, or the hidden grouping of a linked dimension's filter values.</summary>
    /// <param name="identifier">The identifier from a query.</param>
    /// <returns>The field, or null when the source has none by that identifier.</returns>
    public ReportField? FindQueried(string identifier) =>
        ReportField.FindHidden(identifier, Find) ?? Find(identifier);
}
