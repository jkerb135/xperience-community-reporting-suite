namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>What a user chooses in the panel: when to get a dashboard by email, and filtered by what.</summary>
internal sealed class SubscriptionChoice
{
    /// <summary>Gets or sets the frequency's name: Daily, Weekly or Monthly.</summary>
    public string? Frequency { get; set; }

    /// <summary>Gets or sets the weekday of a weekly report, 0 for Sunday to 6 for Saturday.</summary>
    public int Weekday { get; set; }

    /// <summary>Gets or sets the hour, 0 to 23, in the server's time zone.</summary>
    public int Hour { get; set; }

    /// <summary>Gets or sets the filter values by filter identifier; a missing or empty value is "All".</summary>
    public Dictionary<string, string?> Filters { get; set; } = [];
}

/// <summary>What the panel shows when it opens.</summary>
/// <param name="Email">The user's address; null or empty for none.</param>
/// <param name="ServerTime">The time on the server, as text.</param>
/// <param name="Saved">The user's subscription; null when there is none.</param>
internal sealed record SubscriptionResult(string? Email, string ServerTime, SubscriptionChoice? Saved);
