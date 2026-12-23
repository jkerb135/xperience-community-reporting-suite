namespace XperienceCommunity.Reporting;

/// <summary>The chart a <see cref="BreakdownResult"/> is drawn as.</summary>
public enum BreakdownDisplay
{
    /// <summary>Horizontal bars, one per row.</summary>
    Bar,

    /// <summary>Vertical columns, one per row.</summary>
    Column,

    /// <summary>A donut, one slice per row.</summary>
    Donut,

    /// <summary>A world map shaded by value; rows with a <see cref="ReportBreakdownRow.CountryCode"/> are countries, the rest are listed under it.</summary>
    Map,

    /// <summary>Funnel steps in the order given, each with its share of the first step and of the step before.</summary>
    Funnel,
}
