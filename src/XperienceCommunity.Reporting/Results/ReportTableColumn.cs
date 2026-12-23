namespace XperienceCommunity.Reporting;

/// <summary>One column of a <see cref="TableResult"/>.</summary>
/// <param name="Header">The column header; plain text.</param>
/// <param name="Format">How the column's cells show; <see cref="ReportFormat.Text"/> for text and dates.</param>
public sealed record ReportTableColumn(string Header, ReportFormat Format);
