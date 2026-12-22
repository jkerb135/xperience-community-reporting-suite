using System.Globalization;

using CMS.Activities;
using CMS.ContactManagement;
using CMS.ContentEngine;
using CMS.DataEngine;
using CMS.Helpers;
using CMS.OnlineForms;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<ActivitiesSource>(
    ActivitiesSource.Identifier,
    "Activities",
    Description = "What people do on your site: page visits, form submissions, clicks and other logged activities.",
    IconName = Icons.LogActivity,
    Permission = ReportingPermissions.MarketingData,
    Filters = [ReportingFilters.Country, ReportingFilters.Channel, ReportingFilters.Form])]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Logged activities by day, type, page, form and channel, with the number of people behind them.</summary>
/// <param name="customerDataPlatform">Tells whether people are profiles instead of contacts.</param>
internal sealed class ActivitiesSource(CustomerDataPlatformDetector customerDataPlatform) : SqlReportDataSource<ActivitiesSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.Activities";

    /// <summary>
    /// The name of every page that has an address, in its channel's primary language, or in another language when it has none there. Pages that
    /// share a name get their channel and path added, or they would be counted as one page.
    /// </summary>
    internal const string Pages = "(SELECT n.PageGUID, CASE WHEN COUNT(*) OVER (PARTITION BY n.PageName) = 1 THEN n.PageName"
        + " ELSE n.PageName + ' (' + n.PageLocation + ')' END AS PageLabel"
        + " FROM (SELECT w.WebPageItemGUID AS PageGUID, m.PageName, pc.ChannelDisplayName + w.WebPageItemTreePath AS PageLocation"
        + " FROM CMS_WebPageItem w"
        + " INNER JOIN CMS_WebsiteChannel wc ON wc.WebsiteChannelID = w.WebPageItemWebsiteChannelID"
        + " INNER JOIN CMS_Channel pc ON pc.ChannelID = wc.WebsiteChannelChannelID"
        + " CROSS APPLY (SELECT TOP 1 l.ContentItemLanguageMetadataDisplayName AS PageName FROM CMS_ContentItemLanguageMetadata l"
        + " WHERE l.ContentItemLanguageMetadataContentItemID = w.WebPageItemContentItemID"
        + " ORDER BY CASE WHEN l.ContentItemLanguageMetadataContentLanguageID = wc.WebsiteChannelPrimaryContentLanguageID THEN 0 ELSE 1 END,"
        + " l.ContentItemLanguageMetadataContentLanguageID) m"
        + " WHERE EXISTS (SELECT 1 FROM CMS_WebPageUrlPath u WHERE u.WebPageUrlPathWebPageItemID = w.WebPageItemID)) n)";

    /// <summary>
    /// The site a visitor came from: the domain of the referrer without "www.", or null without a referrer. Never its path or query, which can
    /// hold what a person searched for.
    /// </summary>
    private const string Referrer = " CROSS APPLY (SELECT CASE WHEN a.ActivityURLReferrer LIKE '%://%'"
        + " THEN SUBSTRING(a.ActivityURLReferrer, CHARINDEX('://', a.ActivityURLReferrer) + 3, 300) END AS Address) ra"
        + " CROSS APPLY (SELECT NULLIF(LEFT(ra.Address, PATINDEX('%[/?#:]%', ra.Address + '/') - 1), '') AS Host) rh"
        + " CROSS APPLY (SELECT CASE WHEN rh.Host LIKE 'www.%' THEN STUFF(rh.Host, 1, 4, '') ELSE rh.Host END AS Site) referrer";

    /// <summary>Leaves out activities whose referring site is the domain of a website channel; those without a referrer stay.</summary>
    private const string NotFromOwnSites = "NOT EXISTS (SELECT 1 FROM CMS_WebsiteChannel own"
        + " WHERE referrer.Site = CASE WHEN own.WebsiteChannelDomain LIKE 'www.%' THEN STUFF(own.WebsiteChannelDomain, 1, 4, '') ELSE own.WebsiteChannelDomain END)";

    /// <summary>
    /// The activities with their type, channel, page, referring site and, for form submissions, form. An activity type that was deleted leaves its code name.
    /// The item ID is a form's ID only for form submissions; other activities use it for other objects.
    /// </summary>
    private const string Activities = "OM_Activity a"
        + " LEFT JOIN OM_ActivityType t ON t.ActivityTypeName = a.ActivityType"
        + " LEFT JOIN CMS_Channel ch ON ch.ChannelID = a.ActivityChannelID"
        + $" LEFT JOIN CMS_Form f ON f.FormID = a.ActivityItemID AND a.ActivityType = '{PredefinedActivityType.BIZFORM_SUBMIT}'"
        + $" LEFT JOIN {Pages} p ON p.PageGUID = a.ActivityWebPageItemGUID"
        + Referrer;

    /// <summary>Each activity's contact.</summary>
    private const string ByContact = Activities + " CROSS APPLY (SELECT a.ActivityContactID AS PersonID) person";

    /// <summary>Declares the date, the type, page, form, channel and referring site, and the counts of activities and people.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From(ByContact)
        .TimeDimension("Logged", "Logged", $"a.{nameof(ActivityInfo.ActivityCreated)}")
        .Dimension("Type", "Activity type", $"ISNULL(t.{nameof(ActivityTypeInfo.ActivityTypeDisplayName)}, a.{nameof(ActivityInfo.ActivityType)})")

        // By the page itself, so that its domains, languages and former addresses count together. An activity without a page, or whose page
        // was deleted, has only its address: without the query string, or every campaign link would count as a page of its own.
        .Dimension("Page", "Page", $"COALESCE(p.PageLabel, LEFT(a.{nameof(ActivityInfo.ActivityURL)}, CHARINDEX('?', a.{nameof(ActivityInfo.ActivityURL)} + '?') - 1))")
        .Dimension("Form", "Form", $"f.{nameof(BizFormInfo.FormDisplayName)}")
        .LinksTo(ReportingFilters.Form, $"f.{nameof(BizFormInfo.FormName)}")
        .Dimension("Channel", "Channel", $"ch.{nameof(ChannelInfo.ChannelDisplayName)}")
        .LinksTo(ReportingFilters.Channel, $"a.{nameof(ActivityInfo.ActivityChannelID)}")
        .Dimension("ReferringSite", "Referring site", "referrer.Site")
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

    /// <summary>Tells whether a tile reads a filter: the Form filter only when the tile counts form submissions and nothing else.</summary>
    /// <param name="filterIdentifier">The filter's identifier.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>False for the Form filter on any other tile.</returns>
    public override bool ReadsFilter(string filterIdentifier, ActivitiesSettings settings) =>
        filterIdentifier != ReportingFilters.Form || string.Equals(settings.ActivityType, PredefinedActivityType.BIZFORM_SUBMIT, StringComparison.OrdinalIgnoreCase);

    /// <summary>Keeps the chosen activity type, and of it the chosen pages or forms, for the selected country, channel and form.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">The query, with the selected filter values.</param>
    /// <param name="settings">The tile's settings.</param>
    public override void Where(WhereCondition where, ReportQuery query, ActivitiesSettings settings)
    {
        if (!string.IsNullOrEmpty(settings.ActivityType))
        {
            where.WhereEquals($"a.{nameof(ActivityInfo.ActivityType)}", settings.ActivityType);
        }

        // Settings written in code can hold pages or forms for another type, which the properties panel would hide.
        if (ActivitiesSettings.HasPages(settings.ActivityType) && settings.Pages?.ToList() is { Count: > 0 } pages)
        {
            // A text that isn't an ID matches no page: skipping it could leave no condition, and count every page.
            where.WhereIn($"a.{nameof(ActivityInfo.ActivityWebPageItemGUID)}", [.. pages.Select(page => Guid.TryParse(page, out var id) ? id : Guid.Empty)]);
        }

        if (ActivitiesSettings.HasPages(settings.ActivityType) && settings.LeaveOutOwnSites)
        {
            where.Where(NotFromOwnSites);
        }

        if (string.Equals(settings.ActivityType, PredefinedActivityType.BIZFORM_SUBMIT, StringComparison.OrdinalIgnoreCase)
            && settings.Forms?.ToList() is { Count: > 0 } forms)
        {
            where.WhereIn($"f.{nameof(BizFormInfo.FormName)}", forms);
        }

        // Reaches the query only for a tile of form submissions; a form outside the tile's own forms leaves no rows.
        if (query.Context.Filters.TryGetValue(ReportingFilters.Form, out string? form))
        {
            where.WhereEquals($"f.{nameof(BizFormInfo.FormName)}", form);
        }

        if (query.Context.Filters.TryGetValue(ReportingFilters.Channel, out string? channel))
        {
            where.WhereEquals($"a.{nameof(ActivityInfo.ActivityChannelID)}", int.Parse(channel, CultureInfo.InvariantCulture));
        }

        if (query.Context.Filters.TryGetValue(ReportingFilters.Country, out string? country))
        {
            where.WhereIn($"a.{nameof(ActivityInfo.ActivityContactID)}", new DataQuery { CustomQueryText = SqlHelper.GENERAL_SELECT }.From("OM_Contact")
                .Column(nameof(ContactInfo.ContactID))
                .WhereEquals(nameof(ContactInfo.ContactCountryID), int.Parse(country, CultureInfo.InvariantCulture)));
        }
    }
}

/// <summary>The settings of an Activities tile.</summary>
public sealed class ActivitiesSettings : IReportSettings
{
    /// <summary>Gets or sets the code name of the activity type to count, for example <c>pagevisit</c>; null or empty for every type.</summary>
    [DropDownComponent(Label = "Activity type", DataProviderType = typeof(ActivityTypeOptions), Placeholder = "All activity types", Order = 1)]
    public string? ActivityType { get; set; }

    /// <summary>Gets or sets the GUIDs of the pages to count, the same on every environment, for page visits and landing pages only; empty for every page.</summary>
    [GeneralSelectorComponent(typeof(ActivityPageOptions), Label = "Pages", ExplanationText = "Leave empty for all pages. Group or split by Page to compare them.", Order = 2)]
    [VisibleForPageActivities(nameof(ActivityType))]
    public IEnumerable<string> Pages { get; set; } = [];

    /// <summary>Gets or sets the code names of the forms to count, for form submissions only; empty for every form.</summary>
    [GeneralSelectorComponent(typeof(FormSubmissionsFormOptions), Label = "Forms", ExplanationText = "Leave empty for all forms. Group or split by Form to compare them.", Order = 3)]
    [VisibleIfEqualTo(nameof(ActivityType), PredefinedActivityType.BIZFORM_SUBMIT, StringComparison.OrdinalIgnoreCase)]
    public IEnumerable<string> Forms { get; set; } = [];

    /// <summary>Gets or sets whether to leave out visits that came from a page of the site's own website channels, for page visits and landing pages only.</summary>
    [CheckBoxComponent(Label = "Leave out my own sites", ExplanationText = "Doesn't count visits that came from another page of your website channels.", Order = 4)]
    [VisibleForPageActivities(nameof(ActivityType))]
    public bool LeaveOutOwnSites { get; set; }

    /// <summary>Tells whether activities of a type happen on a page that can be chosen.</summary>
    /// <param name="activityType">The type's code name, or null for every type.</param>
    /// <returns>True for page visits and landing pages.</returns>
    internal static bool HasPages(string? activityType) =>
        string.Equals(activityType, PredefinedActivityType.PAGE_VISIT, StringComparison.OrdinalIgnoreCase)
        || string.Equals(activityType, PredefinedActivityType.LANDING_PAGE, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Shows a setting only while the chosen activity type has pages.</summary>
/// <param name="propertyName">The setting that holds the activity type.</param>
[AttributeUsage(AttributeTargets.Property)]
internal sealed class VisibleForPageActivitiesAttribute(string propertyName) : VisibilityConditionWithDependencyAttribute(propertyName);

/// <summary>Checks the activity type for <see cref="VisibleForPageActivitiesAttribute"/>.</summary>
[VisibilityConditionAttribute(typeof(VisibleForPageActivitiesAttribute))]
internal sealed class PageActivitiesVisibilityCondition : VisibilityConditionWithDependency
{
    /// <inheritdoc />
    public override bool Evaluate(IFormFieldValueProvider formFieldValueProvider) =>
        formFieldValueProvider.TryGet<string>(Properties.PropertyName, out string? activityType) && ActivitiesSettings.HasPages(activityType);
}

/// <summary>
/// Lists the pages of all website channels for the Pages setting, by the names the Page grouping shows. The local MCP server can offer them as
/// choices, which it can't with Kentico's page tree.
/// </summary>
internal sealed class ActivityPageOptions : IGeneralSelectorDataProvider
{
    /// <summary>The number of pages listed at a time.</summary>
    private const int PageSize = 50;

    /// <summary>Gives the pages with an address whose name contains the search term, by name. Reads the database.</summary>
    /// <param name="searchTerm">The text to find; empty for every page.</param>
    /// <param name="pageIndex">The part of the list, from 0.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The pages; each value is the page's GUID.</returns>
    public async Task<PagedSelectListItems<string>> GetItemsAsync(string searchTerm, int pageIndex, CancellationToken cancellationToken)
    {
        var items = await Read(query => query
            .WhereContains("PageLabel", searchTerm ?? string.Empty)
            .OrderBy("PageLabel")
            .Page(pageIndex, PageSize), cancellationToken);

        // After a full last part, the next one is empty.
        return new() { Items = items, NextPageAvailable = items.Count == PageSize };
    }

    /// <summary>Gives the chosen pages; one that was deleted is invalid and shows its GUID. Reads the database.</summary>
    /// <param name="selectedValues">The GUIDs.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>An item per GUID.</returns>
    public async Task<IEnumerable<ObjectSelectorListItem<string>>> GetSelectedItemsAsync(IEnumerable<string> selectedValues, CancellationToken cancellationToken)
    {
        var selected = (selectedValues ?? []).ToList();
        var guids = selected.Select(value => Guid.TryParse(value, out var guid) ? guid : Guid.Empty).ToList();
        var found = guids.Count == 0 ? [] : await Read(query => query.WhereIn("PageGUID", guids), cancellationToken);

        // The value goes back exactly as stored: Kentico refuses a tile whose GUID, written in code, differs only in its letter case.
        return selected.Zip(guids, (value, guid) => found.FirstOrDefault(page => page.Value == guid.ToString()) is { } page
            ? new ObjectSelectorListItem<string> { Value = value, Text = page.Text, IsValid = true }
            : new ObjectSelectorListItem<string> { Value = value, Text = value, IsValid = false });
    }

    /// <summary>Reads pages with the names the Page grouping shows. Reads the database.</summary>
    /// <param name="restrict">Adds the conditions and the order.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The pages as items.</returns>
    private static async Task<List<ObjectSelectorListItem<string>>> Read(Func<DataQuery, DataQuery> restrict, CancellationToken cancellationToken)
    {
        var query = new DataQuery { CustomQueryText = SqlHelper.GENERAL_SELECT }.From($"{ActivitiesSource.Pages} p").Columns("PageGUID", "PageLabel");
        return [.. (await restrict(query).GetDataContainerResultAsync(cancellationToken: cancellationToken))
            .Select(page => new ObjectSelectorListItem<string>
            {
                Value = ValidationHelper.GetGuid(page["PageGUID"], Guid.Empty).ToString(),
                Text = ValidationHelper.GetString(page["PageLabel"], string.Empty),
                IsValid = true,
            })];
    }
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
