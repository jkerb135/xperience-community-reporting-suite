using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>Finds the people who can see a dashboard or a view but not some of its tiles, because they lack a permission a developer declared.</summary>
/// <param name="tiles">Reads the dashboard, its tiles and its views.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="audience">Reads users and their access.</param>
internal sealed class MissingAccessFinder(ITileStore tiles, ReportRegistry registry, CustomerDataPlatformDetector customerDataPlatform, IDashboardAudience audience)
{
    /// <summary>
    /// Finds who is missing a permission. Administrators and people who can't open the dashboard aren't counted. Tiles that load for nobody, such
    /// as those of a removed data source, are left out.
    /// </summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="canUpdate">Whether the current user may edit the dashboard; without it nothing is told.</param>
    /// <param name="viewerId">The current user's ID; the names are given only when they may open the Users application.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <param name="draft">The tiles, the views and who can see the whole dashboard, with the current user's unsaved changes; null for the saved ones.</param>
    /// <returns>How many people, and who they are when the current user may know.</returns>
    public async Task<MissingAccessResult> Find(int dashboardId, bool canUpdate, int viewerId, CancellationToken cancellationToken,
        (IReadOnlyList<StoredTile> Tiles, IReadOnlyList<StoredView> Views, SheetAudience Audience)? draft = null)
    {
        if (!canUpdate || await tiles.FindDashboard(dashboardId, cancellationToken) is not { } dashboard)
        {
            return MissingAccessResult.None;
        }

        var needs = (draft?.Tiles ?? await tiles.List(dashboardId, cancellationToken))
            .Select(tile => (Tile: tile, Component: registry.FindComponent(tile.ComponentIdentifier)))
            .Where(item => item.Component is { } component && component.Kind == item.Tile.Kind && component.IsAvailable(customerDataPlatform.IsEnabled)
                && TileVisibility.IsDeveloperPermission(component.Permission))
            .Select(item => (item.Tile, item.Component!.Permission))
            .ToList();
        var views = draft?.Views ?? await tiles.ListViews(dashboardId, cancellationToken);
        dashboard = dashboard with { Audience = draft?.Audience ?? dashboard.Audience };
        var everyone = await audience.ListUsers(cancellationToken);
        var people = new List<MissingAccessUser>();
        foreach (var user in everyone.Where(user => !user.IsAdministrator))
        {
            var missing = needs.Where(need => !audience.HasPermission(user.Id, need.Permission)).ToList();
            if (missing.Count == 0)
            {
                continue;
            }

            var sheets = await DashboardAccess.SheetsOf(audience, tiles, user.Id, dashboard, cancellationToken, views);
            var hidden = missing.Where(need => sheets.Shows(need.Tile.Placement.TileId))
                .Select(need => new MissingAccessTile(need.Tile.Title, audience.Describe(need.Permission)))
                .ToList();
            if (hidden.Count > 0)
            {
                people.Add(new MissingAccessUser(user.Name, hidden));
            }
        }

        bool mayKnowNames = everyone.FirstOrDefault(user => user.Id == viewerId) is { } viewer && (viewer.IsAdministrator || audience.CanOpenUsers(viewer.Id));
        return new MissingAccessResult(
            people.Count,
            mayKnowNames ? [.. people.OrderBy(person => person.Name, StringComparer.CurrentCultureIgnoreCase)] : null);
    }
}
