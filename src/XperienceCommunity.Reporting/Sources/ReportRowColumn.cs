namespace XperienceCommunity.Reporting.Sources;

/// <summary>A detail column an extender adds to those of an SQL data source.</summary>
/// <param name="Column">What the table shows of it.</param>
/// <param name="Sql">The SQL expression of its values.</param>
internal sealed record ReportRowColumn(ReportColumn Column, string Sql);
