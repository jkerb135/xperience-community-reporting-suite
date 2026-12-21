using System.Text.Json;

using CMS.DataEngine;

using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads and writes drafts through Kentico's info provider, with their tiles as JSON.</summary>
/// <param name="drafts">The draft provider.</param>
internal sealed class DraftStore(IInfoProvider<DraftInfo> drafts) : IDraftStore
{
    /// <inheritdoc />
    public async Task<StoredDraft?> Find(int dashboardId, int userId, CancellationToken cancellationToken) =>
        await FindRow(dashboardId, userId, cancellationToken) is { } row
            ? new StoredDraft(Read(row.DraftOriginal), Read(row.DraftTiles), row.DraftLastModified)
            : null;

    /// <inheritdoc />
    public async Task Save(int dashboardId, int userId, StoredDraft draft, CancellationToken cancellationToken)
    {
        var row = await FindRow(dashboardId, userId, cancellationToken) ?? new DraftInfo { DraftDashboardID = dashboardId, DraftUserID = userId };
        row.DraftOriginal = JsonSerializer.Serialize(draft.Original);
        row.DraftTiles = JsonSerializer.Serialize(draft.Tiles);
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

    /// <summary>Reads tiles from JSON.</summary>
    /// <param name="json">The JSON this class wrote.</param>
    /// <returns>The tiles.</returns>
    private static IReadOnlyList<StoredTile> Read(string json) => JsonSerializer.Deserialize<List<StoredTile>>(json) ?? [];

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
