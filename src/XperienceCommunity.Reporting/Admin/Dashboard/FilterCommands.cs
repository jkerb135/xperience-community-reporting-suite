using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// The dashboard page's changes to the list of filters, which go to the signed-in user's draft until it is saved. Whether the user may make them is
/// checked here, so a direct call can't do what the page wouldn't.
/// </summary>
/// <param name="drafts">Keeps the unsaved changes.</param>
/// <param name="registry">The registered data sources, widgets and filters.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="customerDataPlatform">Tells which data sources work on this site.</param>
/// <param name="options">Tells which data sources are included on this site.</param>
internal sealed class FilterCommands(DashboardDrafts drafts, ReportRegistry registry, TileFilters tileFilters, CustomerDataPlatformDetector customerDataPlatform,
    IOptions<ReportingOptions> options)
{
    /// <summary>Lists the filters the dashboard has and those it can have, as the user is editing it.</summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The filters, those that tiles use first and then by name; nothing for someone who may not edit the dashboard.</returns>
    public async Task<ManagedFilterList> List(int dashboardId, bool canUpdate, Func<string, Task<bool>> hasPermission, CancellationToken cancellationToken)
    {
        if (!canUpdate || await drafts.FindDashboard(dashboardId, cancellationToken) is not { } dashboard)
        {
            return new ManagedFilterList([], [], false, 0);
        }

        var (tiles, _) = await drafts.Read(dashboardId, cancellationToken);
        var known = await Selectable(dashboard, tiles, hasPermission);
        var gone = dashboard.Filters.Where(filter => known.All(item => !Same(item.Identifier, filter)))
            .Select(filter => new ManagedFilter(filter, ReportingText.Get("filters.removed", filter), []));
        ManagedFilter[] all = [.. known.OrderByDescending(filter => filter.UsedBy.Count > 0).ThenBy(filter => filter.DisplayName, StringComparer.CurrentCultureIgnoreCase), .. gone];

        // The browser compares identifiers letter by letter, and a stored one may differ in case from the registered one.
        return new ManagedFilterList(all, [.. dashboard.Filters.Select(filter => all.First(item => Same(item.Identifier, filter)).Identifier).Distinct()],
            dashboard.FiltersByAnyItem, tiles.Count);
    }

    /// <summary>Changes the filters of the user's draft.</summary>
    /// <param name="dashboardId">The dashboard in the page's URL.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="filters">The identifiers of the filters, in their order, from the client.</param>
    /// <param name="byAnyItem">Whether selecting any chart item filters the dashboard.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <returns>Why it was refused; null when the draft has the filters.</returns>
    public async Task<string?> Save(int dashboardId, bool canUpdate, IReadOnlyList<string> filters, bool byAnyItem, Func<string, Task<bool>> hasPermission,
        CancellationToken cancellationToken)
    {
        if (!canUpdate)
        {
            return DashboardCommands.NoUpdateMessage;
        }

        if (await drafts.FindDashboard(dashboardId, cancellationToken) is not { } dashboard)
        {
            return DashboardAccess.MissingMessage;
        }

        var wanted = new FilterList([.. filters.Distinct(StringComparer.OrdinalIgnoreCase)], byAnyItem);
        var (tiles, _) = await drafts.Read(dashboardId, cancellationToken);
        if (await FindProblem(dashboard, wanted, tiles, await drafts.ReadViews(dashboardId, cancellationToken), hasPermission) is { } problem)
        {
            return problem;
        }

        // Applying without a change must not start a draft.
        if (byAnyItem != dashboard.FiltersByAnyItem || !wanted.Identifiers.SequenceEqual(dashboard.Filters))
        {
            await drafts.ChangeFilters(dashboardId, wanted, cancellationToken);
        }

        return null;
    }

    /// <summary>
    /// Says why a dashboard can't have the chosen filters: one doesn't exist or belongs to a data source the user may not use, one that is taken away has
    /// values set by a view or tile, or a view opens with values that would no longer apply, so its numbers would change without anyone noticing.
    /// </summary>
    /// <param name="dashboard">The dashboard with the filters it had before.</param>
    /// <param name="chosen">The filters chosen.</param>
    /// <param name="tiles">The dashboard's tiles, with the user's changes.</param>
    /// <param name="views">The dashboard's views, with the user's changes.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <returns>The message; null when it can have them.</returns>
    public async Task<string?> FindProblem(StoredDashboard dashboard, FilterList chosen, IReadOnlyList<StoredTile> tiles, IReadOnlyList<StoredView> views,
        Func<string, Task<bool>> hasPermission)
    {
        // One that no longer exists may stay until the editor removes it.
        var added = chosen.Identifiers.Except(dashboard.Filters, StringComparer.OrdinalIgnoreCase).ToList();
        if (added.Count > 0)
        {
            var selectable = await Selectable(dashboard, tiles, hasPermission);
            if (added.Find(filter => selectable.All(item => !Same(item.Identifier, filter))) is { } unoffered)
            {
                return ReportingText.Get("managefilters.unoffered", unoffered);
            }
        }

        string Name(string filter) => registry.FindFilter(filter, dashboard)?.DisplayName ?? filter;
        foreach (string removed in dashboard.Filters.Except(chosen.Identifiers, StringComparer.OrdinalIgnoreCase))
        {
            if (views.FirstOrDefault(view => view.FindFilter(removed) is { Mode: not ViewFilterMode.Excluded }) is { } view)
            {
                return ReportingText.Get("managefilters.usedbyview", Name(removed), view.Name);
            }

            if (tiles.FirstOrDefault(tile => tile.FindFilter(removed)?.Mode == TileFilterMode.Fixed) is { } tile)
            {
                return ReportingText.Get("managefilters.usedbytile", Name(removed), tile.Title);
            }
        }

        if (dashboard.FiltersByAnyItem && !chosen.ByAnyItem)
        {
            foreach (var view in views)
            {
                if (view.Filters.FirstOrDefault(rule => rule.Value.Mode == ViewFilterMode.Preset && !chosen.Identifiers.Contains(rule.Key, StringComparer.OrdinalIgnoreCase)).Key is { } preset)
                {
                    return ReportingText.Get("managefilters.byanyitem.usedbyview", Name(preset), view.Name);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Lists the filters a dashboard can have: those its tiles read or offer, those it has that still exist, and those of the other data sources and
    /// widgets the user may use, so that filters can be set up before the tiles.
    /// </summary>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="tiles">Its tiles, with the user's changes.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <returns>Each filter once, with its identifier in the name when another one has the same name, and the tiles that would follow it.</returns>
    private async Task<IReadOnlyList<ManagedFilter>> Selectable(StoredDashboard dashboard, IReadOnlyList<StoredTile> tiles, Func<string, Task<bool>> hasPermission)
    {
        var read = tiles.Select(tile => (Tile: tile, Filters: tileFilters.Of(tile, dashboard))).ToList();
        var usable = await registry.ListUsable(customerDataPlatform.IsEnabled, hasPermission);
        return [.. read.SelectMany(item => item.Filters)
            .Concat(dashboard.Filters.Select(filter => registry.FindFilter(filter, dashboard)).OfType<ReportFilterRegistration>())
            .Concat(usable.Where(component => options.Value.IsIncluded(component.Identifier)).SelectMany(component => component.FiltersOn(dashboard)))
            .DistinctBy(filter => filter.Identifier, StringComparer.OrdinalIgnoreCase)
            .GroupBy(filter => filter.DisplayName, StringComparer.CurrentCultureIgnoreCase)

            // Two filters of one name, for example the library's and the site's own, can only be told apart by their identifiers.
            .SelectMany(named => named.Select(filter => new ManagedFilter(filter.Identifier,
                named.Count() > 1 ? $"{filter.DisplayName} [{filter.Identifier}]" : filter.DisplayName,

                // A tile that ignores the filter, or always uses values of its own, doesn't change when people choose others.
                [.. read.Where(item => item.Tile.FindFilter(filter.Identifier) is null && item.Filters.Any(other => Same(other.Identifier, filter.Identifier)))
                    .Select(item => new ManagedFilterTile(item.Tile.Placement.TileId, item.Tile.Title))])))];
    }

    /// <summary>Tells whether two identifiers are of the same filter.</summary>
    /// <param name="first">An identifier.</param>
    /// <param name="second">Another one.</param>
    /// <returns>True when they differ in letter case at most.</returns>
    private static bool Same(string first, string second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}
