using System.Text.Json;

using CMS.DataEngine;

using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads and writes drafts through Kentico's info provider, with their tiles, views and filters as JSON.</summary>
/// <param name="drafts">The draft provider.</param>
internal sealed class DraftStore(IInfoProvider<DraftInfo> drafts) : IDraftStore
{
    /// <inheritdoc />
    public async Task<StoredDraft?> Find(int dashboardId, int userId, CancellationToken cancellationToken) =>
        await FindRow(dashboardId, userId, cancellationToken) is { } row
            ? new StoredDraft(Read<StoredTile>(row.DraftOriginal), Read<StoredTile>(row.DraftTiles), row.DraftLastModified)
            {
                OriginalViews = Read<StoredView>(row.DraftOriginalViews),
                Views = Read<StoredView>(row.DraftViews),
                OriginalFilters = ReadFilters(row.DraftOriginalFilters),
                Filters = ReadFilters(row.DraftFilters),
            }
            : null;

    /// <inheritdoc />
    public async Task Save(int dashboardId, int userId, StoredDraft draft, CancellationToken cancellationToken)
    {
        var row = await FindRow(dashboardId, userId, cancellationToken) ?? new DraftInfo { DraftDashboardID = dashboardId, DraftUserID = userId };
        row.DraftOriginal = JsonSerializer.Serialize(draft.Original);
        row.DraftTiles = JsonSerializer.Serialize(draft.Tiles);
        row.DraftOriginalViews = JsonSerializer.Serialize(draft.OriginalViews);
        row.DraftViews = JsonSerializer.Serialize(draft.Views);
        row.DraftOriginalFilters = draft.OriginalFilters is null ? string.Empty : JsonSerializer.Serialize(draft.OriginalFilters);
        row.DraftFilters = draft.Filters is null ? string.Empty : JsonSerializer.Serialize(draft.Filters);
        row.DraftLastModified = draft.LastModified;
        await drafts.SetAsync(row, cancellationToken);
    }

    /// <inheritdoc />
    public async Task Remove(int dashboardId, int userId, CancellationToken cancellationToken)
    {
        if (await FindRow(dashboardId, userId, cancellationToken) is { } row)
        {
            await drafts.DeleteAsync(row, cancellationToken);
        }
    }

    /// <summary>Reads tiles or views from JSON.</summary>
    /// <typeparam name="T">Which of them.</typeparam>
    /// <param name="json">The JSON this class wrote; empty for none.</param>
    /// <returns>The items.</returns>
    private static IReadOnlyList<T> Read<T>(string json) => json.Length == 0 ? [] : JsonSerializer.Deserialize<List<T>>(json) ?? [];

    /// <summary>Reads a list of filters from JSON.</summary>
    /// <param name="json">The JSON this class wrote; empty in a draft of an earlier version.</param>
    /// <returns>The filters; null without any JSON.</returns>
    private static FilterList? ReadFilters(string json) => json.Length == 0 ? null : JsonSerializer.Deserialize<FilterList>(json);

    /// <summary>Finds the row of a person's draft.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="userId">The person's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The row; null when there is none.</returns>
    private async Task<DraftInfo?> FindRow(int dashboardId, int userId, CancellationToken cancellationToken) =>
        (await drafts.Get()
            .WhereEquals(nameof(DraftInfo.DraftDashboardID), dashboardId)
            .WhereEquals(nameof(DraftInfo.DraftUserID), userId)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken)).FirstOrDefault();
}
