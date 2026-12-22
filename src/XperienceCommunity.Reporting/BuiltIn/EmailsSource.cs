using System.Globalization;

using CMS.ContentEngine;
using CMS.DataEngine;
using CMS.EmailLibrary;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<EmailsSource>(
    EmailsSource.Identifier,
    "Emails",
    Description = "Emails sent from your email channels, and how many were opened, clicked, bounced or led to an unsubscription.",
    IconName = Icons.Message,
    Permission = ReportingPermissions.MarketingData,
    Filters = [ReportingFilters.Channel],
    AllowAssistant = true)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>
/// Emails by the day they were sent. Opens, clicks and unsubscriptions count for that day too, whenever they happened, so that no rate can be
/// above 100%. Every email to one recipient counts once, like the unique opens and clicks of Kentico's own statistics.
/// </summary>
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
    private const string Emails = "(SELECT n.EmailConfigurationID, n.EmailConfigurationPurpose, n.ChannelID, n.ChannelDisplayName,"
        + " CASE WHEN COUNT(*) OVER (PARTITION BY n.EmailName) = 1 THEN n.EmailName ELSE n.EmailName + ' (' + n.EmailConfigurationName + ')' END AS EmailLabel"
        + " FROM (SELECT e.EmailConfigurationID, e.EmailConfigurationName, e.EmailConfigurationPurpose, ch.ChannelID, ch.ChannelDisplayName,"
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
        .TimeDimension("Sent", "Date sent", "s.Sent")
        .Dimension("Email", "Email", "e.EmailLabel")
        .Dimension("Purpose", "Purpose", $"e.{nameof(EmailConfigurationInfo.EmailConfigurationPurpose)}", labels: purpose => EmailPurposeNames.Of((string)purpose))
        .Dimension("Channel", "Channel", $"e.{nameof(ChannelInfo.ChannelDisplayName)}")
        .LinksTo(ReportingFilters.Channel, $"e.{nameof(ChannelInfo.ChannelID)}")
        .Measure("EmailsSent", "Sent", "COUNT(*)", ReportFormat.Number)
        .Measure("Delivered", "Delivered", Delivered, ReportFormat.Number)
        .Measure("Opened", "Opened", "SUM(s.Opened)", ReportFormat.Number)
        .Measure("Clicked", "Clicked", "SUM(s.Clicked)", ReportFormat.Number)
        .Measure("Bounced", "Bounced", "SUM(s.Bounced)", ReportFormat.Number)
        .Measure("Unsubscribed", "Unsubscribed", "SUM(s.Unsubscribed)", ReportFormat.Number)
        .Measure("OpenRate", "Open rate", $"1.0 * SUM(s.Opened) / NULLIF({Delivered}, 0)", ReportFormat.Percent, additive: false)
        .Measure("ClickRate", "Click rate", $"1.0 * SUM(s.Clicked) / NULLIF({Delivered}, 0)", ReportFormat.Percent, additive: false)
        .Measure("UnsubscribeRate", "Unsubscribe rate", "1.0 * SUM(s.Unsubscribed) / NULLIF(COUNT(*), 0)", ReportFormat.Percent, additive: false);

    /// <summary>Keeps the emails with the chosen purpose, sent from the selected channel.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">The query, with the selected filter values.</param>
    /// <param name="settings">The tile's settings.</param>
    public override void Where(WhereCondition where, ReportQuery query, EmailsSettings settings)
    {
        if (!string.IsNullOrEmpty(settings.Purpose))
        {
            where.WhereEquals($"e.{nameof(EmailConfigurationInfo.EmailConfigurationPurpose)}", settings.Purpose);
        }

        if (query.Context.Filters.TryGetValue(ReportingFilters.Channel, out string? channel))
        {
            where.WhereEquals($"e.{nameof(ChannelInfo.ChannelID)}", int.Parse(channel, CultureInfo.InvariantCulture));
        }
    }
}

/// <summary>The settings of an Emails tile.</summary>
public sealed class EmailsSettings : IReportSettings
{
    /// <summary>Gets or sets the purpose of the emails to count, for example <c>Regular</c>; null or empty for every purpose.</summary>
    [DropDownComponent(Label = "Purpose", DataProviderType = typeof(EmailPurposeNames), Placeholder = "All purposes", Order = 1)]
    public string? Purpose { get; set; }
}

/// <summary>The purposes an email can have, by the names Kentico's administration shows.</summary>
internal sealed class EmailPurposeNames : IDropDownOptionsProvider
{
    /// <summary>The names by the value Kentico stores.</summary>
    private static readonly Dictionary<string, string> names = new(StringComparer.OrdinalIgnoreCase)
    {
        [EmailPurposeOptions.REGULAR] = "Regular",
        [EmailPurposeOptions.FORMAUTORESPONDER] = "Form autoresponder",
        [EmailPurposeOptions.CONFIRMATION] = "Confirmation",
        [EmailPurposeOptions.AUTOMATION] = "Automation",
        [EmailPurposeOptions.COMMERCEORDERSTATUSCHANGE] = "Order status change",
    };

    /// <summary>Gives the name of a purpose.</summary>
    /// <param name="purpose">The stored value.</param>
    /// <returns>The name, or the value itself for a purpose a later version of Kentico adds.</returns>
    public static string Of(string purpose) => names.GetValueOrDefault(purpose, purpose);

    /// <summary>Gives one option per purpose.</summary>
    /// <returns>The options.</returns>
    public Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        Task.FromResult(names.Select(purpose => new DropDownOptionItem { Value = purpose.Key, Text = purpose.Value }));
}
