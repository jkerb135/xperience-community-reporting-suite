namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>How often a dashboard is sent by email. The numbers are stored.</summary>
internal enum ReportFrequency
{
    /// <summary>Every day, about the day before.</summary>
    Daily = 0,

    /// <summary>On one weekday, about the 7 days before it.</summary>
    Weekly = 1,

    /// <summary>On the first day of the month, about the month before.</summary>
    Monthly = 2,
}
