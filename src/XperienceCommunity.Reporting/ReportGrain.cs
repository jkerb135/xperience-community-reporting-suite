namespace XperienceCommunity.Reporting;

/// <summary>The time buckets a grouping by the time dimension uses.</summary>
public enum ReportGrain
{
    /// <summary>One bucket per UTC day.</summary>
    Day,

    /// <summary>One bucket per ISO week, starting on Monday; the bucket is identified by its Monday.</summary>
    Week,

    /// <summary>One bucket per calendar month; the bucket is identified by its first day.</summary>
    Month,
}
