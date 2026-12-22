namespace XperienceCommunity.Reporting.Sources;

/// <summary>An extender at work in a tile's load.</summary>
/// <param name="Extender">The extender.</param>
/// <param name="Settings">The tile's settings of it; null for the defaults, or when it has none.</param>
internal sealed record AppliedExtender(SqlReportDataSourceExtender Extender, object? Settings = null);
