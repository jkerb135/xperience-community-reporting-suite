using XperienceCommunity.Reporting.Admin.Dashboard;

namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>What a user chooses in the subscription form: who gets a dashboard by email, when, and filtered by what.</summary>
internal sealed class SubscriptionRequest
{
    /// <summary>Gets or sets the IDs of the users who get it: one or more new ones, or the one whose subscription is changed.</summary>
    public List<int>? Recipients { get; set; }

    /// <summary>Gets or sets whether subscriptions are added; false changes the one there is.</summary>
    public bool IsNew { get; set; }

    /// <summary>Gets or sets the frequency's name: Daily, Weekly or Monthly.</summary>
    public string? Frequency { get; set; }

    /// <summary>Gets or sets the weekday of a weekly report, 0 for Sunday to 6 for Saturday.</summary>
    public int Weekday { get; set; }

    /// <summary>Gets or sets the hour, 0 to 23, in the server's time zone.</summary>
    public int Hour { get; set; }

    /// <summary>Gets or sets the chosen filter values by filter identifier; a filter that is missing or has none is "All".</summary>
    public Dictionary<string, IReadOnlyList<string>> Filters { get; set; } = [];
}

/// <summary>Asks to end a subscription.</summary>
internal sealed class StopSubscriptionArguments
{
    /// <summary>Gets or sets the ID of the user who gets the emails.</summary>
    public int UserId { get; set; }
}

/// <summary>What the Subscriptions page shows.</summary>
/// <param name="IsOn">Whether this site sends dashboards by email.</param>
/// <param name="CanManage">Whether the signed-in user may manage the subscriptions of others.</param>
/// <param name="UserId">The signed-in user's ID.</param>
/// <param name="Email">The signed-in user's address; null or empty for none.</param>
/// <param name="ServerTime">The time on the server, as text.</param>
/// <param name="Rows">The subscriptions the user may see, their own first.</param>
/// <param name="People">The others who can get this dashboard, by name; none without the permission to manage.</param>
/// <param name="Filters">The dashboard's filters.</param>
internal sealed record SubscriptionList(bool IsOn, bool CanManage, int UserId, string? Email, string ServerTime, IReadOnlyList<SubscriptionRow> Rows,
    IReadOnlyList<SubscriptionPerson> People, IReadOnlyList<DashboardFilter> Filters);

/// <summary>A subscription of the list.</summary>
/// <param name="UserId">The ID of the user who gets the emails.</param>
/// <param name="Name">Their name.</param>
/// <param name="IsMe">Whether that is the signed-in user.</param>
/// <param name="Frequency">The frequency's name.</param>
/// <param name="Weekday">The weekday of a weekly report, 0 for Sunday.</param>
/// <param name="Hour">The hour, 0 to 23.</param>
/// <param name="Filters">The filter values by filter identifier.</param>
/// <param name="AddedBy">Who added it; null when they subscribed themselves.</param>
/// <param name="Problem">Why they get no email at the moment; null when they do.</param>
internal sealed record SubscriptionRow(int UserId, string Name, bool IsMe, string Frequency, int Weekday, int Hour, IReadOnlyDictionary<string, IReadOnlyList<string>> Filters,
    string? AddedBy, string? Problem);

/// <summary>Someone who can be subscribed.</summary>
/// <param name="UserId">The user's ID.</param>
/// <param name="Name">Their name.</param>
internal sealed record SubscriptionPerson(int UserId, string Name);
