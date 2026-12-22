namespace XperienceCommunity.Reporting;

/// <summary>One choice of a <see cref="ReportFilter"/>.</summary>
/// <param name="Value">The value a widget receives when the choice is selected; compared case-sensitively.</param>
/// <param name="Label">The text shown in the Filters panel; plain text.</param>
public sealed record ReportFilterOption(string Value, string Label);
