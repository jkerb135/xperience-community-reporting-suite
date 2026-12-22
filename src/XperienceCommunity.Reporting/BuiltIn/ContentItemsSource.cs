using CMS.ContentEngine;
using CMS.ContentEngine.Internal;
using CMS.ContentWorkflowEngine;
using CMS.DataEngine;
using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.UIPages;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.Admin.TileProperties;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<ContentItemsSource>(
    ContentItemsSource.Identifier,
    "Content items",
    Description = "Pages, reusable items and emails as they are now, by status and workflow step. The date range doesn't apply.",
    IconName = Icons.Doc,
    Permission = ReportingPermissions.MarketingData)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>
/// Content items as they are now, once per language, with the status of their latest version. How they were before isn't stored, so the date range
/// doesn't apply. Adding a tile takes access to every workspace and channel it reads, because names of unpublished items can give things away.
/// </summary>
/// <param name="items">Reads where the items are.</param>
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
        + $" CROSS APPLY (SELECT CASE {Status} {string.Join(' ', ContentStatusOptions.All.Select(status => $"WHEN {status.Status:D} THEN '{status.Text}'"))} END AS {StatusColumn},"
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
        .Dimension("Status", "Status", $"x.{StatusColumn}")
        .Dimension("WorkflowStep", "Workflow step", $"w.{nameof(ContentWorkflowStepInfo.ContentWorkflowStepDisplayName)}")
        .Dimension("ContentType", "Content type", $"t.{nameof(DataClassInfo.ClassDisplayName)}")
        .Dimension("Channel", "Channel", $"ch.{nameof(ChannelInfo.ChannelDisplayName)}")
        .Dimension("Language", "Language", $"l.{nameof(ContentLanguageInfo.ContentLanguageDisplayName)}")
        .Dimension("ModifiedBy", "Last modified by", $"x.{ModifiedByColumn}")
        .Measure("Items", "Items", "COUNT(*)", ReportFormat.Number)
        .Measure("ScheduledToPublish", "Scheduled to publish",
            $"COUNT(m.{nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataScheduledPublishWhen)})", ReportFormat.Number)
        .Measure("ScheduledToUnpublish", "Scheduled to unpublish",
            $"COUNT(m.{nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataScheduledUnpublishWhen)})", ReportFormat.Number)
        .Rows();

    /// <summary>Gives the columns of an item in the Rows view.</summary>
    /// <param name="settings">Not used: the columns are the same for every tile.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The columns.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(ContentItemsSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>(
        [
            new(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataModifiedWhen), "Modified", ReportFormat.Text),
            new(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataDisplayName), "Name", ReportFormat.Text),
            new(nameof(DataClassInfo.ClassDisplayName), "Content type", ReportFormat.Text),
            new(nameof(ChannelInfo.ChannelDisplayName), "Channel", ReportFormat.Text),
            new(nameof(ContentLanguageInfo.ContentLanguageDisplayName), "Language", ReportFormat.Text),
            new(StatusColumn, "Status", ReportFormat.Text),
            new(nameof(ContentWorkflowStepInfo.ContentWorkflowStepDisplayName), "Workflow step", ReportFormat.Text),
            new(ModifiedByColumn, "Modified by", ReportFormat.Text),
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

/// <summary>The settings of a Content items tile.</summary>
public sealed class ContentItemsSettings : IReportSettings
{
    /// <summary>Gets or sets the kind of items to count: <c>Website</c>, <c>Reusable</c>, <c>Email</c> or <c>Headless</c>; null or empty for every kind.</summary>
    [DropDownComponent(Label = "Kind", DataProviderType = typeof(ContentKindOptions), Placeholder = "All kinds", Order = 1)]
    public string? Kind { get; set; }

    /// <summary>Gets or sets the code names of the content types to count; empty for every type.</summary>
    [GeneralSelectorComponent(typeof(ContentTypeOptions), Label = "Content types", ExplanationText = "Leave empty for all content types.", Order = 2)]
    public IEnumerable<string> ContentTypes { get; set; } = [];

    /// <summary>Gets or sets the statuses to count: <c>InitialDraft</c>, <c>Draft</c>, <c>Published</c> or <c>Unpublished</c>; empty for every status.</summary>
    [GeneralSelectorComponent(typeof(ContentStatusOptions), Label = "Statuses", ExplanationText = "Leave empty for all statuses.", Order = 3)]
    public IEnumerable<string> Statuses { get; set; } = [];

    /// <summary>Gets or sets the code names of the workflow steps to count; empty for every item, in a workflow or not.</summary>
    [GeneralSelectorComponent(typeof(WorkflowStepOptions), Label = "Workflow steps",
        ExplanationText = "Leave empty for all items, in a workflow or not.", Order = 4)]
    public IEnumerable<string> WorkflowSteps { get; set; } = [];
}

/// <summary>The kinds of content items for the Kind setting.</summary>
internal sealed class ContentKindOptions : IDropDownOptionsProvider
{
    /// <summary>Gives one option per kind.</summary>
    /// <returns>The options.</returns>
    public Task<IEnumerable<DropDownOptionItem>> GetOptionItems() => Task.FromResult<IEnumerable<DropDownOptionItem>>(
    [
        new() { Value = ClassContentTypeType.WEBSITE, Text = "Pages" },
        new() { Value = ClassContentTypeType.REUSABLE, Text = "Reusable items" },
        new() { Value = ClassContentTypeType.EMAIL, Text = "Emails" },
        new() { Value = ClassContentTypeType.HEADLESS, Text = "Headless items" },
    ]);
}

/// <summary>Lists the content types for the Content types setting.</summary>
/// <param name="types">Reads content types and other classes.</param>
internal sealed class ContentTypeOptions(IInfoProvider<DataClassInfo> types) : CodeNameOptions<DataClassInfo>(types)
{
    /// <summary>Leaves out the classes that aren't content types.</summary>
    /// <param name="all">Every class.</param>
    /// <returns>The content types.</returns>
    protected override Task<List<DataClassInfo>> Offered(List<DataClassInfo> all) =>
        Task.FromResult(all.Where(type => !string.IsNullOrEmpty(type.ClassContentTypeType)).ToList());
}

/// <summary>The statuses of a content item for the Statuses setting.</summary>
internal sealed class ContentStatusOptions() : FixedOptions(All.Select(status => (status.Status.ToString(), status.Text)))
{
    /// <summary>Gets the statuses with their names. Kentico calls a published item with a newer version Draft too, so that one gets a name of its own.</summary>
    public static IReadOnlyList<(VersionStatus Status, string Text)> All { get; } =
    [
        (VersionStatus.InitialDraft, "Draft"),
        (VersionStatus.Draft, "Changes not published"),
        (VersionStatus.Published, "Published"),
        (VersionStatus.Unpublished, "Unpublished"),
    ];
}

/// <summary>Lists the workflow steps for the Workflow steps setting.</summary>
/// <param name="steps">Reads workflow steps.</param>
/// <param name="workflows">Reads workflows.</param>
internal sealed class WorkflowStepOptions(IInfoProvider<ContentWorkflowStepInfo> steps, IInfoProvider<ContentWorkflowInfo> workflows) : CodeNameOptions<ContentWorkflowStepInfo>(steps)
{
    /// <summary>Gives a step's name with its workflow's, because steps of different workflows can share a name. Reads the database.</summary>
    /// <param name="item">The step.</param>
    /// <returns>The name.</returns>
    protected override string DisplayName(ContentWorkflowStepInfo item) =>
        $"{item.ContentWorkflowStepDisplayName} ({workflows.Get(item.ContentWorkflowStepWorkflowID)?.ContentWorkflowDisplayName})";
}
