namespace XperienceCommunity.Reporting;

/// <summary>One labeled value of a <see cref="BreakdownResult"/>.</summary>
/// <param name="Label">The bar or slice label; plain text.</param>
/// <param name="Value">The value.</param>
/// <param name="FilterValue">The value of the result's <see cref="BreakdownResult.Filter"/> that clicking this bar or slice sets; null for no link.</param>
public sealed record ReportBreakdownRow(string Label, decimal Value, string? FilterValue = null);
