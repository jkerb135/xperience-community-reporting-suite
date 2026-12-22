namespace XperienceCommunity.Reporting.Sources;

/// <summary>One field of a data source's description.</summary>
/// <param name="Identifier">The identifier views and queries refer to it by.</param>
/// <param name="DisplayName">The name shown to marketers and in headers.</param>
/// <param name="Kind">Time dimension, dimension or measure.</param>
/// <param name="DimensionType">The kind of a dimension's values.</param>
/// <param name="Format">A measure's format; null for other fields.</param>
/// <param name="Additive">Whether a measure's values can be summed across groups, which "Other" needs.</param>
/// <param name="Labels">Maps a dimension's non-null raw values to labels; null to show them as they are.</param>
/// <param name="Sql">The SQL expression of a field of an SQL data source; null for other sources.</param>
/// <param name="Filter">The identifier of the dashboard filter a dimension's values stand for; null when it links to none.</param>
/// <param name="FilterSql">The SQL expression of the filter's value for each group of a linked dimension; null when it links to none.</param>
internal sealed record ReportField(
    string Identifier,
    string DisplayName,
    ReportFieldKind Kind,
    ReportDimensionType DimensionType = ReportDimensionType.Text,
    ReportFormat? Format = null,
    bool Additive = true,
    Func<object, string>? Labels = null,
    string? Sql = null,
    string? Filter = null,
    string? FilterSql = null)
{
    /// <summary>Ends the identifier of the hidden grouping that returns a linked dimension's filter values; no declared identifier contains it.</summary>
    private const string LinkSuffix = "|FilterValue";

    /// <summary>Gets the identifier of the hidden grouping that returns this dimension's filter values.</summary>
    public string LinkIdentifier => Identifier + LinkSuffix;

    /// <summary>Gives the hidden grouping that returns this dimension's filter values; null when it links to no filter.</summary>
    /// <returns>A dimension grouped by the filter value's expression.</returns>
    public ReportField? Link() => FilterSql is null ? null : new(LinkIdentifier, DisplayName, ReportFieldKind.Dimension, Sql: FilterSql);

    /// <summary>Tells whether an identifier is a hidden link grouping, and of which dimension.</summary>
    /// <param name="identifier">The identifier from a query.</param>
    /// <param name="dimension">The linked dimension's identifier.</param>
    /// <returns>Whether the identifier names a link grouping.</returns>
    public static bool IsLink(string identifier, out string dimension)
    {
        bool link = identifier.EndsWith(LinkSuffix, StringComparison.Ordinal);
        dimension = link ? identifier[..^LinkSuffix.Length] : identifier;
        return link;
    }
}
