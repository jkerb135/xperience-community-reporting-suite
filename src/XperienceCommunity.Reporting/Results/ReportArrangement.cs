namespace XperienceCommunity.Reporting;

/// <summary>How the parts of a <see cref="GroupedResult"/>'s bars or columns stand together.</summary>
public enum ReportArrangement
{
    /// <summary>Side by side, to compare the parts with each other.</summary>
    Clustered,

    /// <summary>On top of each other, to compare the totals. Only for values that add up, not for averages or unique counts.</summary>
    Stacked,

    /// <summary>
    /// On top of each other, each part drawn as its share of the bar's total, to compare what the bars are made of. Only for values that add up and
    /// aren't below 0. A bar whose total is 0 has no shares and stays empty.
    /// </summary>
    Stacked100,
}
