namespace XperienceCommunity.Reporting.Sources;

/// <summary>One field of a data source's description.</summary>
/// <param name="Identifier">The identifier views and queries refer to it by.</param>
/// <param name="DisplayName">The name shown to marketers and in headers.</param>
/// <param name="Kind">Time dimension, dimension or measure.</param>
/// <param name="DimensionType">The kind of a dimension's values.</param>
/// <param name="Format">A measure's format; null for other fields.</param>
/// <param name="Additive">Whether a measure's values can be summed across groups, which "Other" needs.</param>
/// <param name="ZeroWhenEmpty">Whether a measure of nothing is 0, as for counts and sums, rather than no value, as for averages and rates.</param>
/// <param name="Labels">Maps a dimension's non-null raw values to labels; null to show them as they are.</param>
/// <param name="Sql">The SQL expression of a field of an SQL data source; null for other sources.</param>
/// <param name="Filter">The identifier of the dashboard filter a dimension's values stand for; null when it links to none.</param>
/// <param name="FilterSql">The SQL expression of the filter's value for each group of a linked dimension of an SQL data source; null otherwise.</param>
/// <param name="HasCountries">Whether each group of a dimension has a country code, so a map can show it.</param>
/// <param name="IsAdditional">Whether a time dimension is one a tile follows only when its view picks it.</param>
/// <param name="CountrySql">The SQL expression of each group's ISO 3166-1 two-letter country code, for a mapped dimension of an SQL data source; null otherwise.</param>
/// <param name="LowerIsBetter">Whether a decrease of a measure is good, so a Number tile shows it in green.</param>
/// <param name="OfferedAs">The declared name of the filter a dimension offers to dashboards; null when <paramref name="Filter"/> is a registered filter or null.</param>
/// <param name="IsAdded">Whether an extender declared the field, so the data source itself doesn't know it. Set only for a dimension that offers a filter.</param>
internal sealed record ReportField(
    string Identifier,
    string DisplayName,
    ReportFieldKind Kind,
    ReportDimensionType DimensionType = ReportDimensionType.Text,
    ReportFormat? Format = null,
    bool Additive = true,
    bool ZeroWhenEmpty = true,
    Func<object, string>? Labels = null,
    string? Sql = null,
    string? Filter = null,
    string? FilterSql = null,
    bool HasCountries = false,
    string? CountrySql = null,
    bool IsAdditional = false,
    bool LowerIsBetter = false,
    string? OfferedAs = null,
    bool IsAdded = false)
{
    /// <summary>Gets the name as declared. Whatever runs while sources are described reads this one, because that is before Kentico can give texts.</summary>
    internal string DeclaredName { get; private init; } = DisplayName;

    /// <summary>Gets the name shown to marketers and in headers, in the user's language.</summary>
    public string DisplayName { get => ReportingText.Resolve(DeclaredName); init => DeclaredName = value; }

    /// <summary>Ends the identifier of the hidden grouping that returns a linked dimension's filter values; no declared identifier contains it.</summary>
    private const string LinkSuffix = "|FilterValue";

    /// <summary>Ends the identifier of the hidden grouping that returns a mapped dimension's country codes; no declared identifier contains it.</summary>
    private const string CountrySuffix = "|CountryCode";

    /// <summary>Gives the hidden grouping that returns this dimension's filter values; null when it links to no filter.</summary>
    /// <returns>A dimension grouped by the filter value, or null.</returns>
    public ReportField? Link() => Filter is null ? null : Hidden(LinkSuffix, FilterSql);

    /// <summary>Gives the hidden grouping that returns this dimension's country codes; null when it isn't shown on a map.</summary>
    /// <returns>A dimension grouped by the country code, or null.</returns>
    public ReportField? Country() => HasCountries ? Hidden(CountrySuffix, CountrySql) : null;

    /// <summary>Finds the hidden grouping an identifier from a query names.</summary>
    /// <param name="identifier">The identifier from a query.</param>
    /// <param name="find">Finds a declared field by identifier.</param>
    /// <returns>The hidden grouping; null when the identifier doesn't name one of a declared dimension.</returns>
    public static ReportField? FindHidden(string identifier, Func<string, ReportField?> find) =>
        identifier.EndsWith(LinkSuffix, StringComparison.Ordinal) ? find(identifier[..^LinkSuffix.Length])?.Link()
        : identifier.EndsWith(CountrySuffix, StringComparison.Ordinal) ? find(identifier[..^CountrySuffix.Length])?.Country()
        : null;

    /// <summary>Gives a hidden grouping of this dimension.</summary>
    /// <param name="suffix">What ends its identifier.</param>
    /// <param name="sql">Its SQL expression; null when the source isn't an SQL source.</param>
    /// <returns>The grouping.</returns>
    private ReportField Hidden(string suffix, string? sql) => new(Identifier + suffix, DeclaredName, ReportFieldKind.Dimension, Sql: sql);
}
