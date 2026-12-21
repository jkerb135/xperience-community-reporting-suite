using System.Text.Json;

using Kentico.Xperience.Admin.Base.Authentication;

using XperienceCommunity.Reporting.Layout;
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

    /// <summary>Reads a dashboard's views as the user is editing them.</summary>
    /// <param name="dashboardId">The dashboard, which the user can open.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The draft's views, or the saved ones when the user has no unsaved changes; in their order.</returns>
    public async Task<IReadOnlyList<StoredView>> ReadViews(int dashboardId, CancellationToken cancellationToken) =>
        (await drafts.Find(dashboardId, await UserId(), cancellationToken))?.Views ?? await tiles.ListViews(dashboardId, cancellationToken);

    /// <summary>Tells who can open the dashboard as the user is editing it.</summary>
    /// <param name="dashboardId">The dashboard, which the user can open.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>True when only the people of its views can.</returns>
    public async Task<bool> ReadViewsOnly(int dashboardId, CancellationToken cancellationToken) =>
        await drafts.Find(dashboardId, await UserId(), cancellationToken) is { } draft
            ? draft.ViewsOnly
            : await tiles.FindDashboard(dashboardId, cancellationToken) is { ViewsOnly: true };

    /// <summary>Changes the tiles of the user's draft, which starts from the saved dashboard when there is none. A tile that is gone leaves every view.</summary>
    /// <param name="dashboardId">The dashboard, which the user can edit.</param>
    /// <param name="change">Gives the new tiles from the present ones; everything about them is already checked.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    public Task Change(int dashboardId, Func<IReadOnlyList<StoredTile>, IEnumerable<StoredTile>> change, CancellationToken cancellationToken) =>
        Change(dashboardId, draft =>
        {
            IReadOnlyList<StoredTile> changed = [.. change(draft.Tiles).OrderBy(tile => tile.Placement.Y).ThenBy(tile => tile.Placement.X)];
            var ids = changed.Select(tile => tile.Placement.TileId).ToHashSet();
            return draft with { Tiles = changed, Views = [.. draft.Views.Select(view => Without(view, ids))] };
        }, cancellationToken);

    /// <summary>Changes the views of the user's draft, which starts from the saved dashboard when there is none.</summary>
    /// <param name="dashboardId">The dashboard, which the user can edit.</param>
    /// <param name="change">Gives the new views, in their order, from the present ones; everything about them is already checked.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    public Task ChangeViews(int dashboardId, Func<IReadOnlyList<StoredView>, IEnumerable<StoredView>> change, CancellationToken cancellationToken) =>
        Change(dashboardId, draft => draft with { Views = [.. change(draft.Views)] }, cancellationToken);

    /// <summary>Changes who can open the dashboard in the user's draft, which starts from the saved dashboard when there is none.</summary>
    /// <param name="dashboardId">The dashboard, which the user can edit.</param>
    /// <param name="viewsOnly">Whether only the people of its views can.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    public Task ChangeViewsOnly(int dashboardId, bool viewsOnly, CancellationToken cancellationToken) =>
        Change(dashboardId, draft => draft with { ViewsOnly = viewsOnly }, cancellationToken);

    /// <summary>Makes the user's draft the dashboard everyone sees, and deletes the draft. Does nothing without unsaved changes.</summary>
    /// <param name="dashboardId">The dashboard, which the user can edit.</param>
    /// <param name="replaceOthers">Whether to replace what somebody else saved since the draft began.</param>
    /// <param name="findProblem">Tells why the first draft may not replace the saved dashboard, given second as a draft without changes; null when it may.</param>
    /// <param name="cancellationToken">Cancels the reads and the writes.</param>
    /// <returns>The problem found, and whether somebody else saved the dashboard since; with either it was left as it is.</returns>
    public async Task<(string? Problem, bool IsConflict)> Save(int dashboardId, bool replaceOthers, Func<StoredDraft, StoredDraft, Task<string?>> findProblem,
        CancellationToken cancellationToken)
    {
        var userId = await UserId();
        if (await drafts.Find(dashboardId, userId, cancellationToken) is not { } draft)
        {
            return (null, false);
        }

        // Checks the very draft that is stored below, so a change in another tab can't slip in between.
        var saved = await Begin(dashboardId, cancellationToken);
        if (await findProblem(draft, saved) is { } problem)
        {
            return (problem, false);
        }

        if (!replaceOthers
            && (saved.ViewsOnly != draft.OriginalViewsOnly
                || !saved.Tiles.ToHashSet().SetEquals(draft.Original)
                || JsonSerializer.Serialize(saved.Views) != JsonSerializer.Serialize(draft.OriginalViews)))
        {
            return (null, true);
        }

        // In this order, so a failure in between leaves the changes in the draft instead of losing them.
        await tiles.ReplaceTiles(dashboardId, draft.Tiles, draft.Views, draft.ViewsOnly, cancellationToken);
        await drafts.Remove(dashboardId, userId, cancellationToken);
        return (null, false);
    }

    /// <summary>Drops the user's unsaved changes.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    public async Task Discard(int dashboardId, CancellationToken cancellationToken) => await drafts.Remove(dashboardId, await UserId(), cancellationToken);

    /// <summary>Stores a changed draft, which starts from the saved dashboard when there is none.</summary>
    /// <param name="dashboardId">The dashboard, which the user can edit.</param>
    /// <param name="change">Gives the new draft from the present one.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    private async Task Change(int dashboardId, Func<StoredDraft, StoredDraft> change, CancellationToken cancellationToken)
    {
        var userId = await UserId();
        var draft = await drafts.Find(dashboardId, userId, cancellationToken) ?? await Begin(dashboardId, cancellationToken);
        await drafts.Save(dashboardId, userId, change(draft) with { LastModified = DateTime.Now }, cancellationToken);
    }

    /// <summary>Reads the saved dashboard as a draft without changes.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The draft, not stored.</returns>
    private async Task<StoredDraft> Begin(int dashboardId, CancellationToken cancellationToken)
    {
        var saved = await tiles.List(dashboardId, cancellationToken);
        var views = await tiles.ListViews(dashboardId, cancellationToken);
        var viewsOnly = await tiles.FindDashboard(dashboardId, cancellationToken) is { ViewsOnly: true };
        return new StoredDraft(saved, saved, DateTime.Now) { OriginalViews = views, Views = views, OriginalViewsOnly = viewsOnly, ViewsOnly = viewsOnly };
    }

    /// <summary>Takes tiles that are gone out of a view and closes the rows they leave empty.</summary>
    /// <param name="view">The view.</param>
    /// <param name="tileIds">The IDs of the tiles there are.</param>
    /// <returns>The view with the tiles there are.</returns>
    private static StoredView Without(StoredView view, IReadOnlySet<int> tileIds)
    {
        var gone = view.Places.Where(place => !tileIds.Contains(place.TileId)).ToList();
        return gone.Count == 0 ? view : view with { Places = TileLayoutRules.CloseRows([.. view.Places.Except(gone)], gone) };
    }

    /// <summary>Gives the signed-in user's ID.</summary>
    /// <returns>The ID.</returns>
    /// <exception cref="InvalidOperationException">When nobody is signed in: a draft without an owner would be shared.</exception>
    private async Task<int> UserId() => (await users.Get())?.UserID is > 0 and var id ? id : throw new InvalidOperationException("Nobody is signed in.");
}
