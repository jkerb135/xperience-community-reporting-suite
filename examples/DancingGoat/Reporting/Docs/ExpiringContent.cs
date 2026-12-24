#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.ContentEngine;
using CMS.ContentEngine.Internal;
using CMS.DataEngine;

using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.UIPages;

using XperienceCommunity.Reporting;

// docs:start expiring-content-registration
[assembly: RegisterReportDataSource<ExpiringContentSource>(
    "DancingGoat.ExpiringContent",
    "Expiring content",
    Description = "This data source reports published content whose expiry date has passed or is near, of every content type that has one.",
    IconName = Icons.Clock)]
// docs:end expiring-content-registration

namespace DancingGoat.Reporting.Docs;

// docs:start expiring-content-source
/// <summary>A published content item with its expiry date.</summary>
/// <param name="Name">The item's name in its language.</param>
/// <param name="ContentType">The name of its content type.</param>
/// <param name="ExpiresOn">The last day it is valid.</param>
/// <param name="IsExpired">Whether that day has passed.</param>
/// <param name="WorkspaceId">The workspace of a reusable item; null for others.</param>
/// <param name="ChannelId">The channel of a page, email or headless item; null for others.</param>
public sealed record ExpiringItem(string Name, string ContentType, DateOnly ExpiresOn, bool IsExpired, int? WorkspaceId, int? ChannelId);

/// <summary>
/// Published content that expires soon or already has. It finds the content types by a reusable field schema they share, so a content type you
/// add the schema to later counts without a change here.
/// </summary>
/// <param name="executor">Runs content item queries.</param>
/// <param name="metadata">Reads the names of the items.</param>
/// <param name="time">Tells which day it is on the server.</param>
[RecordsPermission]
public sealed class ExpiringContentSource(IContentQueryExecutor executor, IInfoProvider<ContentItemLanguageMetadataInfo> metadata, TimeProvider time)
    : RowReportDataSource<ExpiringItem, ExpiringContentSettings>
{
    /// <summary>The code name of the reusable field schema.</summary>
    public const string Schema = "ContentExpiry";

    /// <summary>The code name of its date field.</summary>
    public const string ExpiresOn = "ContentExpiryExpiresOn";

    /// <summary>
    /// Offers the content type, whether the item has expired, a count, and detail rows for those who can view the item's workspace or channel.
    /// There is no time dimension, because a dashboard's range never reaches past today.
    /// </summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(RowReportDataSourceBuilder<ExpiringItem> source) => source
        .Dimension("ContentType", "Content type", item => item.ContentType)
        .Dimension("IsExpired", "Has expired", item => item.IsExpired, ReportDimensionType.Boolean)
        .Count("Items", "Items")
        .Column("Name", "Name", item => item.Name)
        .Column("ContentType", "Content type", item => item.ContentType)
        .Column("ExpiresOn", "Expires on", item => item.ExpiresOn)
        .InWorkspace(typeof(ContentHubApplication), item => item.WorkspaceId)
        .InChannel(item => item.ChannelId);

    /// <summary>Loads the published items that expire within the tile's number of days, and those that already have. Reads the database.</summary>
    /// <param name="context">Not used: the setting takes the place of the range.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The items, once per language they are published in.</returns>
    public override async Task<IEnumerable<ExpiringItem>> Load(ReportContext context, ExpiringContentSettings settings, CancellationToken cancellationToken)
    {
        var today = time.GetLocalNow().Date;
        var items = await Find(found => found
            .Where(where => where.WhereLess(ExpiresOn, today.AddDays(settings.ExpiresWithinDays + 1)))
            .TopN(MaxRows + 1), cancellationToken);

        // The query gives an item's code name only; the name people see is stored once per language.
        var names = (await metadata.Get()
            .Columns(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataContentItemID),
                nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataContentLanguageID),
                nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataDisplayName))
            .WhereIn(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataContentItemID), items.Select(item => item.ContentItemID).Distinct().ToList())
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .ToDictionary(
                name => (name.ContentItemLanguageMetadataContentItemID, name.ContentItemLanguageMetadataContentLanguageID),
                name => name.ContentItemLanguageMetadataDisplayName);

        return items.Select(item => new ExpiringItem(
            names.GetValueOrDefault((item.ContentItemID, item.ContentItemCommonDataContentLanguageID), item.ContentItemName),
            DataClassInfoProvider.GetDataClassInfo(item.ContentTypeName).ClassDisplayName,
            DateOnly.FromDateTime(item.GetValue<DateTime>(ExpiresOn)),
            item.GetValue<DateTime>(ExpiresOn) < today,
            Id(item, nameof(ContentItemInfo.ContentItemWorkspaceID)),
            Id(item, nameof(ContentItemInfo.ContentItemChannelID))));
    }

    /// <summary>Names the workspaces and channels that have content with an expiry date, whenever it expires. Reads the database.</summary>
    /// <param name="settings">Not used: the number of days doesn't count, because other items come into it every day.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The workspaces of reusable items, and the channels of the others.</returns>
    public override async Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(ExpiringContentSettings settings, CancellationToken cancellationToken)
    {
        var items = await Find(found => found
            .Columns(nameof(ContentItemInfo.ContentItemWorkspaceID), nameof(ContentItemInfo.ContentItemChannelID))
            .Where(where => where.WhereNotNull(ExpiresOn)), cancellationToken);
        return
        [
            .. items.Select(item => Id(item, nameof(ContentItemInfo.ContentItemWorkspaceID))).OfType<int>().Distinct().Select(id => new ReportWorkspace(typeof(ContentHubApplication), id)),
            .. items.Select(item => Id(item, nameof(ContentItemInfo.ContentItemChannelID))).OfType<int>().Distinct().Select(id => new ReportChannel(id)),
        ];
    }

    /// <summary>
    /// Finds published items of every content type with the schema, once per language, those only signed-in members can read included. Reads the
    /// database.
    /// </summary>
    /// <param name="narrow">Adds conditions, a limit or columns.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The items.</returns>
    private async Task<List<IContentQueryDataContainer>> Find(Action<ContentQueryParameters> narrow, CancellationToken cancellationToken) =>
        [.. await executor.GetResult(
            new ContentItemQueryBuilder().ForContentTypes(types => types.OfReusableSchema(Schema)).Parameters(narrow),
            item => item,
            new ContentQueryExecutionOptions { ForPreview = false, IncludeSecuredItems = true },
            cancellationToken)];

    /// <summary>Reads the ID of an item's workspace or channel.</summary>
    /// <param name="item">The item.</param>
    /// <param name="column">The column.</param>
    /// <returns>The ID, or null when the item has none.</returns>
    private static int? Id(IContentQueryDataContainer item, string column) => item.GetValue<int?>(column) is > 0 and var id ? id : null;
}
// docs:end expiring-content-source

// docs:start expiring-content-settings
/// <summary>The settings of an Expiring content tile.</summary>
public sealed class ExpiringContentSettings : IReportSettings
{
    /// <summary>Gets or sets how many days ahead the tile looks; 0 for what expires today or has expired.</summary>
    [NumberInputComponent(Label = "Expires within (days)", ExplanationText = "Content that has already expired always counts.")]
    [RequiredValidationRule(ErrorMessage = "Enter a number from 0 to 3650.")]
    [MinimumIntegerValueValidationRule(0, ErrorMessage = "Enter a number from 0 to 3650.")]
    [MaximumIntegerValueValidationRule(3650, ErrorMessage = "Enter a number from 0 to 3650.")]
    public int ExpiresWithinDays { get; set; } = 30;
}
// docs:end expiring-content-settings
