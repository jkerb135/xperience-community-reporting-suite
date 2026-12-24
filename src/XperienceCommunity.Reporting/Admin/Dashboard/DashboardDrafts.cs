using System.Text.Json;

using Kentico.Xperience.Admin.Base.Authentication;

using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// The signed-in user's unsaved changes to dashboards. Everything done in edit mode goes to the user's own draft, which nothing else reads;
/// everyone sees it only once it is saved. Who can see the dashboard and its saved views isn't part of it: that is changed in the dashboard's
/// settings, at once. The user is never taken from the client. Permissions are checked by the callers.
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
        await Find(dashboardId, cancellationToken) is { } draft
            ? (draft.Tiles, draft.LastModified)
            : (await tiles.List(dashboardId, cancellationToken), null);

    /// <summary>Reads a dashboard's views as the user is editing them.</summary>
    /// <param name="dashboardId">The dashboard, which the user can open.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The draft's views, or the saved ones when the user has no unsaved changes; in their order.</returns>
    public async Task<IReadOnlyList<StoredView>> ReadViews(int dashboardId, CancellationToken cancellationToken) =>
        (await Find(dashboardId, cancellationToken))?.Views ?? await tiles.ListViews(dashboardId, cancellationToken);

    /// <summary>Reads a dashboard with its filters as the user is editing them.</summary>
    /// <param name="dashboardId">The dashboard, which the user can open.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The dashboard, with the draft's filters when the user has unsaved changes; null when it is gone.</returns>
    public async Task<StoredDashboard?> FindDashboard(int dashboardId, CancellationToken cancellationToken) =>
        await tiles.FindDashboard(dashboardId, cancellationToken) is not { } saved ? null
            : (await Find(dashboardId, cancellationToken))?.Filters is { } edited ? saved.With(edited)
            : saved;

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

    /// <summary>Changes the filters of the user's draft, which starts from the saved dashboard when there is none.</summary>
    /// <param name="dashboardId">The dashboard, which the user can edit.</param>
    /// <param name="filters">The filters, already checked.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    public Task ChangeFilters(int dashboardId, FilterList filters, CancellationToken cancellationToken) =>
        Change(dashboardId, draft => draft with { Filters = filters }, cancellationToken);

    /// <summary>Makes the user's draft the dashboard everyone sees, and deletes the draft. Does nothing without unsaved changes.</summary>
    /// <param name="dashboardId">The dashboard, which the user can edit.</param>
    /// <param name="replaceOthers">Whether to replace what somebody else saved since the draft began.</param>
    /// <param name="findProblem">Tells why the first draft may not replace the saved dashboard, given second as a draft without changes; null when it may.</param>
    /// <param name="cancellationToken">Cancels the reads and the writes.</param>
    /// <returns>The problem found, and whether somebody else saved the dashboard since; with either it was left as it is.</returns>
    public async Task<(string? Problem, bool IsConflict)> Save(int dashboardId, bool replaceOthers, Func<StoredDraft, StoredDraft, Task<string?>> findProblem,
        CancellationToken cancellationToken)
    {
        if (await Find(dashboardId, cancellationToken) is not { } draft)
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
            && (!saved.Tiles.ToHashSet().SetEquals(draft.Original)
                || JsonSerializer.Serialize(saved.Views) != JsonSerializer.Serialize(draft.OriginalViews)
                || JsonSerializer.Serialize(saved.Filters) != JsonSerializer.Serialize(draft.OriginalFilters)))
        {
            return (null, true);
        }

        // In this order, so a failure in between leaves the changes in the draft instead of losing them.
        await tiles.ReplaceTiles(dashboardId, draft.Tiles, draft.Views, cancellationToken, draft.Filters);
        await Discard(dashboardId, cancellationToken);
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
        var draft = await Find(dashboardId, cancellationToken) ?? await Begin(dashboardId, cancellationToken);
        await drafts.Save(dashboardId, await UserId(), change(draft) with { LastModified = DateTime.Now }, cancellationToken);
    }

    /// <summary>Reads the saved dashboard as a draft without changes.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The draft, not stored.</returns>
    private async Task<StoredDraft> Begin(int dashboardId, CancellationToken cancellationToken)
    {
        var saved = await tiles.List(dashboardId, cancellationToken);
        var views = await tiles.ListViews(dashboardId, cancellationToken);
        var filters = await SavedFilters(dashboardId, cancellationToken);
        return new StoredDraft(saved, saved, DateTime.Now) { OriginalViews = views, Views = views, OriginalFilters = filters, Filters = filters };
    }

    /// <summary>Reads the saved filters.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The filters; null when the dashboard is gone.</returns>
    private async Task<FilterList?> SavedFilters(int dashboardId, CancellationToken cancellationToken) =>
        await tiles.FindDashboard(dashboardId, cancellationToken) is { } dashboard ? new FilterList(dashboard.Filters, dashboard.FiltersByAnyItem) : null;

    /// <summary>Reads the user's draft. Who can see a saved view is what is saved now, which may have changed since the draft began.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The draft; null when the user has no unsaved changes.</returns>
    private async Task<StoredDraft?> Find(int dashboardId, CancellationToken cancellationToken)
    {
        if (await drafts.Find(dashboardId, await UserId(), cancellationToken) is not { } draft)
        {
            return null;
        }

        var saved = (await tiles.ListViews(dashboardId, cancellationToken)).ToDictionary(view => view.Id);
        IReadOnlyList<StoredView> WithSavedAudience(IReadOnlyList<StoredView> views) =>
            [.. views.Select(view => saved.GetValueOrDefault(view.Id) is { } now ? view with { IsRestricted = now.IsRestricted, Roles = now.Roles, Users = now.Users } : view)];

        // A draft of an earlier version has no filters, so nothing about them was changed.
        var filters = draft.Filters is null ? await SavedFilters(dashboardId, cancellationToken) : null;
        return draft with
        {
            OriginalViews = WithSavedAudience(draft.OriginalViews),
            Views = WithSavedAudience(draft.Views),
            OriginalFilters = draft.OriginalFilters ?? filters,
            Filters = draft.Filters ?? filters,
        };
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
