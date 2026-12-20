namespace XperienceCommunity.Reporting;

/// <summary>One day's value of a <see cref="ReportSeries"/>.</summary>
/// <param name="Day">The UTC day.</param>
/// <param name="Value">The value.</param>
public readonly record struct ReportPoint(DateOnly Day, decimal Value);
