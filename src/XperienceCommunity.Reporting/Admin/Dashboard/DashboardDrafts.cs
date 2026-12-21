using Kentico.Xperience.Admin.Base.Authentication;

using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// The signed-in user's unsaved changes to dashboards. Everything done in edit mode goes to the user's own draft, which nothing else reads;
/// everyone sees it only once it is saved. The user is never taken from the client. Permissions are checked by the callers.
/// </summary>
/// <param name="tiles">Reads and replaces the saved tiles.</param>
/// <param name="drafts">Reads and writes drafts.</param>
/// <param name="users">Gives the signed-in user.</param>
internal sealed class DashboardDrafts(ITileStore tiles, IDraftStore drafts, IAuthenticatedUserAccessor users)
{
    /// <summary>Reads a dashboard's tiles as the user is editing them.</summary>
    /// <param name="dashboardId">The dashboard, which the user can open.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The draft's tiles and when it last changed; the saved tiles and null when the user has no unsaved changes.</returns>
    public async Task<(IReadOnlyList<StoredTile> Tiles, DateTime? Since)> Read(int dashboardId, CancellationToken cancellationToken) =>
        await drafts.Find(dashboardId, await UserId(), cancellationToken) is { } draft
            ? (draft.Tiles, draft.LastModified)
            : (await tiles.List(dashboardId, cancellationToken), null);

    /// <summary>Changes the user's draft, which starts from the saved tiles when there is none.</summary>
    /// <param name="dashboardId">The dashboard, which the user can edit.</param>
    /// <param name="change">Gives the new tiles from the present ones; everything about them is already checked.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    public async Task Change(int dashboardId, Func<IReadOnlyList<StoredTile>, IEnumerable<StoredTile>> change, CancellationToken cancellationToken)
    {
        var userId = await UserId();
        var draft = await drafts.Find(dashboardId, userId, cancellationToken);
        var original = draft?.Original ?? await tiles.List(dashboardId, cancellationToken);
        IReadOnlyList<StoredTile> changed = [.. change(draft?.Tiles ?? original).OrderBy(tile => tile.Placement.Y).ThenBy(tile => tile.Placement.X)];
        await drafts.Save(dashboardId, userId, new StoredDraft(original, changed, DateTime.Now), cancellationToken);
    }

    /// <summary>Makes the user's draft the dashboard everyone sees, and deletes the draft. Does nothing without unsaved changes.</summary>
    /// <param name="dashboardId">The dashboard, which the user can edit.</param>
    /// <param name="replaceOthers">Whether to replace what somebody else saved since the draft began.</param>
    /// <param name="cancellationToken">Cancels the reads and the writes.</param>
    /// <returns>False when somebody else saved the dashboard since and it was left as it is.</returns>
    public async Task<bool> Save(int dashboardId, bool replaceOthers, CancellationToken cancellationToken)
    {
        var userId = await UserId();
        if (await drafts.Find(dashboardId, userId, cancellationToken) is not { } draft)
        {
            return true;
        }

        if (!replaceOthers && !(await tiles.List(dashboardId, cancellationToken)).ToHashSet().SetEquals(draft.Original))
        {
            return false;
        }

        // In this order, so a failure in between leaves the changes in the draft instead of losing them.
        await tiles.ReplaceTiles(dashboardId, draft.Tiles, cancellationToken);
        await drafts.Remove(dashboardId, userId, cancellationToken);
        return true;
    }

    /// <summary>Drops the user's unsaved changes.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    public async Task Discard(int dashboardId, CancellationToken cancellationToken) => await drafts.Remove(dashboardId, await UserId(), cancellationToken);

    /// <summary>Gives the signed-in user's ID.</summary>
    /// <returns>The ID.</returns>
    /// <exception cref="InvalidOperationException">When nobody is signed in: a draft without an owner would be shared.</exception>
    private async Task<int> UserId() => (await users.Get())?.UserID is > 0 and var id ? id : throw new InvalidOperationException("Nobody is signed in.");
}
