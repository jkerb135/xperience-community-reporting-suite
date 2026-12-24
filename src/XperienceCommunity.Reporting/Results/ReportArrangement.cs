namespace XperienceCommunity.Reporting;

/// <summary>How the parts of a <see cref="GroupedResult"/>'s bars or columns stand together.</summary>
public enum ReportArrangement
{
    /// <summary>Side by side, to compare the parts with each other.</summary>
    Clustered,

    /// <summary>On top of each other, to compare the totals. Only for values that add up, not for averages or unique counts.</summary>
    Stacked,
}
