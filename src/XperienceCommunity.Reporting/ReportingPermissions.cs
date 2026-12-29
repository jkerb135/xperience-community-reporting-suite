namespace XperienceCommunity.Reporting;

/// <summary>
/// The custom permissions the Dashboards application declares, for a data source's or widget's <c>Permission</c>. Add your own with a
/// page extender of the application that carries <c>[UIPermission]</c>.
/// </summary>
public static class ReportingPermissions
{
    /// <summary>Gates marketing data: the shipped data sources' tiles.</summary>
    public const string MarketingData = "XperienceReporting.MarketingData";

    /// <summary>Lets a user export the tiles they can see as CSV files.</summary>
    public const string Export = "XperienceReporting.Export";

    /// <summary>Lets a user see, add, change and end other people's subscriptions to the dashboards they can open.</summary>
    public const string ManageSubscriptions = "XperienceReporting.ManageSubscriptions";

    /// <summary>Lets a user who may edit a dashboard choose the roles and users each of its views is for.</summary>
    public const string ManageAccess = "XperienceReporting.ManageAccess";

    /// <summary>Lets a user change the site's one rule for test traffic, which changes the numbers of everyone's dashboards in every workspace.</summary>
    public const string ManageTestTraffic = "XperienceReporting.ManageTestTraffic";
}
