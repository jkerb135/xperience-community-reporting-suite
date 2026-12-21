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
}
