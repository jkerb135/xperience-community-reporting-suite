namespace XperienceCommunity.Reporting;

/// <summary>What a figure is compared with.</summary>
public enum ReportComparison
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>The period of equal length that ends the day before the range.</summary>
    PreviousPeriod,

    /// <summary>The same dates one year earlier.</summary>
    LastYear,

    /// <summary>A number to reach.</summary>
    Target,
}
