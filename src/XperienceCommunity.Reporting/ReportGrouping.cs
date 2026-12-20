namespace XperienceCommunity.Reporting;

/// <summary>One field an aggregate <see cref="ReportQuery"/> groups by.</summary>
/// <param name="Identifier">The identifier of a dimension or of the time dimension, as the source described it.</param>
/// <param name="Grain">The buckets of the time dimension; null for any other dimension.</param>
public sealed record ReportGrouping(string Identifier, ReportGrain? Grain);
