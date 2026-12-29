using CMS.Activities;
using CMS.ContactManagement;
using CMS.ContentEngine;
using CMS.DataEngine;
using CMS.Globalization;
using CMS.OnlineForms;
using CMS.Websites;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Traffic;

[assembly: RegisterReportDataSource<ActivitiesSource>(
    ActivitiesSource.Identifier,
    "{$xperiencecommunity.reporting.sources.activities.displayname$}",
    Description = "{$xperiencecommunity.reporting.sources.activities.description$}",
    IconName = Icons.LogActivity,
    Permission = ReportingPermissions.MarketingData,
    Filters = [ReportingFilters.Country, ReportingFilters.State, ReportingFilters.Channel, ReportingFilters.Form])]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Logged activities by day, type, page, form and channel, with the number of people behind them.</summary>
/// <param name="customerDataPlatform">Tells whether people are profiles instead of contacts.</param>
/// <param name="channelDomains">The domains the site's configuration gives its website channels, besides those stored with the channels.</param>
[RecordsPermission(ContactManagementApplication.IDENTIFIER, Availability = ReportAvailability.WithoutCustomerDataPlatform)]
[RecordsPermission(CustomerDataPlatformNames.ProfilesApplication, Availability = ReportAvailability.WithCustomerDataPlatform)]
internal sealed class ActivitiesSource(CustomerDataPlatformDetector customerDataPlatform, IOptions<WebsiteChannelDomainOptions> channelDomains) : SqlReportDataSource<ActivitiesSettings>, ILeavesOutTestTraffic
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

    /// <summary>The site a visitor came from, or null without a referrer.</summary>
    private const string ReferringSite = "referrer.Site";

    /// <summary>
    /// The domains stored with the website channels as one text, "|a.example|b.example|", so they are read once and not for each activity. A stored domain
    /// can have "www.", a port or a path, which a site here never has.
    /// </summary>
    private const string StoredSites = " CROSS JOIN (SELECT CONCAT(CONVERT(nvarchar(max), '|'),"
        + " STRING_AGG(CONVERT(nvarchar(max), LOWER(CASE WHEN oh.Host LIKE 'www.%' THEN STUFF(oh.Host, 1, 4, '') ELSE oh.Host END) + '|'), '')) COLLATE Latin1_General_BIN2 AS Sites"
        + " FROM CMS_WebsiteChannel own CROSS APPLY (SELECT LEFT(own.WebsiteChannelDomain, PATINDEX('%[/?#:]%', own.WebsiteChannelDomain + '/') - 1) AS Host) oh"
        + " WHERE oh.Host <> '') owned";

    /// <summary>The site an activity happened on, or null for one without an address, such as a click in an email.</summary>
    private const string VisitedSite = "visited.Site";

    /// <summary>
    /// The pages with one row per ID by its GROUP BY, which changes no row but proves to SQL Server that the join can't add any. It then skips the
    /// page names in every query that doesn't read them.
    /// </summary>
    private const string PagesByID = $"(SELECT named.PageGUID, MAX(named.PageLabel) AS PageLabel FROM {Pages} named GROUP BY named.PageGUID)";

    /// <summary>The name of an activity's type; the code name when the type was deleted.</summary>
    private const string TypeName = $"ISNULL(t.{nameof(ActivityTypeInfo.ActivityTypeDisplayName)}, a.{nameof(ActivityInfo.ActivityType)})";

    /// <summary>
    /// The page itself, so that its domains, languages and former addresses count together. An activity without a page, or whose page was deleted, has
    /// only its address: without the query string, or every campaign link would count as a page of its own.
    /// </summary>
    private const string PageName = $"COALESCE(p.PageLabel, LEFT(a.{nameof(ActivityInfo.ActivityURL)}, CHARINDEX('?', a.{nameof(ActivityInfo.ActivityURL)} + '?') - 1))";

    /// <summary>What a filter by page compares: the page's GUID, so that a renamed page stays the same choice, or the address when there is no page.</summary>
    private const string PageValue = $"CASE WHEN p.PageLabel IS NULL THEN {PageName} ELSE CONVERT(nvarchar(36), p.PageGUID) END";

    /// <summary>The column this source adds for the name of the type.</summary>
    private const string TypeColumn = "XperienceReportingActivityType";

    /// <summary>The column this source adds for the page.</summary>
    private const string PageColumn = "XperienceReportingPage";

    /// <summary>The column this source adds for the contact.</summary>
    private const string ContactColumn = "XperienceReportingContact";

    /// <summary>
    /// The activities with their type, channel, contact, the contact's country and state, page, referring and visited site and, for form submissions, form. An
    /// activity type that was deleted leaves its code name. The item ID is a form's ID only for form submissions; other activities use it for other objects.
    /// </summary>
    private static readonly string activities = "OM_Activity a"
        + " LEFT JOIN OM_ActivityType t ON t.ActivityTypeName = a.ActivityType"
        + " LEFT JOIN CMS_Channel ch ON ch.ChannelID = a.ActivityChannelID"
        + $" LEFT JOIN OM_Contact c ON c.ContactID = a.{nameof(ActivityInfo.ActivityContactID)}"
        + $" LEFT JOIN CMS_Country co ON co.CountryID = c.{nameof(ContactInfo.ContactCountryID)}"
        + $" LEFT JOIN CMS_State st ON st.StateID = c.{nameof(ContactInfo.ContactStateID)}"
        + $" LEFT JOIN CMS_Form f ON f.FormID = a.ActivityItemID AND a.ActivityType = '{PredefinedActivityType.BIZFORM_SUBMIT}'"
        + $" LEFT JOIN {PagesByID} p ON p.PageGUID = a.ActivityWebPageItemGUID"
        + SiteOf($"a.{nameof(ActivityInfo.ActivityURLReferrer)}", "referrer")
        + SiteOf($"a.{nameof(ActivityInfo.ActivityURL)}", "visited")
        + StoredSites
        + $" CROSS APPLY (SELECT {TypeName} AS {TypeColumn}, {PageName} AS {PageColumn},"
        + $" {PersonSql.Label("c.ContactFirstName", "c.ContactLastName", "c.ContactEmail")} AS {ContactColumn}) names";

    /// <summary>Each activity's contact and its status.</summary>
    private static readonly string byContact = activities + ContactStatus.ByEmail + " CROSS APPLY (SELECT a.ActivityContactID AS PersonID) person";

    /// <summary>Declares the date, the type, page, form, channel, referring and visited site and the contact's state and status, and the counts of activities and people.
    /// Who did what shows only as records.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From(byContact)
        .Reads<ActivityInfo>("a")
        .Reads<ActivityTypeInfo>("t")
        .Reads<ChannelInfo>("ch")
        .Reads<BizFormInfo>("f")
        .Reads<ContactInfo>("c")
        .Reads<CountryInfo>("co")
        .Reads<StateInfo>("st")
        .TimeDimension("Logged", "{$xperiencecommunity.reporting.sources.activities.logged$}", $"a.{nameof(ActivityInfo.ActivityCreated)}")
        .Dimension("Type", "{$xperiencecommunity.reporting.sources.activities.activitytype$}", TypeName)
        .OffersFilter<ActivityInfo>(ReportingFilters.ActivityType, a => a.ActivityType)
        .Dimension("Page", "{$xperiencecommunity.reporting.sources.activities.page$}", PageName)
        .OffersFilter(ReportingFilters.Page, PageValue)
        .Dimension("Form", "{$xperiencecommunity.reporting.sources.activities.form$}", $"f.{nameof(BizFormInfo.FormDisplayName)}")
        .LinksTo(ReportingFilters.Form, $"f.{nameof(BizFormInfo.FormName)}")
        .Dimension("Channel", "{$xperiencecommunity.reporting.sources.activities.channel$}", $"ch.{nameof(ChannelInfo.ChannelDisplayName)}")
        .LinksTo<ChannelInfo>(ReportingFilters.Channel, ch => ch.ChannelName)
        .Dimension("ReferringSite", "{$xperiencecommunity.reporting.sources.activities.referringsite$}", ReferringSite)
        .OffersFilter(ReportingFilters.ReferringSite, ReferringSite)
        .Dimension("VisitedSite", "{$xperiencecommunity.reporting.sources.activities.visitedsite$}", VisitedSite)
        .OffersFilter(ReportingFilters.VisitedSite, VisitedSite)
        .Dimension<StateInfo>("State", "{$xperiencecommunity.reporting.sources.activities.state$}", st => st.StateDisplayName)
        .LinksTo<StateInfo>(ReportingFilters.State, st => st.StateName)
        .FilterBy<StateInfo>(ReportingFilters.State, st => st.StateName)
        .Dimension("ContactStatus", "{$xperiencecommunity.reporting.contactstatus$}", ContactStatus.Column, labels: ContactStatus.NameOf)
        .OffersFilter(ReportingFilters.ContactStatus, ContactStatus.Column)
        .FilterBy<CountryInfo>(ReportingFilters.Country, co => co.CountryName)

        // Read only by a tile of form submissions; a form outside the tile's own forms leaves no rows.
        .FilterBy(ReportingFilters.Form, $"f.{nameof(BizFormInfo.FormName)}")
        .FilterBy<ChannelInfo>(ReportingFilters.Channel, ch => ch.ChannelName)
        .Measure("Activities", "{$xperiencecommunity.reporting.sources.activities.activities$}", "COUNT(*)", ReportFormat.Number)
        .Measure("Contacts", "{$xperiencecommunity.reporting.sources.activities.uniquecontacts$}", "COUNT(DISTINCT person.PersonID)", ReportFormat.Number, additive: false, zeroWhenEmpty: true)
        .RecordsOnly();

    /// <summary>Gives the columns of the records, for those who may list them.</summary>
    /// <param name="settings">Not used: the columns are the same for every tile.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The columns.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(ActivitiesSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>(
        [
            new(nameof(ActivityInfo.ActivityCreated), "{$xperiencecommunity.reporting.sources.activities.logged$}", ReportFormat.Text),
            new(TypeColumn, "{$xperiencecommunity.reporting.sources.activities.activitytype$}", ReportFormat.Text),
            new(ContactColumn, "{$xperiencecommunity.reporting.sources.activities.contact$}", ReportFormat.Text),
            new(PageColumn, "{$xperiencecommunity.reporting.sources.activities.page$}", ReportFormat.Text),
            new(nameof(BizFormInfo.FormDisplayName), "{$xperiencecommunity.reporting.sources.activities.form$}", ReportFormat.Text),
            new(nameof(ChannelInfo.ChannelDisplayName), "{$xperiencecommunity.reporting.sources.activities.channel$}", ReportFormat.Text),
            new(nameof(StateInfo.StateDisplayName), "{$xperiencecommunity.reporting.sources.activities.state$}", ReportFormat.Text),
        ]);

    /// <summary>Counts profiles instead of contacts while Customer Data Platform is on; a contact without a profile is nobody then.</summary>
    /// <param name="settings">Not used: the people don't depend on them.</param>
    /// <returns>The activities with their profile, or null for the activities with their contact.</returns>
    public override string? From(ActivitiesSettings settings) => customerDataPlatform.IsEnabled
        ? $"{activities}{ContactStatus.ByProfile} OUTER APPLY (SELECT MAX(r.{CustomerDataPlatformNames.ProfileReferenceProfileIdColumn}) AS PersonID"
            + $" FROM {CustomerDataPlatformNames.ProfileReferenceTable} r"
            + $" WHERE r.{CustomerDataPlatformNames.ProfileReferenceContactIdColumn} = a.{nameof(ActivityInfo.ActivityContactID)}) person"
        : null;

    /// <summary>Tells whether a tile reads a filter: the Form filter only when the tile counts form submissions and nothing else.</summary>
    /// <param name="filterIdentifier">The filter's identifier.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>False for the Form filter on any other tile.</returns>
    public override bool ReadsFilter(string filterIdentifier, ActivitiesSettings settings) =>
        filterIdentifier != ReportingFilters.Form || string.Equals(settings.ActivityType, PredefinedActivityType.BIZFORM_SUBMIT, StringComparison.OrdinalIgnoreCase);

    /// <summary>Keeps the chosen activity type, and of it the chosen pages or forms.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">Not used.</param>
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
            LeaveOutOwnSites(where, ReferringSite);
        }

        if (string.Equals(settings.ActivityType, PredefinedActivityType.BIZFORM_SUBMIT, StringComparison.OrdinalIgnoreCase)
            && settings.Forms?.ToList() is { Count: > 0 } forms)
        {
            where.WhereIn($"f.{nameof(BizFormInfo.FormName)}", forms);
        }
    }

    /// <inheritdoc />
    public void ExceptOwnSites(WhereCondition condition, string field)
    {
        if (string.Equals(field, ReportingFilters.VisitedSite, StringComparison.OrdinalIgnoreCase))
        {
            LeaveOutOwnSites(condition, VisitedSite);
        }
        else if (string.Equals(field, ReportingFilters.ReferringSite, StringComparison.OrdinalIgnoreCase))
        {
            LeaveOutOwnSites(condition, ReferringSite);
        }
    }

    /// <summary>
    /// Leaves out the site's own domains, those stored with its website channels and those in its configuration; rows without a site stay.
    /// </summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="site">The column with the site.</param>
    private void LeaveOutOwnSites(WhereCondition where, string site)
    {
        // One mention of the site, because SQL Server reads the address again for each. Domains can't have a "|".
        string configured = string.Concat(ConfiguredSites().Select(own => $"{own.ToLowerInvariant()}|"));
        where.Where($"ISNULL(CHARINDEX('|' + LOWER({site}) COLLATE Latin1_General_BIN2 + '|', owned.Sites + @ConfiguredSites), 0) = 0",
            new QueryDataParameters { { "ConfiguredSites", configured } });
    }

    /// <summary>
    /// Writes the join that gives the site in an address: its domain without "www.", or null without an address. Never the path or query, which can
    /// hold what a person searched for. This runs for every activity: only the start of the address is read, byte by byte, and each step mentions the one
    /// before as seldom as it can, because SQL Server repeats a step for each mention.
    /// </summary>
    /// <param name="address">The column with the address.</param>
    /// <param name="alias">The alias whose <c>Site</c> column holds the site.</param>
    /// <returns>The SQL to add to the tables.</returns>
    private static string SiteOf(string address, string alias) =>
        $" CROSS APPLY (SELECT CONVERT(nvarchar(300), {address}) COLLATE Latin1_General_BIN2 AS Url) {alias}url"
        + $" CROSS APPLY (SELECT SUBSTRING({alias}url.Url, CHARINDEX('://', {alias}url.Url + '://') + 3, 253) AS Rest) {alias}rest"
        // An empty domain becomes null.
        + $" CROSS APPLY (SELECT LEFT({alias}rest.Rest, NULLIF(PATINDEX('%[/?#:]%', {alias}rest.Rest + '/'), 1) - 1) AS Host) {alias}host"
        + $" CROSS APPLY (SELECT STUFF({alias}host.Host, 1, CASE WHEN {alias}rest.Rest LIKE '[wW][wW][wW].%' THEN 4 ELSE 0 END, '') COLLATE DATABASE_DEFAULT AS Site) {alias}";

    /// <summary>Lists the domains in the site's configuration, main and alias, of every channel and language, written like a referring site: without "www.", port or path.</summary>
    /// <returns>The domains, once each; empty when the configuration names none.</returns>
    private List<string> ConfiguredSites() =>
        [.. channelDomains.Value.DomainOverrides.Values.SelectMany(channel => channel.Domains)
            .Concat(channelDomains.Value.LanguageDomains.Values.SelectMany(channel => channel.Domains.Values).SelectMany(domains => domains))
            .Select(domain => domain.Split('/', '?', '#', ':')[0])
            .Select(host => host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host)
            .Where(host => host.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)];
}
