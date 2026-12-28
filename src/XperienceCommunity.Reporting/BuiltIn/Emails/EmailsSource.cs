using System.Globalization;

using CMS.ContentEngine;
using CMS.DataEngine;
using CMS.EmailLibrary;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<EmailsSource>(
    EmailsSource.Identifier,
    "{$xperiencecommunity.reporting.sources.emails.displayname$}",
    Description = "{$xperiencecommunity.reporting.sources.emails.description$}",
    IconName = Icons.Message,
    Permission = ReportingPermissions.MarketingData,
    Filters = [ReportingFilters.Channel],
    AllowAssistant = true)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>
/// Emails by the day they were sent. Opens, clicks and unsubscriptions count for that day too, whenever they happened, so that no rate can be
/// above 100%. Every email to one recipient counts once, like the unique opens and clicks of Kentico's own statistics.
/// </summary>
[RecordsPermission(EmailChannelApplication.IDENTIFIER)]
internal sealed class EmailsSource : SqlReportDataSource<EmailsSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.Emails";

    /// <summary>
    /// One row per email sent to one recipient, with whether each thing happened to it. A click counts as an open, because images, which log
    /// opens, can be blocked. An email that bounced at first and was opened later was delivered.
    /// </summary>
    private const string Mailouts = "(SELECT h.ConfigurationID, h.Sent, h.Opened, h.Clicked, h.Unsubscribed,"
        + " CASE WHEN h.Bounced = 1 AND h.Opened = 0 THEN 1 ELSE 0 END AS Bounced"
        + $" FROM (SELECT {nameof(EmailStatisticsHitsInfo.EmailStatisticsHitsEmailConfigurationID)} AS ConfigurationID,"
        + $" MIN(CASE WHEN {HitType} = {Sent} THEN {nameof(EmailStatisticsHitsInfo.EmailStatisticsHitsTime)} END) AS Sent,"
        + $" MAX(CASE WHEN {HitType} IN ({Open}, {Click}) THEN 1 ELSE 0 END) AS Opened,"
        + $" MAX(CASE WHEN {HitType} = {Click} THEN 1 ELSE 0 END) AS Clicked,"
        + $" MAX(CASE WHEN {HitType} IN ({SoftBounce}, {HardBounce}) THEN 1 ELSE 0 END) AS Bounced,"
        + $" MAX(CASE WHEN {HitType} = {Unsubscribe} THEN 1 ELSE 0 END) AS Unsubscribed"
        + " FROM EmailLibrary_EmailStatisticsHits"
        + $" GROUP BY {nameof(EmailStatisticsHitsInfo.EmailStatisticsHitsEmailConfigurationID)}, {nameof(EmailStatisticsHitsInfo.EmailStatisticsHitsMailoutGUID)}) h)";

    /// <summary>
    /// The name of every email in its channel's primary language, or in another language when it has none there. Emails that share a name get
    /// their code name added, or they would be counted as one.
    /// </summary>
    private const string Emails = "(SELECT n.EmailConfigurationID, n.EmailConfigurationPurpose, n.ChannelID, n.ChannelName, n.ChannelDisplayName,"
        + " CASE WHEN COUNT(*) OVER (PARTITION BY n.EmailName) = 1 THEN n.EmailName ELSE n.EmailName + ' (' + n.EmailConfigurationName + ')' END AS EmailLabel"
        + " FROM (SELECT e.EmailConfigurationID, e.EmailConfigurationName, e.EmailConfigurationPurpose, ch.ChannelID, ch.ChannelName, ch.ChannelDisplayName,"
        + " ISNULL(m.EmailName, e.EmailConfigurationName) AS EmailName"
        + " FROM EmailLibrary_EmailConfiguration e"
        + " LEFT JOIN EmailLibrary_EmailChannel ec ON ec.EmailChannelID = e.EmailConfigurationEmailChannelID"
        + " LEFT JOIN CMS_Channel ch ON ch.ChannelID = ec.EmailChannelChannelID"
        + " OUTER APPLY (SELECT TOP 1 l.ContentItemLanguageMetadataDisplayName AS EmailName FROM CMS_ContentItemLanguageMetadata l"
        + " WHERE l.ContentItemLanguageMetadataContentItemID = e.EmailConfigurationContentItemID"
        + " ORDER BY CASE WHEN l.ContentItemLanguageMetadataContentLanguageID = ec.EmailChannelPrimaryContentLanguageID THEN 0 ELSE 1 END,"
        + " l.ContentItemLanguageMetadataContentLanguageID) m) n)";

    /// <summary>The column that tells what a record of <see cref="Mailouts"/> is about.</summary>
    private const string HitType = nameof(EmailStatisticsHitsInfo.EmailStatisticsHitsType);

    /// <summary>The number Kentico stores for an email that was sent.</summary>
    private const string Sent = "0";

    /// <summary>The number Kentico stores for an open.</summary>
    private const string Open = "1";

    /// <summary>The number Kentico stores for a click on a link.</summary>
    private const string Click = "2";

    /// <summary>The number Kentico stores for a temporary delivery problem.</summary>
    private const string SoftBounce = "3";

    /// <summary>The number Kentico stores for a permanent delivery problem.</summary>
    private const string HardBounce = "4";

    /// <summary>The number Kentico stores for an unsubscription.</summary>
    private const string Unsubscribe = "5";

    /// <summary>The number of emails that arrived.</summary>
    private const string Delivered = "SUM(1 - s.Bounced)";

    /// <summary>
    /// Declares the date sent, what emails can be grouped by, and their results. The rates divide as Kentico's Statistics page does: opens and
    /// clicks by delivered emails, unsubscriptions by sent ones.
    /// </summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From($"{Mailouts} s INNER JOIN {Emails} e ON e.EmailConfigurationID = s.ConfigurationID")
        .Reads<EmailConfigurationInfo>("e")
        .TimeDimension("Sent", "{$xperiencecommunity.reporting.sources.emails.datesent$}", "s.Sent")
        .Dimension("Email", "{$xperiencecommunity.reporting.sources.emails.email$}", "e.EmailLabel")
        .Dimension("Purpose", "{$xperiencecommunity.reporting.sources.emails.purpose$}", $"e.{nameof(EmailConfigurationInfo.EmailConfigurationPurpose)}", labels: purpose => EmailPurposeNames.Of((string)purpose))
        .OffersFilter<EmailConfigurationInfo>(ReportingFilters.EmailPurpose, e => e.EmailConfigurationPurpose, "{$xperiencecommunity.reporting.sources.emails.purposefilter$}")
        .Dimension("Channel", "{$xperiencecommunity.reporting.sources.emails.channel$}", $"e.{nameof(ChannelInfo.ChannelDisplayName)}")
        .LinksTo(ReportingFilters.Channel, $"e.{nameof(ChannelInfo.ChannelName)}")
        .FilterBy(ReportingFilters.Channel, $"e.{nameof(ChannelInfo.ChannelName)}")
        .Measure("EmailsSent", "{$xperiencecommunity.reporting.sources.emails.sent$}", "COUNT(*)", ReportFormat.Number)
        .Measure("Delivered", "{$xperiencecommunity.reporting.sources.emails.delivered$}", Delivered, ReportFormat.Number)
        .Measure("Opened", "{$xperiencecommunity.reporting.sources.emails.opened$}", "SUM(s.Opened)", ReportFormat.Number)
        .Measure("Clicked", "{$xperiencecommunity.reporting.sources.emails.clicked$}", "SUM(s.Clicked)", ReportFormat.Number)
        .Measure("Bounced", "{$xperiencecommunity.reporting.sources.emails.bounced$}", "SUM(s.Bounced)", ReportFormat.Number)
        .Measure("Unsubscribed", "{$xperiencecommunity.reporting.sources.emails.unsubscribed$}", "SUM(s.Unsubscribed)", ReportFormat.Number)
        .Measure("OpenRate", "{$xperiencecommunity.reporting.sources.emails.openrate$}", $"1.0 * SUM(s.Opened) / NULLIF({Delivered}, 0)", ReportFormat.Percent, additive: false)
        .Measure("ClickRate", "{$xperiencecommunity.reporting.sources.emails.clickrate$}", $"1.0 * SUM(s.Clicked) / NULLIF({Delivered}, 0)", ReportFormat.Percent, additive: false)
        .Measure("UnsubscribeRate", "{$xperiencecommunity.reporting.sources.emails.unsubscriberate$}", "1.0 * SUM(s.Unsubscribed) / NULLIF(COUNT(*), 0)", ReportFormat.Percent, additive: false)
        .InChannel($"e.{nameof(ChannelInfo.ChannelID)}")
        .RecordsOnly();

    /// <summary>Gives the columns of an email to one recipient, whom Kentico doesn't record, for those who may list them.</summary>
    /// <param name="settings">Not used: the columns are the same for every tile.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The columns.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(EmailsSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>(
        [
            new("Sent", "{$xperiencecommunity.reporting.sources.emails.datesent$}", ReportFormat.Text),
            new("EmailLabel", "{$xperiencecommunity.reporting.sources.emails.email$}", ReportFormat.Text),
            new(nameof(EmailConfigurationInfo.EmailConfigurationPurpose), "{$xperiencecommunity.reporting.sources.emails.purpose$}", ReportFormat.Text) { Labels = purpose => EmailPurposeNames.Of((string)purpose) },
            new(nameof(ChannelInfo.ChannelDisplayName), "{$xperiencecommunity.reporting.sources.emails.channel$}", ReportFormat.Text),
            new("Opened", "{$xperiencecommunity.reporting.sources.emails.opened$}", ReportFormat.Text) { Labels = YesNo },
            new("Clicked", "{$xperiencecommunity.reporting.sources.emails.clicked$}", ReportFormat.Text) { Labels = YesNo },
            new("Bounced", "{$xperiencecommunity.reporting.sources.emails.bounced$}", ReportFormat.Text) { Labels = YesNo },
            new("Unsubscribed", "{$xperiencecommunity.reporting.sources.emails.unsubscribed$}", ReportFormat.Text) { Labels = YesNo },
        ]);

    /// <summary>Says whether something happened to an email.</summary>
    /// <param name="happened">1 when it did, 0 when it didn't.</param>
    /// <returns>Yes or No.</returns>
    private static string YesNo(object happened) =>
        ReportingText.Get(Convert.ToBoolean(happened, CultureInfo.InvariantCulture) ? "sources.emails.yes" : "sources.emails.no");

    /// <summary>Keeps the emails with the chosen purpose.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">Not used.</param>
    /// <param name="settings">The tile's settings.</param>
    public override void Where(WhereCondition where, ReportQuery query, EmailsSettings settings)
    {
        if (!string.IsNullOrEmpty(settings.Purpose))
        {
            where.WhereEquals($"e.{nameof(EmailConfigurationInfo.EmailConfigurationPurpose)}", settings.Purpose);
        }
    }
}
