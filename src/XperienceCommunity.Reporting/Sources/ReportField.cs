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
internal sealed record ReportField(
    string Identifier,
    string DisplayName,
    ReportFieldKind Kind,
    ReportDimensionType DimensionType = ReportDimensionType.Text,
    ReportFormat? Format = null,
    bool Additive = true,
    Func<object, string>? Labels = null,
    string? Sql = null);
