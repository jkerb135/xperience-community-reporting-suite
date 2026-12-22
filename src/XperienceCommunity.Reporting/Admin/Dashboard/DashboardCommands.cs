using System.Text.Json;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// The dashboard page's changes to tiles, which go to the signed-in user's draft until it is saved. Each checks, on the server, that the user may edit the dashboard and that the tile belongs to
/// the dashboard in the page's URL, so a direct call can't change what the page wouldn't let the user change.
/// </summary>
/// <param name="drafts">Keeps the unsaved changes.</param>
/// <param name="access">Tells whether the user would still see the dashboard.</param>
/// <param name="visibility">Tells which tiles the user may publish.</param>
/// <param name="layoutRules">Checks a whole layout.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="options">The ready-made tiles.</param>
/// <param name="choices">Tells which filter values the user may choose.</param>
internal sealed class DashboardCommands(
    DashboardDrafts drafts,
    DashboardAccess access,
    TileVisibility visibility,
    TileLayoutRules layoutRules,
    ReportRegistry registry,
    CustomerDataPlatformDetector customerDataPlatform,
    IOptions<ReportingOptions> options,
    FilterChoices choices)
{
    /// <summary>Refuses a change from a user without the Update permission.</summary>
    internal const string NoUpdateMessage = "You don't have permission to edit this dashboard.";

    /// <summary>Refuses a change to a tile that isn't on the dashboard of the page's URL, without saying whether it exists.</summary>
    internal const string NotOnDashboardMessage = "This tile isn't on this dashboard.";

    /// <summary>Refuses adding a data source or widget the user may not use.</summary>
    internal const string NotUsableMessage = "This data source or widget can't be added.";

    /// <summary>Refuses adding a tile at a place outside the grid, too small for it, or taken by another tile.</summary>
    internal const string PlaceNotFreeMessage = "The tile can't go there: that space isn't free anymore. Reload the page to see the current layout, or use the Add tile button.";

    /// <summary>Refuses editing a tile whose data source or widget is gone, unavailable in this contact model, or not permitted to the user.</summary>
    internal const string NotEditableMessage = "You can't edit this tile's data source or widget.";

    /// <summary>Refuses a layout based on places or tiles the user has changed since in another tab.</summary>
    internal const string StaleLayoutMessage =
        "You changed this dashboard in another tab, so your last move was dropped. The current layout is shown now.";

    /// <summary>Refuses to save over a dashboard somebody else saved since the user began to change it.</summary>
    internal const string ConflictMessage = "Someone else saved this dashboard after you started changing it.";

    /// <summary>Refuses to save a draft after which the user couldn't edit the dashboard anymore.</summary>
    internal const string LockedOutMessage =
        "You aren't among the roles and users who can see the whole dashboard, so you couldn't edit it anymore. Add yourself first.";

    /// <summary>Refuses to save a draft that would change who can see the dashboard or a view, from a user who may not choose that.</summary>
    internal const string PeopleChangedMessage =
        "Who can see this dashboard or its views was changed since you started, and you don't have permission to choose that. Select Cancel to go on from the saved dashboard.";

    /// <summary>
    /// Replaces the layout of a dashboard after checking all of it. A layout with any problem is refused whole, and so is one based on a
    /// layout that is no longer the draft's, which would undo a change made in another tab.
    /// </summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="previous">The place of every tile of the dashboard or view before the change, as the client last knew it.</param>
    /// <param name="layout">Every tile's place.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <param name="viewId">The view whose layout it is; 0 for the whole dashboard.</param>
    /// <returns>Why the layout was refused; null when it was saved.</returns>
    public async Task<string?> SaveLayout(int dashboardId, bool canUpdate, IReadOnlyList<TilePlacement> previous, IReadOnlyList<TilePlacement> layout,
        CancellationToken cancellationToken, int viewId = 0)
    {
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(layout);
        if (!canUpdate)
        {
            return NoUpdateMessage;
        }

        var (all, _) = await drafts.Read(dashboardId, cancellationToken);
        var view = viewId == 0 ? null : (await drafts.ReadViews(dashboardId, cancellationToken)).FirstOrDefault(view => view.Id == viewId);
        if (viewId != 0 && view is null)
        {
            return ViewCommands.MissingMessage;
        }

        var current = StoredView.Arrange(all, view);
        if (!current.Select(tile => tile.Placement).ToHashSet().SetEquals(previous))
        {
            return StaleLayoutMessage;
        }

        if (layoutRules.FindProblem(layout, current.ToDictionary(tile => tile.Placement.TileId, tile => tile.ComponentIdentifier)) is { } problem)
        {
            return problem;
        }

        if (view is not null)
        {
            await drafts.ChangeViews(dashboardId, views => views.Select(other => other.Id == viewId ? other with { Places = layout } : other), cancellationToken);
            return null;
        }

        var places = layout.ToDictionary(place => place.TileId);
        await drafts.Change(dashboardId, all => all.Select(tile => tile with { Placement = places[tile.Placement.TileId] }), cancellationToken);
        return null;
    }

    /// <summary>Saves the user's changes, so everyone sees them.</summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="replaceOthers">Whether to replace what somebody else saved since the changes began.</param>
    /// <param name="canManageAccess">Whether the user may choose who can see the dashboard and its views; without it a save that would change that is refused.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the user may view the data of a workspace.</param>
    /// <param name="cancellationToken">Cancels the reads and the writes.</param>
    /// <returns>Why nothing was saved, null when it was, and whether that is because somebody else saved the dashboard.</returns>
    public async Task<(string? Problem, bool IsConflict)> SaveDraft(int dashboardId, bool canUpdate, bool replaceOthers, bool canManageAccess,
        Func<string, Task<bool>> hasPermission, Func<ReportWorkspace, Task<bool>> canView, CancellationToken cancellationToken)
    {
        if (!canUpdate)
        {
            return (NoUpdateMessage, false);
        }

        var (problem, isConflict) = await drafts.Save(dashboardId, replaceOthers,
            (draft, saved) => FindAccessProblem(dashboardId, draft, saved, canManageAccess, hasPermission, canView, cancellationToken), cancellationToken);
        return (isConflict ? ConflictMessage : problem, isConflict);
    }

    /// <summary>
    /// Tells whether a draft would give people access the user may not give. Whoever sees the dashboard or a view sees its tiles, so a tile
    /// that is new, new to a view, or shows other data must be one whose data the user may see on their own.
    /// </summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="draft">The draft.</param>
    /// <param name="saved">The saved dashboard.</param>
    /// <param name="canManageAccess">Whether the user may choose who can see the dashboard and its views.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the user may view the data of a workspace.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>Why it can't be saved; null when it can.</returns>
    private async Task<string?> FindAccessProblem(int dashboardId, StoredDraft draft, StoredDraft saved, bool canManageAccess,
        Func<string, Task<bool>> hasPermission, Func<ReportWorkspace, Task<bool>> canView, CancellationToken cancellationToken)
    {
        // What only administrators can see gives nobody anything, so an editor may add a view and leave choosing its people to someone else.
        static string Audiences(StoredDraft state) => JsonSerializer.Serialize(state.Views
            .OrderBy(view => view.Id)
            .Select(view => (view.Id, view.Audience))
            .Prepend((Id: 0, state.Audience))
            .Where(sheet => sheet.Audience.HasPeople)
            .Select(sheet => new { sheet.Id, sheet.Audience }));

        if (!canManageAccess && Audiences(draft) != Audiences(saved))
        {
            return PeopleChangedMessage;
        }

        if (!await access.WouldSeeWhole(dashboardId, draft.Audience, cancellationToken))
        {
            return LockedOutMessage;
        }

        // What is published already stays so, so an editor without the access to such a tile's data can still arrange and save the rest.
        bool IsPublished(StoredTile tile) =>
            saved.Tiles.Any(old => old.Placement.TileId == tile.Placement.TileId && old.HasSameData(tile))
            && draft.Views.Where(view => view.Shows(tile.Placement.TileId))
                .All(view => saved.Views.Any(old => old.Id == view.Id && old.Shows(tile.Placement.TileId)));
        var refused = await visibility.FindNotPublishable([.. draft.Tiles.Where(tile => !IsPublished(tile))], hasPermission, canView, cancellationToken);
        return refused.Count == 0
            ? null
            : $"You can only add or change tiles whose data you can see yourself. Take these out, or undo your changes to them: {string.Join(", ", refused.Select(tile => tile.Title))}.";
    }

    /// <summary>
    /// Lists what a user may add: the data sources and widgets that are included on the site, work with the site's contact model and whose permission the user has, and
    /// the ready-made tiles of them.
    /// </summary>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <returns>The ready-made tiles in their own order, then the widgets and the data sources, each by name.</returns>
    public async Task<IReadOnlyList<PickerItem>> ListAddable(Func<string, Task<bool>> hasPermission)
    {
        bool withCustomerDataPlatform = customerDataPlatform.IsEnabled;
        var usable = (await registry.ListUsable(withCustomerDataPlatform, hasPermission)).Where(component => options.Value.IsIncluded(component.Identifier)).ToList();
        return
        [
            .. options.Value.ReadyMadeTiles
                .Select(tile => (Tile: tile, Component: registry.FindComponent(tile.ComponentIdentifier)!))
                .Where(offer => usable.Contains(offer.Component))
                .Select(offer => new PickerItem(offer.Tile.Identifier, offer.Tile.TitleFor(withCustomerDataPlatform), offer.Tile.Description,
                    offer.Tile.IconName ?? offer.Component.IconName, offer.Tile.Group, false, offer.Tile.Width ?? offer.Component.DefaultWidth,
                    offer.Tile.Height ?? offer.Component.DefaultHeight, offer.Component.MinWidth, offer.Component.MinHeight)),
            .. usable
                .Select(component => new PickerItem(component.Identifier, component.DisplayNameFor(withCustomerDataPlatform), component.Description,
                    component.IconName, null, component.Kind == ReportComponentKind.Widget,
                    component.DefaultWidth, component.DefaultHeight, component.MinWidth, component.MinHeight))
                .OrderByDescending(item => item.IsWidget)
                .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase),
        ];
    }

    /// <summary>
    /// Adds a tile at the given place, or else at the first free spot in its default size. A tile of a data source or widget is titled with its
    /// name and has no view or settings yet, so it asks to be configured; a ready-made tile brings its own, which the client never sends.
    /// </summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="identifier">The identifier of the data source or widget, or of the ready-made tile.</param>
    /// <param name="place">The place the user picked, from the client; null for the first free spot.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <param name="readyMade">Whether the identifier names a ready-made tile.</param>
    /// <returns>The new tile, or why it was refused.</returns>
    public async Task<(StoredTile? Tile, string? Problem)> AddTile(int dashboardId, bool canUpdate, string? identifier,
        TilePlacement? place, Func<string, Task<bool>> hasPermission, CancellationToken cancellationToken, bool readyMade = false)
    {
        ArgumentNullException.ThrowIfNull(hasPermission);
        if (!canUpdate)
        {
            return (null, NoUpdateMessage);
        }

        // Only what the picker would offer this user: registered, included, working with the site's contact model, and permitted.
        bool withCustomerDataPlatform = customerDataPlatform.IsEnabled;
        var template = readyMade
            ? options.Value.ReadyMadeTiles.FirstOrDefault(tile => string.Equals(tile.Identifier, identifier, StringComparison.OrdinalIgnoreCase))
            : null;
        string? componentIdentifier = readyMade ? template?.ComponentIdentifier : identifier;
        if (string.IsNullOrEmpty(componentIdentifier) || registry.FindComponent(componentIdentifier) is not { } component
            || !options.Value.IsIncluded(component.Identifier)
            || !await component.IsUsable(withCustomerDataPlatform, hasPermission))
        {
            return (null, NotUsableMessage);
        }

        TilePlacement[] existing = [.. (await drafts.Read(dashboardId, cancellationToken)).Tiles.Select(tile => tile.Placement)];
        TilePlacement placement;
        if (place is { } wanted)
        {
            if (!TileLayoutRules.Fits(existing, wanted, component))
            {
                return (null, PlaceNotFreeMessage);
            }

            placement = wanted;
        }
        else
        {
            var (width, height) = (template?.Width ?? component.DefaultWidth, template?.Height ?? component.DefaultHeight);
            var (x, y) = TileLayoutRules.Place(existing, width, height);
            placement = new TilePlacement(0, x, y, width, height);
        }

        string title = template?.TitleFor(withCustomerDataPlatform) ?? component.DisplayNameFor(withCustomerDataPlatform);
        var definition = new TileDefinition(component.Identifier, title.Length > TileInfo.TitleMaxLength ? title[..TileInfo.TitleMaxLength] : title,
            placement.X, placement.Y, placement.Width, placement.Height)
        {
            Description = template?.Description,
            View = template?.View,
            Properties = template?.Properties,
        };

        // Below every ID in use: a negative one can't be the ID of a saved tile, and saving gives the tile a real one.
        placement = placement with { TileId = existing.Select(other => other.TileId).Append(0).Min() - 1 };
        var tile = DashboardProvisioner.ToStored(definition, registry) with { DashboardId = dashboardId, Placement = placement, LastModified = DateTime.Now };
        await drafts.Change(dashboardId, all => all.Append(tile), cancellationToken);
        return (tile, null);
    }

    /// <summary>Removes a tile of the dashboard.</summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="tileId">The tile's ID, from the client.</param>
    /// <param name="cancellationToken">Cancels the read and the write.</param>
    /// <returns>Why it was refused; null when it was removed.</returns>
    public async Task<string?> RemoveTile(int dashboardId, bool canUpdate, int tileId, CancellationToken cancellationToken)
    {
        if (!canUpdate)
        {
            return NoUpdateMessage;
        }

        if (await Find(dashboardId, tileId, cancellationToken) is null)
        {
            return NotOnDashboardMessage;
        }

        await drafts.Change(dashboardId, all => all.Where(tile => tile.Placement.TileId != tileId), cancellationToken);
        return null;
    }

    /// <summary>
    /// Finds a tile whose properties the user may edit: the user may edit the dashboard, the tile is on it, its data source or widget is
    /// still registered, works with the site's contact model, and the user has its permission.
    /// </summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="tileId">The tile's ID, from the URL.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The tile and its data source or widget, or why the tile can't be edited.</returns>
    public async Task<(StoredTile? Tile, ReportComponentRegistration? Component, string? Problem)> FindEditable(int dashboardId, bool canUpdate, int tileId,
        Func<string, Task<bool>> hasPermission, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(hasPermission);
        if (!canUpdate)
        {
            return (null, null, NoUpdateMessage);
        }

        var tile = await Find(dashboardId, tileId, cancellationToken);
        if (tile is null)
        {
            return (null, null, NotOnDashboardMessage);
        }

        // The same rule as the picker and the tile load: what the user can't see, the user can't configure.
        return registry.FindComponent(tile.ComponentIdentifier) is { } component && component.Kind == tile.Kind
            && await component.IsUsable(customerDataPlatform.IsEnabled, hasPermission)
            ? (tile, component, null)
            : (null, null, NotEditableMessage);
    }

    /// <summary>Stores a tile's title, description, view and settings, already checked by the properties form, and its filter rules, checked here.</summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="tileId">The tile's ID, from the URL.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <param name="title">The title.</param>
    /// <param name="description">The text under the title; null or blank for none.</param>
    /// <param name="view">The view JSON; null for a widget.</param>
    /// <param name="properties">The settings or properties JSON; null when it has none.</param>
    /// <param name="cancellationToken">Cancels the read and the write.</param>
    /// <param name="filters">The rules for the filters the data source or widget declares, and the user who sets them; null leaves the tile's rules as they are.</param>
    /// <returns>Why it was refused; null when it was saved.</returns>
    public async Task<string?> SaveProperties(int dashboardId, bool canUpdate, int tileId, Func<string, Task<bool>> hasPermission, string title,
        string? description, string? view, string? properties, CancellationToken cancellationToken, TileFilterChange? filters = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        var (edited, component, problem) = await FindEditable(dashboardId, canUpdate, tileId, hasPermission, cancellationToken);
        if (edited is null || component is null)
        {
            return problem;
        }

        // A rule for a filter that is no longer registered stays, so the tile doesn't change when the filter comes back.
        var rules = FilterRules.Read(edited.Filters).Where(rule => filters is null || !component.Filters.Any(filter => string.Equals(filter.Identifier, rule.Key, StringComparison.OrdinalIgnoreCase)))
            .ToDictionary();
        foreach (var (identifier, rule) in filters?.Rules ?? new Dictionary<string, TileFilterRule>())
        {
            if (component.Filters.FirstOrDefault(filter => string.Equals(filter.Identifier, identifier, StringComparison.OrdinalIgnoreCase)) is not { } filter)
            {
                return "One of the filters no longer exists. Close this panel and try again.";
            }

            if (rule.Mode == TileFilterMode.Fixed)
            {
                if (rule.Values.Count == 0)
                {
                    return $"Choose at least one value for the filter “{filter.DisplayName}”, or let the tile follow the dashboard.";
                }

                if (!await choices.CanStore(filter, rule.Values, edited.FindFilter(identifier)?.Values, filters!.Person, cancellationToken))
                {
                    return $"A chosen value of the filter “{filter.DisplayName}” no longer exists. Choose again.";
                }
            }

            rules[filter.Identifier] = rule;
        }

        await drafts.Change(dashboardId, all => all.Select(tile => tile.Placement.TileId != tileId ? tile : tile with
        {
            Title = title.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            View = view,
            Properties = properties,
            Filters = FilterRules.Write(rules),
            LastModified = DateTime.Now,
        }), cancellationToken);
        return null;
    }

    /// <summary>Finds a tile as the user is editing it.</summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="tileId">The tile's ID, from the client.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The tile; null when it isn't on the dashboard, or was removed in the user's draft.</returns>
    public async Task<StoredTile?> Find(int dashboardId, int tileId, CancellationToken cancellationToken) =>
        (await drafts.Read(dashboardId, cancellationToken)).Tiles.FirstOrDefault(tile => tile.Placement.TileId == tileId);
}

/// <summary>New filter rules of a tile.</summary>
/// <param name="Rules">The rules by filter identifier; a filter the tile follows has none.</param>
/// <param name="Person">The user who sets them. A value they can't choose is refused, unless the tile already has it for that filter.</param>
internal sealed record TileFilterChange(IReadOnlyDictionary<string, TileFilterRule> Rules, ReportFilterContext Person);
