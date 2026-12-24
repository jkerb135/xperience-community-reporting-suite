namespace XperienceCommunity.Reporting;

/// <summary>
/// The filters that come with the library, for a data source's or widget's <see cref="RegisterReportComponentAttribute.Filters"/>. A dashboard shows
/// one list of choices for all its tiles that name the same filter.
/// </summary>
public static class ReportingFilters
{
    /// <summary>The country of a contact; the value is the ID of a Kentico country.</summary>
    public const string Country = "XperienceReporting.Country";

    /// <summary>The state of a contact; the value is the code name of a Kentico state.</summary>
    public const string State = "XperienceReporting.State";

    /// <summary>The channel something happened on; the value is a channel's ID.</summary>
    public const string Channel = "XperienceReporting.Channel";

    /// <summary>A Form Builder form; the value is the form's code name. Offers only the forms of workspaces the person may view.</summary>
    public const string Form = "XperienceReporting.Form";
}
