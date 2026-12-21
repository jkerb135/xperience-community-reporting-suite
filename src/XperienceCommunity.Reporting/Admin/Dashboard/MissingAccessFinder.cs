using CMS.Membership;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>Finds the people who can open a dashboard but can't see some of its tiles, by the same two rules a tile load checks.</summary>
/// <param name="tiles">Reads the dashboard's tiles.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="audience">Reads users and their access.</param>
/// <param name="services">Creates data sources and widgets, to ask for their workspaces.</param>
internal sealed class MissingAccessFinder(
    ITileStore tiles,
    ReportRegistry registry,
    CustomerDataPlatformDetector customerDataPlatform,
    IDashboardAudience audience,
    IServiceProvider services)
{
    /// <summary>
    /// Finds who is missing access. Administrators and people who can't open the dashboard aren't counted. Tiles that load for nobody, such as
    /// those of a removed data source, are left out.
    /// </summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="canUpdate">Whether the current user may edit the dashboard; without it nothing is told.</param>
    /// <param name="viewerId">The current user's ID; the names are given only when they may open the Users application.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>How many people, who they are when the current user may know, and the tiles that couldn't be checked.</returns>
    public async Task<MissingAccessResult> Find(int dashboardId, bool canUpdate, int viewerId, CancellationToken cancellationToken)
    {
        if (!canUpdate)
        {
            return MissingAccessResult.None;
        }

        var needs = new List<(string Title, string Permission, IReadOnlyList<ReportWorkspace> Workspaces)>();
        var uncheckedTiles = new List<string>();
        foreach (var tile in await tiles.List(dashboardId, cancellationToken))
        {
            if (registry.FindComponent(tile.ComponentIdentifier) is not { } component || component.Kind != tile.Kind
                || !component.IsAvailable(customerDataPlatform.IsEnabled))
            {
                continue;
            }

            IReadOnlyList<ReportWorkspace> workspaces = [];
            object? settings = null;

            // Settings that can't be read stop the tile for everyone; only its permission is left to compare.
            if (component.SettingsType is not { } settingsType || TileSettingsJson.TryRead(tile.Properties, settingsType, out settings))
            {
                try
                {
                    workspaces = await TileWorkspaces.Get(services.GetRequiredService(component.ComponentType), settings, cancellationToken);
                }
                catch (Exception) when (!cancellationToken.IsCancellationRequested)
                {
                    uncheckedTiles.Add(tile.Title);
                }
            }

            needs.Add((tile.Title, component.Permission, workspaces));
        }

        var openedBy = (await tiles.FindDashboard(dashboardId, cancellationToken))?.WorkspaceId is { } workspaceId ? DashboardAccess.OpenedBy(workspaceId) : null;
        var everyone = await audience.ListUsers(cancellationToken);
        var people = new List<MissingAccessUser>();
        foreach (var user in everyone.Where(user => !user.IsAdministrator && audience.HasPermission(user.Id, SystemPermissions.VIEW)
            && (openedBy is null || openedBy.Any(access => audience.CanView(user.Id, access)))))
        {
            // Tiles often need the same access, so each is asked about once per user.
            var granted = new Dictionary<object, bool>();
            bool Allowed(object need, Func<bool> evaluate) => granted.TryGetValue(need, out var known) ? known : granted[need] = evaluate();

            var hidden = new List<MissingAccessTile>();
            foreach (var (title, permission, workspaces) in needs)
            {
                var missing = new List<string>();
                if (!Allowed(permission, () => audience.HasPermission(user.Id, permission)))
                {
                    missing.Add(audience.Describe(permission));
                }

                missing.AddRange(workspaces.Distinct().Where(workspace => !Allowed(workspace, () => audience.CanView(user.Id, workspace))).Select(audience.Describe));
                if (missing.Count > 0)
                {
                    hidden.Add(new MissingAccessTile(title, missing));
                }
            }

            if (hidden.Count > 0)
            {
                people.Add(new MissingAccessUser(user.Name, hidden));
            }
        }

        var mayKnowNames = everyone.FirstOrDefault(user => user.Id == viewerId) is { } viewer && (viewer.IsAdministrator || audience.CanOpenUsers(viewer.Id));
        return new MissingAccessResult(
            people.Count,
            mayKnowNames ? [.. people.OrderBy(person => person.Name, StringComparer.CurrentCultureIgnoreCase)] : null,
            uncheckedTiles);
    }
}
