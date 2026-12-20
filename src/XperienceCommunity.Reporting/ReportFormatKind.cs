namespace XperienceCommunity.Reporting;

/// <summary>How a <see cref="ReportFormat"/> shows a value.</summary>
public enum ReportFormatKind
{
    /// <summary>A plain number, with the admin user's grouping and decimals.</summary>
    Number,

    /// <summary>A fraction shown as a percentage: 0.25 shows as 25 %.</summary>
    Percent,

    /// <summary>A number of seconds shown as a duration.</summary>
    Duration,

    /// <summary>An amount in the currency of <see cref="ReportFormat.CurrencyCode"/>.</summary>
    Currency,

    /// <summary>Plain text; table columns only.</summary>
    Text,
}
