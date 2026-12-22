namespace XperienceCommunity.Reporting.Sources;

/// <summary>A validated data source description: its fields, whether it offers detail rows, and the table of an SQL source.</summary>
internal sealed class ReportSourceSchema
{
    private readonly Dictionary<string, ReportField> byIdentifier;

    /// <summary>Writes the <c>FROM</c> clause of an SQL source; null for other sources.</summary>
    private readonly Func<string?, string>? sqlFrom;

    /// <summary>Creates a description from fields with distinct identifiers.</summary>
    /// <param name="fields">The fields, in declaration order.</param>
    /// <param name="hasRows">Whether the source offers the Rows view.</param>
    /// <param name="sqlFrom">Writes the <c>FROM</c> clause of an SQL source; null for other sources.</param>
    /// <param name="filterColumns">The filters the library applies itself, each with the SQL expression of an SQL source.</param>
    public ReportSourceSchema(IReadOnlyList<ReportField> fields, bool hasRows, Func<string?, string>? sqlFrom, IReadOnlyList<(string Filter, string? Sql)> filterColumns)
    {
        Fields = fields;
        HasRows = hasRows;
        this.sqlFrom = sqlFrom;
        FilterColumns = filterColumns;
        byIdentifier = fields.ToDictionary(field => field.Identifier, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Gets the fields in declaration order.</summary>
    public IReadOnlyList<ReportField> Fields { get; }

    /// <summary>Gets whether the source offers the Rows view.</summary>
    public bool HasRows { get; }

    /// <summary>Gets the filters the library applies itself, each with the SQL expression its values are compared with; null for other sources.</summary>
    public IReadOnlyList<(string Filter, string? Sql)> FilterColumns { get; }

    /// <summary>Writes the <c>FROM</c> clause of an SQL source. Reads table names from Kentico's classes, so call it only to query.</summary>
    /// <param name="replacement">What to read instead of the declared tables; null for those. What extenders joined follows either.</param>
    /// <returns>The clause, without the keyword.</returns>
    /// <exception cref="InvalidOperationException">When the source isn't an SQL source with a table.</exception>
    public string SqlFrom(string? replacement) => sqlFrom?.Invoke(replacement) ?? throw new InvalidOperationException("The data source declares no table.");

    /// <summary>Gets the time dimension, or null when the source ignores the date range.</summary>
    public ReportField? TimeDimension => Fields.FirstOrDefault(candidate => candidate.Kind == ReportFieldKind.Time);

    /// <summary>Fills in the site's currency in measures that show amounts of it.</summary>
    /// <param name="currencyCode">The site's ISO 4217 code.</param>
    /// <returns>The description with formats ready to show.</returns>
    public ReportSourceSchema InCurrency(string? currencyCode) =>
        new([.. Fields.Select(field => field with { Format = field.Format?.InCurrency(currencyCode) })], HasRows, sqlFrom, FilterColumns);

    /// <summary>Finds a field by identifier, ignoring case.</summary>
    /// <param name="identifier">The identifier, for example from a stored view.</param>
    /// <returns>The field, or null when the source has none by that identifier.</returns>
    public ReportField? Find(string? identifier) => identifier is null ? null : byIdentifier.GetValueOrDefault(identifier);

    /// <summary>Finds a field a query may group by: a declared field, or the hidden grouping of a linked dimension's filter values.</summary>
    /// <param name="identifier">The identifier from a query.</param>
    /// <returns>The field, or null when the source has none by that identifier.</returns>
    public ReportField? FindQueried(string identifier) =>
        ReportField.FindHidden(identifier, Find) ?? Find(identifier);
}
