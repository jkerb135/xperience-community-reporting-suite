using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// Finds the people who can see a dashboard or a view but not some of its tiles, because they lack a permission a developer declared; and those
/// who see totals of workspaces or channels they can't view.
/// </summary>
/// <param name="tiles">Reads the dashboard, its tiles and its views.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="audience">Reads users and their access.</param>
/// <param name="tileFilters">Finds the filters a tile reads.</param>
/// <param name="choices">Reads the values a person is limited to, and which workspaces values belong to.</param>
/// <param name="records">Finds the channels a data source reads without listing them.</param>
/// <param name="services">Creates data sources and widgets, to ask for their workspaces.</param>
/// <param name="options">The time the workspaces of a dashboard may take.</param>
internal sealed class MissingAccessFinder(ITileStore tiles, ReportRegistry registry, CustomerDataPlatformDetector customerDataPlatform, IDashboardAudience audience,
    TileFilters tileFilters, FilterChoices choices, RecordsAccess records, IServiceProvider services, IOptions<ReportingOptions> options)
{
    /// <summary>
    /// Finds who is missing access. Administrators and people who can't open the dashboard aren't counted. Tiles that load for nobody, such
    /// as those of a removed data source, are left out.
    /// </summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="canUpdate">Whether the current user may edit the dashboard; without it nothing is told.</param>
    /// <param name="viewerId">The current user's ID; the names are given only when they may open the Users application.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <param name="draft">The dashboard with its filters, the tiles and the views with the current user's unsaved changes; null for the saved ones.</param>
    /// <returns>How many people, and who they are when the current user may know.</returns>
    public async Task<MissingAccessResult> Find(int dashboardId, bool canUpdate, int viewerId, CancellationToken cancellationToken,
        (StoredDashboard? Dashboard, IReadOnlyList<StoredTile> Tiles, IReadOnlyList<StoredView> Views)? draft = null)
    {
        if (!canUpdate || (draft?.Dashboard ?? await tiles.FindDashboard(dashboardId, cancellationToken)) is not { } dashboard)
        {
            return MissingAccessResult.None;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.TileTimeout);
        var needs = new List<TileNeeds>();
        foreach (var tile in draft?.Tiles ?? await tiles.List(dashboardId, cancellationToken))
        {
            if (registry.FindFor(tile) is { } component && component.IsAvailable(customerDataPlatform.IsEnabled))
            {
                needs.Add(new(tile, TileVisibility.IsDeveloperPermission(component.Permission) ? component.Permission : null,
                    await ReadPlaces(tile, component, timeout.Token, cancellationToken)));
            }
        }

        var views = draft?.Views ?? await tiles.ListViews(dashboardId, cancellationToken);
        var everyone = await audience.ListUsers(cancellationToken);
        var hidden = new List<MissingAccessUser>();
        var totals = new List<MissingAccessUser>();
        foreach (var user in everyone.Where(user => !user.IsAdministrator))
        {
            var sheets = await DashboardAccess.SheetsOf(audience, tiles, user.Id, dashboard, cancellationToken, views);
            var refused = new List<MissingAccessTile>();
            var unviewable = new List<MissingAccessTile>();
            var known = new Dictionary<ReportWorkspace, bool>();
            foreach (var need in needs.Where(need => sheets.Shows(need.Tile.Placement.TileId)))
            {
                if (need.Permission is { } permission && !audience.HasPermission(user.Id, permission))
                {
                    refused.Add(new(need.Tile.Title, audience.Describe(permission)));
                    continue;
                }

                var closed = new List<ReportWorkspace>();
                foreach (var place in need.Places)
                {
                    if (!await known.GetOrRead(place, () => audience.CanView(user.Id, place)))
                    {
                        closed.Add(place);
                    }
                }

                if (closed.Count > 0 && await ShowsAny(closed, need.Tile, dashboard, sheets, ReportViewer.InAudience(audience, user.Id).FilterContext, cancellationToken))
                {
                    unviewable.Add(new(need.Tile.Title, null));
                }
            }

            AddTo(hidden, user, refused);
            AddTo(totals, user, unviewable);
        }

        bool mayKnowNames = everyone.FirstOrDefault(user => user.Id == viewerId) is { } viewer && (viewer.IsAdministrator || audience.CanOpenUsers(viewer.Id));
        return new MissingAccessResult(ToPeople(hidden, mayKnowNames), ToPeople(totals, mayKnowNames));
    }

    /// <summary>Reads the workspaces and channels of a tile.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="component">Its data source or widget.</param>
    /// <param name="timeout">Ends the lookup.</param>
    /// <param name="cancellationToken">Canceled when the request ends; only then this throws.</param>
    /// <returns>The workspaces; none when they can't be read, so one broken tile doesn't cost the warning about the others.</returns>
    private async Task<IReadOnlyList<ReportWorkspace>> ReadPlaces(StoredTile tile, ReportComponentRegistration component, CancellationToken timeout, CancellationToken cancellationToken)
    {
        try
        {
            var named = await TileWorkspaces.Of(tile, component, services, timeout);
            return [.. named, .. await records.FindUnnamedChannels(component, named)];
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return [];
        }
    }

    /// <summary>Tells whether a tile shows totals of any of the given workspaces and channels anywhere a person sees it.</summary>
    /// <param name="closed">The tile's workspaces and channels the person can't view.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="sheets">What the person can see of it.</param>
    /// <param name="person">The person.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>True when it does on the whole dashboard or in one of their views.</returns>
    private async Task<bool> ShowsAny(IReadOnlyList<ReportWorkspace> closed, StoredTile tile, StoredDashboard dashboard, DashboardSheets sheets, ReportFilterContext person,
        CancellationToken cancellationToken)
    {
        var places = sheets.Views.Where(view => view.Shows(tile.Placement.TileId)).Cast<StoredView?>();
        foreach (var view in sheets.Whole ? places.Prepend(null) : places)
        {
            if (await LeavesAny(closed, tile, dashboard, view, person, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Tells whether the filter values nobody can change in a view leave any of the given workspaces and channels in a tile's totals.</summary>
    /// <param name="closed">The workspaces and channels.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="view">The view; null for the whole dashboard.</param>
    /// <param name="person">The person, who may be limited to some values.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>True when they do.</returns>
    private async Task<bool> LeavesAny(IReadOnlyList<ReportWorkspace> closed, StoredTile tile, StoredDashboard dashboard, StoredView? view, ReportFilterContext person,
        CancellationToken cancellationToken)
    {
        var left = closed;
        foreach (var filter in tileFilters.Of(tile, dashboard))
        {
            // A preset doesn't count: the person can choose other values.
            bool isForced = view?.FindFilter(filter.Identifier)?.Mode == ViewFilterMode.Locked || tile.FindFilter(filter.Identifier)?.Mode == TileFilterMode.Fixed;
            var forced = isForced ? FilterRules.Apply(filter.Identifier, new Dictionary<string, IReadOnlyList<string>>(), dashboard, view, tile).Values : null;
            var allowed = await choices.FindAllowed(filter, person, cancellationToken);
            var values = forced is null ? allowed : allowed is null ? forced : [.. forced.Intersect(allowed, StringComparer.Ordinal)];
            if (values is null)
            {
                continue;
            }

            if (values.Count == 0)
            {
                return false;
            }

            // Values of one application say nothing about the workspaces of another.
            var named = await choices.FindWorkspaces(filter, values, cancellationToken);
            left = [.. left.Where(place => named.Contains(place) || !named.Any(other => other.ApplicationType == place.ApplicationType))];
        }

        return left.Count > 0;
    }

    /// <summary>Adds a user who misses access to a tile.</summary>
    /// <param name="people">Receives the user.</param>
    /// <param name="user">The user.</param>
    /// <param name="missing">The tiles; nothing is added when there are none.</param>
    private static void AddTo(List<MissingAccessUser> people, AudienceUser user, List<MissingAccessTile> missing)
    {
        if (missing.Count > 0)
        {
            people.Add(new(user.Name, missing));
        }
    }

    /// <summary>Gives the people as the current user may know them.</summary>
    /// <param name="people">The people.</param>
    /// <param name="mayKnowNames">Whether the current user may know who they are.</param>
    /// <returns>How many, and who by name.</returns>
    private static MissingAccessPeople ToPeople(List<MissingAccessUser> people, bool mayKnowNames) =>
        new(people.Count, mayKnowNames ? [.. people.OrderBy(person => person.Name, StringComparer.CurrentCultureIgnoreCase)] : null);

    /// <summary>What a tile takes to be seen, and to view its data without the dashboard.</summary>
    /// <param name="Tile">The tile.</param>
    /// <param name="Permission">The permission a developer declared, without which the tile is hidden; null for none.</param>
    /// <param name="Places">The workspaces and channels it reads.</param>
    private sealed record TileNeeds(StoredTile Tile, string? Permission, IReadOnlyList<ReportWorkspace> Places);
}
