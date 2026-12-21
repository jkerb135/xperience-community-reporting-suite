using CMS.Membership;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// The dashboard page's changes to views, which go to the signed-in user's draft until it is saved. Whether the user may make them is
/// checked here, so a direct call can't do what the page wouldn't.
/// </summary>
/// <param name="drafts">Keeps the unsaved changes.</param>
/// <param name="dashboards">Reads the dashboard.</param>
/// <param name="audience">Lists the people and roles a view can be for.</param>
internal sealed class ViewCommands(DashboardDrafts drafts, ITileStore dashboards, IDashboardAudience audience)
{
    /// <summary>Refuses a change to a view that is gone.</summary>
    internal const string MissingMessage = "This view no longer exists. Reload the page to see the current views.";

    /// <summary>Refuses choosing people without the Manage access permission.</summary>
    internal const string NotAllowedMessage = "You don't have permission to choose who can open this dashboard or who a view is for.";

    /// <summary>
    /// Adds a view or changes one. The tiles of a new view are packed without gaps in the dashboard's reading order. A tile added to a
    /// view later goes to the first free spot that fits it, and rows that removed tiles leave empty close.
    /// </summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="canManageAccess">Whether the user may choose people.</param>
    /// <param name="request">What the client sent; whatever is null in it stays as it is.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <returns>The view's ID, or why it was refused.</returns>
    public async Task<(int ViewId, string? Problem)> Save(int dashboardId, bool canUpdate, bool canManageAccess, SaveViewArguments request, CancellationToken cancellationToken)
    {
        if (!canUpdate)
        {
            return (0, DashboardCommands.NoUpdateMessage);
        }

        if (!canManageAccess && (request.RoleIds is not null || request.UserIds is not null))
        {
            return (0, NotAllowedMessage);
        }

        var views = await drafts.ReadViews(dashboardId, cancellationToken);
        var existing = views.FirstOrDefault(view => view.Id == request.ViewId);
        if (request.ViewId != 0 && existing is null)
        {
            return (0, MissingMessage);
        }

        var name = (request.Name ?? existing?.Name ?? string.Empty).Trim();
        if (name.Length is 0 or > ViewInfo.NameMaxLength)
        {
            return (0, $"Enter a name of at most {ViewInfo.NameMaxLength} characters.");
        }

        if (views.Any(view => view != existing && string.Equals(view.Name, name, StringComparison.CurrentCultureIgnoreCase)))
        {
            return (0, $"There is already a view named “{name}”.");
        }

        var (tiles, _) = await drafts.Read(dashboardId, cancellationToken);
        var places = existing?.Places ?? [];
        if (request.TileIds is { } wanted)
        {
            if (wanted.Except(tiles.Select(tile => tile.Placement.TileId)).Any())
            {
                return (0, DashboardCommands.NotOnDashboardMessage);
            }

            var kept = places.Where(place => wanted.Contains(place.TileId)).ToList();
            var closed = TileLayoutRules.CloseRows(kept, places.Except(kept));
            var added = tiles.Select(tile => tile.Placement).Where(place => wanted.Contains(place.TileId) && !kept.Exists(old => old.TileId == place.TileId));
            places = closed.Count == 0 ? TileLayoutRules.Pack(added) : added.Aggregate(closed, (all, tile) =>
            {
                var (x, y) = TileLayoutRules.Place(all, tile.Width, tile.Height);
                return [.. all, tile with { X = x, Y = y }];
            });
        }

        if (places.Count == 0)
        {
            return (0, "Choose at least one tile.");
        }

        // Below every ID in use: a negative one can't be the ID of a saved view, and saving gives the view a real one.
        var changed = new StoredView(existing?.Id ?? (views.Select(view => view.Id).Append(0).Min() - 1), name, places,
            request.RoleIds is null ? existing?.Roles ?? [] : [.. request.RoleIds.Intersect((await audience.ListRoles(cancellationToken)).Select(role => role.Id))],
            request.UserIds is null ? existing?.Users ?? [] : [.. request.UserIds.Intersect((await audience.ListUsers(cancellationToken)).Select(user => user.Id))]);
        await drafts.ChangeViews(dashboardId, all =>
        {
            var others = all.ToList();
            var index = others.FindIndex(view => view.Id == changed.Id);
            others.RemoveAll(view => view.Id == changed.Id);
            others.Insert(Math.Clamp(request.Position ?? (index < 0 ? others.Count : index), 0, others.Count), changed);
            return others;
        }, cancellationToken);
        return (changed.Id, null);
    }

    /// <summary>Deletes a view. Its people see the dashboard as everyone else does once this is saved.</summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="canManageAccess">Whether the user may choose people; needed because deleting a view gives its people the whole dashboard.</param>
    /// <param name="viewId">The view's ID, from the client.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <returns>Why it was refused; null when it was deleted.</returns>
    public async Task<string?> Remove(int dashboardId, bool canUpdate, bool canManageAccess, int viewId, CancellationToken cancellationToken)
    {
        if (!canUpdate)
        {
            return DashboardCommands.NoUpdateMessage;
        }

        if ((await drafts.ReadViews(dashboardId, cancellationToken)).FirstOrDefault(view => view.Id == viewId) is not { } removed)
        {
            return MissingMessage;
        }

        if (!canManageAccess && removed.Roles.Count + removed.Users.Count > 0)
        {
            return NotAllowedMessage;
        }

        await drafts.ChangeViews(dashboardId, all => all.Where(view => view.Id != viewId), cancellationToken);
        return null;
    }

    /// <summary>Chooses who can open the dashboard.</summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="canManageAccess">Whether the user may choose people.</param>
    /// <param name="viewsOnly">Whether only the people of its views can, besides administrators; otherwise everyone with access to its workspace.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <returns>Why it was refused; null when it was changed.</returns>
    public async Task<string?> SetViewsOnly(int dashboardId, bool canUpdate, bool canManageAccess, bool viewsOnly, CancellationToken cancellationToken)
    {
        if (!canUpdate)
        {
            return DashboardCommands.NoUpdateMessage;
        }

        if (!canManageAccess)
        {
            return NotAllowedMessage;
        }

        await drafts.ChangeViewsOnly(dashboardId, viewsOnly, cancellationToken);
        return null;
    }

    /// <summary>
    /// Lists whom a view can be for: every role, and the users who can open the dashboard but not edit it. On a dashboard only for the
    /// people of its views, the users are everyone who can open the application, editors included, except administrators.
    /// </summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="canManageAccess">Whether the user may choose people; without it nobody is named.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The roles and users by name.</returns>
    public async Task<ViewPeople> ListPeople(int dashboardId, bool canManageAccess, CancellationToken cancellationToken)
    {
        if (!canManageAccess || await dashboards.FindDashboard(dashboardId, cancellationToken) is not { } dashboard)
        {
            return new ViewPeople([], []);
        }

        var viewsOnly = await drafts.ReadViewsOnly(dashboardId, cancellationToken);
        var users = new List<ViewPerson>();
        foreach (var user in await audience.ListUsers(cancellationToken))
        {
            var isOffered = viewsOnly
                ? !user.IsAdministrator && audience.HasPermission(user.Id, SystemPermissions.VIEW)
                : !audience.HasPermission(user.Id, SystemPermissions.UPDATE)
                    && await DashboardAccess.CanOpen(audience, dashboards, user.Id, dashboard with { ViewsOnly = false }, cancellationToken);
            if (isOffered)
            {
                users.Add(new ViewPerson(user.Id, user.Name));
            }
        }

        return new ViewPeople(
            [.. (await audience.ListRoles(cancellationToken)).OrderBy(role => role.Name, StringComparer.CurrentCultureIgnoreCase)],
            [.. users.OrderBy(user => user.Name, StringComparer.CurrentCultureIgnoreCase)]);
    }
}
