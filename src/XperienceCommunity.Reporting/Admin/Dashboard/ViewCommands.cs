using CMS.Membership;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// The dashboard page's changes to views, which go to the signed-in user's draft until it is saved. Whether the user may make them is
/// checked here, so a direct call can't do what the page wouldn't.
/// </summary>
/// <param name="drafts">Keeps the unsaved changes.</param>
/// <param name="dashboards">Reads the dashboard.</param>
/// <param name="audience">Lists the people and roles a view can be for.</param>
/// <param name="registry">The registered filters.</param>
/// <param name="choices">Reads the values the user may choose in a filter.</param>
internal sealed class ViewCommands(DashboardDrafts drafts, ITileStore dashboards, IDashboardAudience audience, ReportRegistry registry, FilterChoices choices)
{
    /// <summary>Refuses a change to a view that is gone.</summary>
    internal const string MissingMessage = "This view no longer exists. Reload the page to see the current views.";

    /// <summary>Refuses choosing who can see something without the Manage access permission.</summary>
    internal const string NotAllowedMessage = "You don't have permission to choose who can see this dashboard or its views.";

    /// <summary>
    /// Adds a view or changes one. The tiles of a new view are packed without gaps in the dashboard's reading order. A tile added to a
    /// view later goes to the first free spot that fits it, and rows that removed tiles leave empty close.
    /// </summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="canManageAccess">Whether the user may choose people.</param>
    /// <param name="request">What the client sent; whatever is null in it stays as it is.</param>
    /// <param name="person">The user, whose filter choices the view's rules can have.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <returns>The view's ID, or why it was refused.</returns>
    public async Task<(int ViewId, string? Problem)> Save(int dashboardId, bool canUpdate, bool canManageAccess, SaveViewArguments request, ReportFilterContext person,
        CancellationToken cancellationToken)
    {
        if (!canUpdate)
        {
            return (0, DashboardCommands.NoUpdateMessage);
        }

        if (!canManageAccess && (request.IsRestricted is not null || request.RoleIds is not null || request.UserIds is not null))
        {
            return (0, NotAllowedMessage);
        }

        var views = await drafts.ReadViews(dashboardId, cancellationToken);
        var existing = views.FirstOrDefault(view => view.Id == request.ViewId);
        if (request.ViewId != 0 && existing is null)
        {
            return (0, MissingMessage);
        }

        string name = (request.Name ?? existing?.Name ?? string.Empty).Trim();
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

        var (filters, filterProblem) = await ReadFilters(request.Filters, existing, person, cancellationToken);
        if (filterProblem is not null)
        {
            return (0, filterProblem);
        }

        // A new view is for everyone unless its author may not choose that; then it stays closed until someone who may opens it.
        var before = existing?.Audience ?? (canManageAccess ? SheetAudience.Everyone : new SheetAudience(true, [], []));
        var (isRestricted, roles, users) = await Choose(before, request.IsRestricted, request.RoleIds, request.UserIds, cancellationToken);

        // Below every ID in use: a negative one can't be the ID of a saved view, and saving gives the view a real one.
        var changed = new StoredView(existing?.Id ?? (views.Select(view => view.Id).Append(0).Min() - 1), name, places, roles, users, isRestricted) { Filters = filters };
        await drafts.ChangeViews(dashboardId, all =>
        {
            var others = all.ToList();
            int index = others.FindIndex(view => view.Id == changed.Id);
            others.RemoveAll(view => view.Id == changed.Id);
            others.Insert(Math.Clamp(request.Position ?? (index < 0 ? others.Count : index), 0, others.Count), changed);
            return others;
        }, cancellationToken);
        return (changed.Id, null);
    }

    /// <summary>Checks the filter rules the client sent.</summary>
    /// <param name="wanted">The rules; null keeps those of the view.</param>
    /// <param name="existing">The view as it is; null for a new one.</param>
    /// <param name="person">The user. A value they can't choose is refused, unless the view already has it for that filter.</param>
    /// <param name="cancellationToken">Cancels reading the filters' options.</param>
    /// <returns>The rules by filter identifier, or why they were refused.</returns>
    private async Task<(IReadOnlyDictionary<string, ViewFilterRule> Rules, string? Problem)> ReadFilters(Dictionary<string, ViewFilterArguments>? wanted, StoredView? existing,
        ReportFilterContext person, CancellationToken cancellationToken)
    {
        var rules = new SortedDictionary<string, ViewFilterRule>(StringComparer.OrdinalIgnoreCase);
        if (wanted is null)
        {
            return (existing?.Filters ?? rules, null);
        }

        foreach (var (identifier, rule) in wanted)
        {
            if (registry.Filters.FirstOrDefault(filter => string.Equals(filter.Identifier, identifier, StringComparison.OrdinalIgnoreCase)) is not { } filter)
            {
                // Kept, so the view isn't silently opened when the filter is registered again.
                if (existing?.FindFilter(identifier) is { } kept)
                {
                    rules[identifier] = kept;
                    continue;
                }

                return (rules, "One of the filters no longer exists. Close this panel and try again.");
            }

            var values = FilterChoices.InOrder(rule.Values ?? []);
            if (values.Count == 0)
            {
                return (rules, $"Choose at least one value for the filter “{filter.DisplayName}”, or leave it open.");
            }

            var options = (await choices.List(filter, person, cancellationToken)).Select(option => option.Value);
            if (values.Except(options.Concat(existing?.FindFilter(identifier)?.Values ?? []), StringComparer.Ordinal).Any())
            {
                return (rules, $"A chosen value of the filter “{filter.DisplayName}” no longer exists. Choose again.");
            }

            rules[filter.Identifier] = new ViewFilterRule(rule.IsLocked ? ViewFilterMode.Locked : ViewFilterMode.Preset, values);
        }

        return (rules, null);
    }

    /// <summary>Deletes a view. Once this is saved, its people see only what else they can see of the dashboard.</summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="canManageAccess">Whether the user may choose people; needed to delete a view that anyone but administrators can see.</param>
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

        if (!canManageAccess && removed.Audience.HasPeople)
        {
            return NotAllowedMessage;
        }

        await drafts.ChangeViews(dashboardId, all => all.Where(view => view.Id != viewId), cancellationToken);
        return null;
    }

    /// <summary>Chooses who can see the whole dashboard.</summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="canManageAccess">Whether the user may choose people.</param>
    /// <param name="request">What the client sent.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <returns>Why it was refused; null when it was changed.</returns>
    public async Task<string?> SaveAudience(int dashboardId, bool canUpdate, bool canManageAccess, AudienceArguments request, CancellationToken cancellationToken)
    {
        if (!canUpdate)
        {
            return DashboardCommands.NoUpdateMessage;
        }

        if (!canManageAccess)
        {
            return NotAllowedMessage;
        }

        var before = await drafts.ReadAudience(dashboardId, cancellationToken);
        await drafts.ChangeAudience(dashboardId, await Choose(before, request.IsRestricted, request.RoleIds, request.UserIds, cancellationToken), cancellationToken);
        return null;
    }

    /// <summary>Lists who can be chosen: every role, and everyone who can open the application except administrators, who see every dashboard anyway.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="canManageAccess">Whether the user may choose people; without it nobody is named.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The roles and users by name.</returns>
    public async Task<ViewPeople> ListPeople(int dashboardId, bool canManageAccess, CancellationToken cancellationToken)
    {
        if (!canManageAccess || await dashboards.FindDashboard(dashboardId, cancellationToken) is null)
        {
            return new ViewPeople([], []);
        }

        var users = (await audience.ListUsers(cancellationToken))
            .Where(user => !user.IsAdministrator && audience.HasPermission(user.Id, SystemPermissions.VIEW))
            .Select(user => new ViewPerson(user.Id, user.Name));
        return new ViewPeople(
            [.. (await audience.ListRoles(cancellationToken)).OrderBy(role => role.Name, StringComparer.CurrentCultureIgnoreCase)],
            [.. users.OrderBy(user => user.Name, StringComparer.CurrentCultureIgnoreCase)]);
    }

    /// <summary>Works out an audience from what the client sent. Roles and users that no longer exist are left out.</summary>
    /// <param name="before">The audience so far.</param>
    /// <param name="isRestricted">Whether only the roles and users can see it; null keeps it, but naming someone restricts it.</param>
    /// <param name="roleIds">The roles; null keeps them.</param>
    /// <param name="userIds">The users; null keeps them.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The audience; without roles and users when it isn't restricted.</returns>
    private async Task<SheetAudience> Choose(SheetAudience before, bool? isRestricted, List<int>? roleIds, List<int>? userIds, CancellationToken cancellationToken) =>
        isRestricted ?? (before.IsRestricted || roleIds is not null || userIds is not null)
            ? new SheetAudience(true,
                roleIds is null ? before.Roles : [.. roleIds.Intersect((await audience.ListRoles(cancellationToken)).Select(role => role.Id))],
                userIds is null ? before.Users : [.. userIds.Intersect((await audience.ListUsers(cancellationToken)).Select(user => user.Id))])
            : SheetAudience.Everyone;
}
