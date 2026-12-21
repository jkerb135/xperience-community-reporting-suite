using CMS.Activities;
using CMS.ContentEngine;
using CMS.DataEngine;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<ActivitiesSource>(
    ActivitiesSource.Identifier,
    "Activities",
    Description = "What people do on your site: page visits, form submissions, clicks and other logged activities.",
    IconName = Icons.LogActivity,
    Permission = ReportingPermissions.MarketingData)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Logged activities by day, type, page and channel, with the number of people behind them.</summary>
/// <param name="customerDataPlatform">Tells whether people are profiles instead of contacts.</param>
internal sealed class ActivitiesSource(CustomerDataPlatformDetector customerDataPlatform) : SqlReportDataSource<ActivitiesSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.Activities";

    /// <summary>The activities with their type and channel; an activity type that was deleted leaves its code name.</summary>
    private const string Activities = "OM_Activity a"
        + " LEFT JOIN OM_ActivityType t ON t.ActivityTypeName = a.ActivityType"
        + " LEFT JOIN CMS_Channel ch ON ch.ChannelID = a.ActivityChannelID";

    /// <summary>Each activity's contact.</summary>
    private const string ByContact = Activities + " CROSS APPLY (SELECT a.ActivityContactID AS PersonID) person";

    /// <summary>Declares the date, the type, page and channel, and the counts of activities and people.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From(ByContact)
        .TimeDimension("Logged", "Logged", $"a.{nameof(ActivityInfo.ActivityCreated)}")
        .Dimension("Type", "Activity type", $"ISNULL(t.{nameof(ActivityTypeInfo.ActivityTypeDisplayName)}, a.{nameof(ActivityInfo.ActivityType)})")

        // Without the query string, or every campaign link to a page would count as a page of its own.
        .Dimension("Page", "Page", $"LEFT(a.{nameof(ActivityInfo.ActivityURL)}, CHARINDEX('?', a.{nameof(ActivityInfo.ActivityURL)} + '?') - 1)")
        .Dimension("Channel", "Channel", $"ch.{nameof(ChannelInfo.ChannelDisplayName)}")
        .Measure("Activities", "Activities", "COUNT(*)", ReportFormat.Number)
        .Measure("Contacts", "Unique contacts", "COUNT(DISTINCT person.PersonID)", ReportFormat.Number, additive: false);

    /// <summary>Counts profiles instead of contacts while Customer Data Platform is on; a contact without a profile is nobody then.</summary>
    /// <param name="settings">Not used: the people don't depend on them.</param>
    /// <returns>The activities with their profile, or null for the activities with their contact.</returns>
    public override string? From(ActivitiesSettings settings) => customerDataPlatform.IsEnabled
        ? $"{Activities} OUTER APPLY (SELECT MAX(r.{CustomerDataPlatformNames.ProfileReferenceProfileIdColumn}) AS PersonID"
            + $" FROM {CustomerDataPlatformNames.ProfileReferenceTable} r"
            + $" WHERE r.{CustomerDataPlatformNames.ProfileReferenceContactIdColumn} = a.{nameof(ActivityInfo.ActivityContactID)}) person"
        : null;

    /// <summary>Keeps the chosen activity type.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">Not used: the source declares no filters.</param>
    /// <param name="settings">The tile's settings.</param>
    public override void Where(WhereCondition where, ReportQuery query, ActivitiesSettings settings)
    {
        if (!string.IsNullOrEmpty(settings.ActivityType))
        {
            where.WhereEquals($"a.{nameof(ActivityInfo.ActivityType)}", settings.ActivityType);
        }
    }
}

/// <summary>The settings of an Activities tile.</summary>
public sealed class ActivitiesSettings : IReportSettings
{
    /// <summary>Gets or sets the code name of the activity type to count, for example <c>pagevisit</c>; null or empty for every type.</summary>
    [DropDownComponent(Label = "Activity type", DataProviderType = typeof(ActivityTypeOptions), Placeholder = "All activity types", Order = 1)]
    public string? ActivityType { get; set; }
}

/// <summary>Lists the activity types for the Activity type drop-down.</summary>
/// <param name="activityTypes">Reads activity types.</param>
internal sealed class ActivityTypeOptions(IInfoProvider<ActivityTypeInfo> activityTypes) : IDropDownOptionsProvider
{
    /// <summary>Gives one option per activity type, by display name. Reads the database.</summary>
    /// <returns>The options; each value is the type's code name.</returns>
    public async Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        (await activityTypes.Get().OrderBy(nameof(ActivityTypeInfo.ActivityTypeDisplayName)).GetEnumerableTypedResultAsync())
            .Select(type => new DropDownOptionItem { Value = type.ActivityTypeName, Text = type.ActivityTypeDisplayName });
}
