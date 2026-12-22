namespace XperienceCommunity.Reporting;

/// <summary>One labeled value of a <see cref="BreakdownResult"/>.</summary>
/// <param name="Label">The bar or slice label; plain text.</param>
/// <param name="Value">The value.</param>
/// <param name="FilterValue">The value of the result's <see cref="BreakdownResult.Filter"/> that clicking this bar or slice sets; null for no link.</param>
/// <param name="CountryCode">The ISO 3166-1 two-letter code of the country a <see cref="BreakdownDisplay.Map"/> shades for this row; null for a row listed under the map.</param>
public sealed record ReportBreakdownRow(string Label, decimal Value, string? FilterValue = null, string? CountryCode = null);
