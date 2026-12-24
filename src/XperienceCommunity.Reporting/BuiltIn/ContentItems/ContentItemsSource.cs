using CMS.ContentEngine;
using CMS.ContentEngine.Internal;
using CMS.ContentWorkflowEngine;
using CMS.DataEngine;
using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.UIPages;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<ContentItemsSource>(
    ContentItemsSource.Identifier,
    "{$xperiencecommunity.reporting.sources.contentitems.displayname$}",
    Description = "{$xperiencecommunity.reporting.sources.contentitems.description$}",
    IconName = Icons.Doc,
    Permission = ReportingPermissions.MarketingData)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>
/// Content items as they are now, once per language, with the status of their latest version. How they were before isn't stored, so the date range
/// applies only to a tile that follows the day an item was created or last modified. Adding a tile takes access to every workspace and channel it reads, because names of unpublished items can give things away.
/// </summary>
/// <param name="items">Reads where the items are.</param>
[RecordsPermission]
internal sealed class ContentItemsSource(IInfoProvider<ContentItemInfo> items) : SqlReportDataSource<ContentItemsSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.ContentItems";

    /// <summary>The column this source adds for the name of the status.</summary>
    private const string StatusColumn = "XperienceReportingStatus";

    /// <summary>The column this source adds for the name of the user who changed the item last.</summary>
    private const string ModifiedByColumn = "XperienceReportingModifiedBy";

    /// <summary>The status of an item's latest version.</summary>
    private const string Status = $"m.{nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataLatestVersionStatus)}";

    /// <summary>One row per item and language. Folders of a website channel have no content type and are left out.</summary>
    private static readonly string fromTables = "CMS_ContentItemLanguageMetadata m"
        + " INNER JOIN CMS_ContentItem i ON i.ContentItemID = m.ContentItemLanguageMetadataContentItemID"
        + " INNER JOIN CMS_Class t ON t.ClassID = i.ContentItemContentTypeID"
        + " LEFT JOIN CMS_Channel ch ON ch.ChannelID = i.ContentItemChannelID"
        + " LEFT JOIN CMS_ContentLanguage l ON l.ContentLanguageID = m.ContentItemLanguageMetadataContentLanguageID"
        + " LEFT JOIN CMS_ContentWorkflowStep w ON w.ContentWorkflowStepID = m.ContentItemLanguageMetadataContentWorkflowStepID"
        + " LEFT JOIN CMS_User u ON u.UserID = m.ContentItemLanguageMetadataModifiedByUserID"
        + $" CROSS APPLY (SELECT {Status} AS {StatusColumn},"
        + $" ISNULL(NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '') + ' (' + u.UserName + ')', u.UserName) AS {ModifiedByColumn}) x";

    /// <summary>Declares what items can be grouped by, their counts and detail rows.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From(fromTables)
        .Reads<ContentItemLanguageMetadataInfo>("m")
        .Reads<ContentItemInfo>("i")
        .Reads<DataClassInfo>("t")
        .Reads<ChannelInfo>("ch")
        .Reads<ContentLanguageInfo>("l")
        .Reads<ContentWorkflowStepInfo>("w")
        .Reads<UserInfo>("u")
        .AdditionalDate("Created", "{$xperiencecommunity.reporting.sources.contentitems.created$}", $"m.{nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataCreatedWhen)}")
        .AdditionalDate("Modified", "{$xperiencecommunity.reporting.sources.contentitems.modified$}", $"m.{nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataModifiedWhen)}")
        .Dimension("Status", "{$xperiencecommunity.reporting.sources.contentitems.status$}", $"x.{StatusColumn}", labels: ContentStatusOptions.NameOf)
        .OffersFilter(ReportingFilters.ContentStatus, $"x.{StatusColumn}", "{$xperiencecommunity.reporting.sources.contentitems.statusfilter$}")
        .Dimension("WorkflowStep", "{$xperiencecommunity.reporting.sources.contentitems.workflowstep$}", $"w.{nameof(ContentWorkflowStepInfo.ContentWorkflowStepDisplayName)}")
        .OffersFilter<ContentWorkflowStepInfo>(ReportingFilters.WorkflowStep, w => w.ContentWorkflowStepName)
        .Dimension("ContentType", "{$xperiencecommunity.reporting.sources.contentitems.contenttype$}", $"t.{nameof(DataClassInfo.ClassDisplayName)}")
        .OffersFilter<DataClassInfo>(ReportingFilters.ContentType, t => t.ClassName)
        .Dimension("Channel", "{$xperiencecommunity.reporting.sources.contentitems.channel$}", $"ch.{nameof(ChannelInfo.ChannelDisplayName)}")
        .Dimension("Language", "{$xperiencecommunity.reporting.sources.contentitems.language$}", $"l.{nameof(ContentLanguageInfo.ContentLanguageDisplayName)}")
        .OffersFilter<ContentLanguageInfo>(ReportingFilters.ContentLanguage, l => l.ContentLanguageName)
        .Dimension("ModifiedBy", "{$xperiencecommunity.reporting.sources.contentitems.lastmodifiedby$}", $"x.{ModifiedByColumn}")
        .Measure("Items", "{$xperiencecommunity.reporting.sources.contentitems.items$}", "COUNT(*)", ReportFormat.Number)
        .Measure("ScheduledToPublish", "{$xperiencecommunity.reporting.sources.contentitems.scheduledtopublish$}",
            $"COUNT(m.{nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataScheduledPublishWhen)})", ReportFormat.Number)
        .Measure("ScheduledToUnpublish", "{$xperiencecommunity.reporting.sources.contentitems.scheduledtounpublish$}",
            $"COUNT(m.{nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataScheduledUnpublishWhen)})", ReportFormat.Number)
        .InWorkspace(typeof(ContentHubApplication), $"i.{nameof(ContentItemInfo.ContentItemWorkspaceID)}")
        .InChannel($"i.{nameof(ContentItemInfo.ContentItemChannelID)}")
        .Rows();

    /// <summary>Gives the columns of an item in the Rows view.</summary>
    /// <param name="settings">Not used: the columns are the same for every tile.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The columns.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(ContentItemsSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>(
        [
            new(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataModifiedWhen), "{$xperiencecommunity.reporting.sources.contentitems.modified$}", ReportFormat.Text),
            new(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataCreatedWhen), "{$xperiencecommunity.reporting.sources.contentitems.created$}", ReportFormat.Text),
            new(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataDisplayName), "{$xperiencecommunity.reporting.sources.contentitems.name$}", ReportFormat.Text),
            new(nameof(DataClassInfo.ClassDisplayName), "{$xperiencecommunity.reporting.sources.contentitems.contenttype$}", ReportFormat.Text),
            new(nameof(ChannelInfo.ChannelDisplayName), "{$xperiencecommunity.reporting.sources.contentitems.channel$}", ReportFormat.Text),
            new(nameof(ContentLanguageInfo.ContentLanguageDisplayName), "{$xperiencecommunity.reporting.sources.contentitems.language$}", ReportFormat.Text),
            new(StatusColumn, "{$xperiencecommunity.reporting.sources.contentitems.status$}", ReportFormat.Text) { Labels = ContentStatusOptions.NameOf },
            new(nameof(ContentWorkflowStepInfo.ContentWorkflowStepDisplayName), "{$xperiencecommunity.reporting.sources.contentitems.workflowstep$}", ReportFormat.Text),
            new(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataScheduledUnpublishWhen), "{$xperiencecommunity.reporting.sources.contentitems.scheduledtounpublish$}", ReportFormat.Text),
            new(ModifiedByColumn, "{$xperiencecommunity.reporting.sources.contentitems.modifiedby$}", ReportFormat.Text),
        ]);

    /// <summary>Keeps the items of the chosen kind, content types, statuses and workflow steps.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">Not used: the source has no filters.</param>
    /// <param name="settings">The tile's settings.</param>
    public override void Where(WhereCondition where, ReportQuery query, ContentItemsSettings settings)
    {
        NarrowTypes(where, settings);
        if (settings.Statuses?.ToList() is { Count: > 0 } statuses)
        {
            where.WhereIn(Status, [.. ContentStatusOptions.All.Where(status => statuses.Contains(status.Status.ToString(), StringComparer.OrdinalIgnoreCase)).Select(status => (int)status.Status)]);
        }

        if (settings.WorkflowSteps?.ToList() is { Count: > 0 } steps)
        {
            where.WhereIn($"w.{nameof(ContentWorkflowStepInfo.ContentWorkflowStepName)}", steps);
        }
    }

    /// <summary>
    /// Names the workspaces and channels that have items of the chosen kind and content types. The chosen statuses and steps don't count, because
    /// items move between them all the time. Reads the database.
    /// </summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The workspaces of reusable items, and the channels of the others.</returns>
    public override async Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(ContentItemsSettings settings, CancellationToken cancellationToken)
    {
        var where = new WhereCondition();
        NarrowTypes(where, settings);
        var places = await items.Get()
            .From(new QuerySource(new QuerySourceTable("CMS_ContentItem", "i")).InnerJoin(new QuerySourceTable("CMS_Class", "t"), "i.ContentItemContentTypeID", "t.ClassID"))
            .Where(where)
            .Columns($"i.{nameof(ContentItemInfo.ContentItemWorkspaceID)}", $"i.{nameof(ContentItemInfo.ContentItemChannelID)}")
            .Distinct()
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);
        return [.. places.Select(place => place.ContentItemWorkspaceID > 0
            ? new ReportWorkspace(typeof(ContentHubApplication), place.ContentItemWorkspaceID)
            : new ReportChannel(place.ContentItemChannelID))];
    }

    /// <summary>Keeps the items of the chosen kind and content types.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="settings">The tile's settings.</param>
    private static void NarrowTypes(WhereCondition where, ContentItemsSettings settings)
    {
        if (!string.IsNullOrEmpty(settings.Kind))
        {
            where.WhereEquals($"t.{nameof(DataClassInfo.ClassContentTypeType)}", settings.Kind);
        }

        if (settings.ContentTypes?.ToList() is { Count: > 0 } types)
        {
            where.WhereIn($"t.{nameof(DataClassInfo.ClassName)}", types);
        }
    }
}
