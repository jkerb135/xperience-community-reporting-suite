namespace XperienceCommunity.Reporting.Sources;

/// <summary>The role of a field a data source describes.</summary>
internal enum ReportFieldKind
{
    /// <summary>The date the range filters on; at most one per source.</summary>
    Time,

    /// <summary>A field to group by.</summary>
    Dimension,

    /// <summary>A value to aggregate.</summary>
    Measure,
}
