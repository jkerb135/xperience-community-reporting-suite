using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Collects what a data source offers marketers in <see cref="ReportDataSource.Describe"/>: at most one time dimension, any number of
/// additional dates and dimensions, at least one measure, and optionally detail rows. Identifiers are unique within the source, ignoring case.
/// </summary>
public sealed class ReportDataSourceBuilder
{
    private readonly List<ReportField> fields = [];
    private bool rows;
    private bool recordsOnly;
    private bool appliesSelection;

    /// <summary>The number of fields declared before the extender that is running, which it can't change.</summary>
    private int kept;

    /// <summary>Creates an empty builder; the library creates one per source at startup.</summary>
    internal ReportDataSourceBuilder()
    {
    }

    /// <summary>
    /// Gets or sets what writes the <c>FROM</c> clause an SQL source declared, with other tables than its own when given some; called for each
    /// query, when table names can be read.
    /// </summary>
    internal Func<string?, string>? SqlFrom { get; set; }

    /// <summary>Gets or sets the builder of an SQL source, whose fields all need SQL; null for other sources.</summary>
    internal SqlReportDataSourceBuilder? Sql { get; set; }

    /// <summary>Gets the filters the library applies itself, in declaration order, each with the SQL expression of an SQL source; a filter named twice is a problem.</summary>
    internal List<(string Filter, string? Sql)> FilterColumns { get; } = [];

    /// <summary>Gets the detail columns extenders add, in the order they show.</summary>
    internal List<ReportRowColumn> RowColumns { get; } = [];

    /// <summary>Gets or sets what a tile without data suggests instead of a longer range, as declared; null for that suggestion.</summary>
    internal string? EmptyHint { get; set; }

    /// <summary>Keeps the fields declared so far from being changed by what follows.</summary>
    internal void KeepFields() => kept = fields.Count;

    /// <summary>Makes the last declared dimension stand for a dashboard filter.</summary>
    /// <param name="filter">The filter's identifier.</param>
    /// <param name="sql">The SQL expression of the filter's value for each group; null when the source isn't an SQL source.</param>
    /// <returns>The hidden grouping that queries name to get the filter's value.</returns>
    /// <exception cref="ArgumentException">When the last field declared isn't a dimension, it offers a filter of its own, or the filter is empty.</exception>
    internal ReportField LinkLastDimension(string filter, string? sql)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filter);
        return ChangeLast(ReportFieldKind.Dimension, field => field.OfferedAs is null ? field with { Filter = filter, FilterSql = sql } : throw StandsForOne(field, filter),
            $"LinksTo('{filter}') must follow the Dimension it links.", nameof(filter)).Link()!;
    }

    /// <summary>Makes the last declared dimension one that dashboards can add a filter of. The library applies the filter itself.</summary>
    /// <param name="filter">The identifier of the filter.</param>
    /// <param name="sql">The SQL expression of the filter's value; null when the source isn't an SQL source.</param>
    /// <param name="displayName">The filter's name; null for the dimension's.</param>
    /// <returns>The hidden grouping that queries name to get the filter's value.</returns>
    /// <exception cref="ArgumentException">When the last field declared isn't a dimension, it stands for a filter already, or the filter or its name is empty.</exception>
    internal ReportField OfferLastDimension(string filter, string? sql, string? displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filter);
        if (displayName is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        }

        var field = ChangeLast(ReportFieldKind.Dimension, field => field.Filter is null
                ? field with { Filter = filter, FilterSql = sql, OfferedAs = displayName ?? field.DeclaredName, IsAdded = kept > 0 }
                : throw StandsForOne(field, filter),
            $"OffersFilter('{filter}') must follow the Dimension it is about.", nameof(filter));
        FilterColumns.Add((filter, sql));
        return field.Link()!;
    }

    /// <summary>Gives the exception for a second filter on one dimension.</summary>
    /// <param name="field">The dimension.</param>
    /// <param name="filter">The second filter's identifier.</param>
    /// <returns>The exception, to throw.</returns>
    private static ArgumentException StandsForOne(ReportField field, string filter) =>
        new($"The dimension '{field.Identifier}' stands for the filter '{field.Filter}' already, so it can't stand for '{filter}' too.", nameof(filter));

    /// <summary>Makes the last declared dimension one a Map view can show.</summary>
    /// <param name="sql">The SQL expression of each group's ISO 3166-1 two-letter country code; null when the source isn't an SQL source.</param>
    /// <returns>The hidden grouping that queries name to get the country code.</returns>
    /// <exception cref="ArgumentException">When the last field declared isn't a dimension.</exception>
    internal ReportField MapLastDimension(string? sql) =>
        ChangeLast(ReportFieldKind.Dimension, field => field with { HasCountries = true, CountrySql = sql }, "OnMap must follow the Dimension it maps.", nameof(sql)).Country()!;

    /// <summary>Makes a decrease of the last declared measure good.</summary>
    /// <exception cref="ArgumentException">When the last field declared isn't a measure.</exception>
    internal void PreferLowerLastMeasure() =>
        ChangeLast(ReportFieldKind.Measure, field => field with { LowerIsBetter = true }, "LowerIsBetter must follow the measure it is about.", null);

    /// <summary>Changes the last declared field.</summary>
    /// <param name="kind">The kind the field must have.</param>
    /// <param name="change">Gives the changed field.</param>
    /// <param name="misplaced">The message when the last field is of another kind.</param>
    /// <param name="parameter">The name of the caller's parameter, for the exception; null when it has none.</param>
    /// <returns>The changed field.</returns>
    /// <exception cref="ArgumentException">When the last field declared is of another kind.</exception>
    private ReportField ChangeLast(ReportFieldKind kind, Func<ReportField, ReportField> change, string misplaced, string? parameter)
    {
        if (fields.Count == kept || fields[^1].Kind != kind)
        {
            throw new ArgumentException(misplaced, parameter);
        }

        return fields[^1] = change(fields[^1]);
    }

    /// <summary>Declares the date the range filters on, unless a tile picks an additional one. A source without one ignores the range.</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <returns>The builder.</returns>
    public ReportDataSourceBuilder TimeDimension(string identifier, string displayName) =>
        Add(new(identifier, displayName, ReportFieldKind.Time));

    /// <summary>
    /// Declares a date a tile can follow instead of the time dimension. Tiles that don't pick it stay as they are. A tile that picks it says so
    /// in <see cref="ReportContext.Date"/>, and the source then filters on it instead.
    /// </summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <returns>The builder.</returns>
    public ReportDataSourceBuilder AdditionalDate(string identifier, string displayName) =>
        Add(new(identifier, displayName, ReportFieldKind.Time, IsAdditional: true));

    /// <summary>Declares a field marketers can group by.</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="type">The kind of its values.</param>
    /// <param name="labels">Maps a non-null raw value to the label shown, for example a country ID to its name; null to show values as they are. Runs after the query, for every value.</param>
    /// <returns>The builder.</returns>
    public ReportDataSourceBuilder Dimension(string identifier, string displayName, ReportDimensionType type = ReportDimensionType.Text, Func<object, string>? labels = null) =>
        Add(new(identifier, displayName, ReportFieldKind.Dimension, type, Labels: labels));

    /// <summary>Declares a value marketers can show.</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="format">How its values show; not <see cref="ReportFormat.Text"/>.</param>
    /// <param name="additive">False when values of groups can't be summed, as with distinct counts; such a measure gets no "Other" group.</param>
    /// <param name="zeroWhenEmpty">
    /// True when the value of nothing is 0, as with distinct counts, so a line shows 0 for days without data; false when there is no value then,
    /// as with averages and rates, so the line has a gap. Null for the same as <paramref name="additive"/>.
    /// </param>
    /// <returns>The builder.</returns>
    public ReportDataSourceBuilder Measure(string identifier, string displayName, ReportFormat format, bool additive = true, bool? zeroWhenEmpty = null) =>
        Add(new(identifier, displayName, ReportFieldKind.Measure, Format: format, Additive: additive, ZeroWhenEmpty: zeroWhenEmpty ?? additive));

    /// <summary>Offers the Rows view, whose columns come from <see cref="ReportDataSource.GetRowColumns"/>.</summary>
    /// <returns>The builder.</returns>
    public ReportDataSourceBuilder Rows()
    {
        rows = true;
        return this;
    }

    /// <summary>
    /// Offers the detail rows only as the records behind a number, to people with the permissions of <see cref="RecordsPermissionAttribute"/>, and not
    /// as the Rows view, which everyone who sees the dashboard could read. Use it for names, email addresses and other personal data. The columns come
    /// from <see cref="ReportDataSource.GetRowColumns"/>.
    /// </summary>
    /// <returns>The builder.</returns>
    public ReportDataSourceBuilder RecordsOnly()
    {
        recordsOnly = true;
        return this;
    }

    /// <summary>
    /// Says that the source narrows detail rows to <see cref="ReportQuery.Selection"/>, which it must to have a <see cref="RecordsPermissionAttribute"/>.
    /// Only a source that answers queries itself calls it; the library does the narrowing for SQL and row sources.
    /// </summary>
    /// <returns>The builder.</returns>
    public ReportDataSourceBuilder AppliesSelection()
    {
        appliesSelection = true;
        return this;
    }

    /// <summary>Gets what tells which workspace or channel a row belongs to.</summary>
    internal List<ReportPlaceField> Places { get; } = [];

    /// <summary>Adds a field.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The builder.</returns>
    internal ReportDataSourceBuilder Add(ReportField field)
    {
        fields.Add(field);
        return this;
    }

    /// <summary>Checks what was declared and gives the description.</summary>
    /// <param name="problems">Receives one sentence per problem.</param>
    /// <returns>The description; usable only when no problem was added.</returns>
    internal ReportSourceSchema Build(ICollection<string> problems)
    {
        if (fields.Count(field => field.Kind == ReportFieldKind.Time && !field.IsAdditional) > 1)
        {
            problems.Add("it declares more than one time dimension.");
        }

        if (!fields.Any(field => field.Kind == ReportFieldKind.Measure))
        {
            problems.Add("it declares no measure.");
        }

        foreach (var duplicate in fields.GroupBy(field => field.Identifier ?? string.Empty, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1))
        {
            problems.Add($"the field identifier '{duplicate.Key}' is declared more than once.");
        }

        foreach (var field in fields)
        {
            if (string.IsNullOrWhiteSpace(field.Identifier) || string.IsNullOrWhiteSpace(field.DeclaredName))
            {
                problems.Add("a field has an empty identifier or display name.");
            }

            if (field.Kind == ReportFieldKind.Measure && field.Format is null or { Kind: ReportFormatKind.Text })
            {
                problems.Add($"the measure '{field.Identifier}' needs a format other than text.");
            }

            if (Sql is not null && string.IsNullOrWhiteSpace(field.Sql))
            {
                problems.Add($"the field '{field.Identifier}' has no SQL expression.");
            }
        }

        if (Sql is not null && SqlFrom is null)
        {
            problems.Add("an SQL data source needs From.");
        }

        foreach (var duplicate in FilterColumns.GroupBy(column => column.Filter, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1))
        {
            problems.Add($"FilterBy names the filter '{duplicate.Key}' more than once."
                + (fields.Exists(field => field.OfferedAs is not null && string.Equals(field.Filter, duplicate.Key, StringComparison.OrdinalIgnoreCase)) ? " OffersFilter counts too, because it applies its filter itself." : string.Empty));
        }

        foreach (var duplicate in RowColumns.GroupBy(column => column.Column.Identifier ?? string.Empty, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1))
        {
            problems.Add($"the row column '{duplicate.Key}' is declared more than once.");
        }

        if (RowColumns.Any(column => string.IsNullOrWhiteSpace(column.Column.Identifier) || string.IsNullOrWhiteSpace(column.Column.DisplayName) || string.IsNullOrWhiteSpace(column.Sql)))
        {
            problems.Add("a row column has an empty identifier, display name or SQL expression.");
        }

        if (RowColumns.Count > TableResult.MaxAddedColumns)
        {
            problems.Add($"a data source can have at most {TableResult.MaxAddedColumns} row columns from its extenders.");
        }

        if (RowColumns.Count > 0 && !rows && !recordsOnly)
        {
            problems.Add("it adds a row column to a data source without detail rows.");
        }

        foreach (var duplicate in Places.GroupBy(place => place.ApplicationType).Where(group => group.Count() > 1))
        {
            problems.Add(duplicate.Key is null ? "it calls InChannel more than once." : $"it calls InWorkspace for {duplicate.Key.Name} more than once.");
        }

        // Duplicates are reported above; the description keeps the first of each so it can still be built.
        var distinct = fields.Where(field => field.Identifier is not null).DistinctBy(field => field.Identifier, StringComparer.OrdinalIgnoreCase).ToList();
        return new ReportSourceSchema(distinct, rows && !recordsOnly, SqlFrom, FilterColumns)
        {
            HasRecords = rows || recordsOnly,
            AppliesSelection = appliesSelection,
            Places = Places,
            RowColumns = RowColumns,
            DeclaredEmptyHint = EmptyHint,
        };
    }
}
