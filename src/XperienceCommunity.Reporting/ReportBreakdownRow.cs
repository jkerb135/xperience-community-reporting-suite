namespace XperienceCommunity.Reporting;

/// <summary>One labeled value of a <see cref="BreakdownResult"/>.</summary>
/// <param name="Label">The bar or slice label; plain text.</param>
/// <param name="Value">The value.</param>
public sealed record ReportBreakdownRow(string Label, decimal Value);
