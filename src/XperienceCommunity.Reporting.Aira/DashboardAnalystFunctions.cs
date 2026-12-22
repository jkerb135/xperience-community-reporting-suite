using CMS.Helpers;
using CMS.Membership;
using CMS.Membership.Internal;

using Kentico.Xperience.Admin.Base.Authentication;

using Microsoft.Extensions.Logging;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Aira;

/// <summary>
/// What the dashboard analyst can do for the signed-in user: list and read the dashboards this user can open, and create new ones. Every call
/// checks the user's permissions again. What it returns goes to the AI service.
/// </summary>
/// <param name="access">Tells which dashboards the user can open.</param>
/// <param name="store">Reads dashboards and tiles.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="visibility">Tells which tiles the user may see.</param>
/// <param name="loader">Loads tiles, with the same checks as the dashboard page.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="filterChoices">Names filter values.</param>
/// <param name="assistant">Describes data sources and creates dashboards.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="permissions">Evaluates the permissions of the dashboards application.</param>
/// <param name="workspacePermissions">Evaluates the user's access to workspaces.</param>
/// <param name="users">Gives the signed-in user.</param>
/// <param name="logger">Receives created dashboards, by ID.</param>
internal sealed partial class DashboardAnalystFunctions(
    DashboardAccess access,
    ITileStore store,
    ReportRegistry registry,
    TileVisibility visibility,
    TileLoader loader,
    TileFilters tileFilters,
    FilterChoices filterChoices,
    ReportingAssistantFunctions assistant,
    CustomerDataPlatformDetector customerDataPlatform,
    IApplicationPermissionEvaluator permissions,
    WorkspaceAccess workspacePermissions,
    IAuthenticatedUserAccessor users,
    ILogger<DashboardAnalystFunctions> logger)
{
    /// <summary>The most dashboards listed at once.</summary>
    private const int MaxDashboards = 50;

    /// <summary>The most tiles on a created dashboard.</summary>
    private const int MaxTiles = 12;

    /// <summary>The most values of one reading.</summary>
    private const int MaxValues = 200;

    /// <summary>The most characters of a text value; it can come from a site visitor.</summary>
    private const int MaxTextLength = 200;

    /// <summary>Answers for a missing tile and, so that nobody can find out which tiles exist, for one the user may not see.</summary>
    private const string MissingTile = "This tile doesn't exist.";

    /// <summary>Answers a user without the permission a call needs.</summary>
    private const string NotAllowed = "The user doesn't have permission to do this.";

    /// <summary>Lists the dashboards the user can open, with the tiles the user may see and whose data source or widget works on this site.</summary>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>At most <see cref="MaxDashboards"/> dashboards; none for a user who can't open the application.</returns>
    public async Task<AnalystDashboards> ListDashboards(CancellationToken cancellationToken)
    {
        if (!await Has(SystemPermissions.VIEW))
        {
            return new([], NotAllowed);
        }

        var visible = await access.List(cancellationToken);
        var dashboards = new List<AnalystDashboard>();
        foreach (var (dashboard, _) in visible.Take(MaxDashboards))
        {
            var tiles = new List<AnalystTile>();
            var shown = (await visibility.Arrange(dashboard.Id, await UserId(), Has, workspacePermissions.CanView, cancellationToken)).Tiles;
            foreach (var (tile, isVisible) in await visibility.List(shown, await UserId(), Has, workspacePermissions.CanView, cancellationToken))
            {
                if (isVisible && FindUsable(tile) is { } component)
                {
                    tiles.Add(new AnalystTile(tile.Placement.TileId, tile.Title, component.DisplayNameFor(customerDataPlatform.IsEnabled),
                        ReadView(tile)?.Kind?.ToString(), FindRefusal(tile, component) is null));
                }
            }

            dashboards.Add(new AnalystDashboard(dashboard.DisplayName, PathOf(dashboard.Id), tiles));
        }

        return new(dashboards, visible.Count > MaxDashboards ? $"Only the first {MaxDashboards} of {visible.Count} dashboards are listed." : null);
    }

    /// <summary>Reads the numbers a tile shows where the user sees it, with every filter as the view opens. Refuses, before any query, what may not go to the AI service.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="from">First day of the range.</param>
    /// <param name="to">Last day of the range.</param>
    /// <param name="cancellationToken">Cancels the load.</param>
    /// <returns>The numbers, cut to a limit and marked when cut; or why there are none.</returns>
    public async Task<AnalystReading> ReadTile(int tileId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        if (await FindTile(tileId, cancellationToken) is not var (tile, component, view))
        {
            return new(MissingTile);
        }

        if (FindRefusal(tile, component) is { } refusal)
        {
            return new(refusal);
        }

        var outcome = await Load(tile, view, from, to, cancellationToken);
        if (outcome.State is TileState.NotFound)
        {
            return new(MissingTile);
        }

        if (outcome.Result is null)
        {
            return new(outcome.Message);
        }

        // A widget's own table can hold anything, so only its figures, lines and groups are read.
        if (outcome.Result is TableResult && component.Kind == ReportComponentKind.Widget)
        {
            return new("This tile shows a table of its own, which isn't available to the assistant.");
        }

        // The message of an empty result is written by the widget and could hold data, so the library's own replaces it.
        var reading = outcome.Result is EmptyReportResult || ResultTables.From(tile, outcome.Result, component) is not { } table
            ? new(ReportViews.NoDataMessage) { Tile = tile.Title, From = from, To = to }
            : ToReading(tile, component, outcome.Result, table, from, to);
        return reading with { Filters = await NameFilters(tile, view, cancellationToken) };
    }

    /// <summary>Names the filters a tile is narrowed by, because of the view or its own fixed values, or because the user may see only some values, so the analyst doesn't give its numbers as those of all data.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="view">The view the user sees it on; null for the whole dashboard.</param>
    /// <param name="cancellationToken">Cancels reading the filters' options.</param>
    /// <returns>A text for each filter, such as "Country: Germany"; null for none.</returns>
    private async Task<IReadOnlyList<string>?> NameFilters(StoredTile tile, StoredView? view, CancellationToken cancellationToken)
    {
        var dashboard = await store.FindDashboard(tile.DashboardId, cancellationToken);
        var context = new ReportFilterContext(await UserId(), workspacePermissions.CanView);
        var texts = new List<string>();
        foreach (var filter in tileFilters.Of(tile))
        {
            if ((FilterRules.Apply(filter.Identifier, new Dictionary<string, IReadOnlyList<string>>(), dashboard, view, tile).Values
                ?? await filterChoices.FindAllowed(filter, context, cancellationToken)) is { } values)
            {
                var names = (await filterChoices.Name(filter, values, context, cancellationToken)).Select(value => value.Label);
                texts.Add($"{filter.DisplayName}: {string.Join(", ", names.DefaultIfEmpty("none available to the user"))}");
            }
        }

        return texts.Count == 0 ? null : texts;
    }

    /// <summary>Lists the data sources and widgets the user may use on a new dashboard.</summary>
    /// <returns>Their fields, measures and views, without any data; none for a user who can't open the application.</returns>
    public async Task<IReadOnlyList<AssistantComponent>> ListComponents()
    {
        if (!await Has(SystemPermissions.VIEW))
        {
            return [];
        }

        var usable = (await registry.ListUsable(customerDataPlatform.IsEnabled, Has)).Select(component => component.Identifier).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. assistant.ListComponents().Where(component => usable.Contains(component.Identifier))];
    }

    /// <summary>
    /// Creates a dashboard under a new code name and logs who did. Every tile must be one the user could add or already sees. It goes into the
    /// workspace of the dashboards tiles are copied from, so a copy never reaches more people than the original; otherwise it is shared.
    /// </summary>
    /// <param name="name">The dashboard's name.</param>
    /// <param name="defaultRangeDays">The days it opens with.</param>
    /// <param name="tiles">The tiles in reading order.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <returns>The new dashboard's address, or every problem; then nothing was written.</returns>
    public async Task<AnalystCreation> CreateDashboard(string name, int defaultRangeDays, IReadOnlyList<AnalystNewTile> tiles, CancellationToken cancellationToken)
    {
        if (!await Has(SystemPermissions.VIEW) || !await Has(SystemPermissions.CREATE))
        {
            return new(false, null, [NotAllowed]);
        }

        if (tiles is not { Count: > 0 and <= MaxTiles })
        {
            return new(false, null, [$"Give 1 to {MaxTiles} tiles."]);
        }

        var problems = new List<string>();
        var added = new List<AssistantTile>();
        var workspaceIds = new HashSet<int>();
        foreach (var (index, tile) in tiles.Index())
        {
            var (newTile, workspaceId, problem) = await ToTile(tile, cancellationToken);
            if (newTile is null)
            {
                problems.Add($"Tile {index + 1} '{tile?.Title}': {problem}");
                continue;
            }

            added.Add(newTile);
            if (workspaceId is { } id)
            {
                workspaceIds.Add(id);
            }
        }

        if (workspaceIds.Count > 1)
        {
            problems.Add("The copied tiles are on dashboards of different workspaces. Copy from one workspace only.");
        }

        if (problems.Count > 0)
        {
            return new(false, null, problems);
        }

        var workspace = workspaceIds.Count == 0 ? null
            : (await store.ListWorkspaces(cancellationToken)).FirstOrDefault(item => item.Id == workspaceIds.Single());
        if (workspaceIds.Count > 0 && workspace is null)
        {
            return new(false, null, ["The workspace of a copied tile's dashboard no longer exists."]);
        }

        // Ends in random characters, so a second dashboard with the same name is a new one.
        string codeName = $"{TextHelper.LimitLength(ValidationHelper.GetCodeName(name), 80, string.Empty)}_{Guid.NewGuid().ToString("N")[..8]}";
        var saved = await assistant.Save(new AssistantDashboard(codeName, name, defaultRangeDays, workspace?.CodeName, added), replace: false, cancellationToken);
        if (saved.Problems is not null || await store.FindDashboard(codeName, cancellationToken) is not { } dashboard)
        {
            return new(false, null, saved.Problems ?? ["The dashboard was deleted right after it was created."]);
        }

        Created(logger, dashboard.Id, (await users.Get())?.UserID ?? 0);
        return new(true, PathOf(dashboard.Id), null);
    }

    /// <summary>Turns a wanted tile into one to store, when the user may add it, or has the access to the data of the tile it copies.</summary>
    /// <param name="tile">The wanted tile.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The tile and the workspace of the copied tile's dashboard; or the problem.</returns>
    private async Task<(AssistantTile? Tile, int? WorkspaceId, string? Problem)> ToTile(AnalystNewTile? tile, CancellationToken cancellationToken)
    {
        if (tile is null || (tile.CopyOfTileId is null) == string.IsNullOrWhiteSpace(tile.Component))
        {
            return (null, null, "Give either copyOfTileId or component.");
        }

        if (tile.CopyOfTileId is not { } tileId)
        {
            return registry.FindComponent(tile.Component!) is { } component && await component.IsUsable(customerDataPlatform.IsEnabled, Has)
                && await CanPublish(new StoredTile(0, component.Kind, component.Identifier, null, null), cancellationToken)
                ? (new AssistantTile { Component = component.Identifier, Title = tile.Title, View = tile.View }, null, null)
                : (null, null, $"There is no data source or widget '{tile.Component}'.");
        }

        if (await FindTile(tileId, cancellationToken) is not var (copied, _, _))
        {
            return (null, null, MissingTile);
        }

        // A new dashboard is for everyone, so more people could see the copy than the original.
        if (await store.FindDashboard(copied.DashboardId, cancellationToken) is not { Audience.IsRestricted: false } dashboard)
        {
            return (null, null, "It can't be copied, because only some people can see its dashboard.");
        }

        // Seeing a tile on a dashboard isn't enough to publish its data on another one.
        if (!await CanPublish(copied, cancellationToken))
        {
            return (null, null, "It can't be copied, because the user doesn't have permission to see its data outside this dashboard.");
        }

        var copy = assistant.ToAssistant(copied) with { X = null, Y = null, Title = tile.Title };
        return (tile.View is null ? copy : copy with { View = tile.View }, dashboard.WorkspaceId, null);
    }

    /// <summary>Tells whether the user has the access to a tile's data on their own, so they may show it to others.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>True when they do.</returns>
    private async Task<bool> CanPublish(StoredTile tile, CancellationToken cancellationToken) =>
        (await visibility.FindNotPublishable([tile], Has, workspacePermissions.CanView, cancellationToken)).Count == 0;

    /// <summary>Finds a tile the user may see on a dashboard they can open, whose data source or widget works on this site.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The tile, its component and the view they see it on, null for the whole dashboard; null when there is none for this user.</returns>
    private async Task<(StoredTile Tile, ReportComponentRegistration Component, StoredView? View)?> FindTile(int tileId, CancellationToken cancellationToken) =>
        await Has(SystemPermissions.VIEW)
        && await store.Find(tileId, cancellationToken) is { } tile
        && await access.Find(tile.DashboardId, cancellationToken) is not null
        && await visibility.Check(tile, await UserId(), Has, workspacePermissions.CanView, cancellationToken, cancellationToken) is (true, _, _, var view)
        && FindUsable(tile) is { } component ? (tile, component, view) : null;

    /// <summary>Finds a tile's data source or widget when it works with the site's contact model.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The registration, or null.</returns>
    private ReportComponentRegistration? FindUsable(StoredTile tile) =>
        registry.FindComponent(tile.ComponentIdentifier) is { } component && component.IsAvailable(customerDataPlatform.IsEnabled) ? component : null;

    /// <summary>Decides whether a tile's data may go to the AI service: its developer allowed it, and it isn't a list of single records.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="component">Its data source or widget.</param>
    /// <returns>Why not; null when it may.</returns>
    private static string? FindRefusal(StoredTile tile, ReportComponentRegistration component) =>
        !component.AllowAssistant ? "The data of this tile isn't available to the assistant."
        : component.Kind == ReportComponentKind.DataSource && ReadView(tile)?.Kind == ReportViewKind.Rows ? "This tile lists single records, which aren't available to the assistant."
        : null;

    /// <summary>Reads a tile's stored view.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The view; null when it has none or it can't be read.</returns>
    private static TileView? ReadView(StoredTile tile) => ReportViews.TryRead(tile.View, out var view) ? view : null;

    /// <summary>Gives the signed-in user's ID.</summary>
    /// <returns>The ID; 0, which is nobody's, without a user.</returns>
    private async Task<int> UserId() => (await users.Get())?.UserID ?? 0;

    /// <summary>Loads a tile as the dashboard page does for this user when they open the view.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="view">The view; null for the whole dashboard.</param>
    /// <param name="from">First day of the range.</param>
    /// <param name="to">Last day of the range.</param>
    /// <param name="cancellationToken">Cancels the load.</param>
    /// <returns>What the tile shows.</returns>
    private async Task<TileOutcome> Load(StoredTile tile, StoredView? view, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        await loader.Load(tile.DashboardId, tile.Placement.TileId, await UserId(), from, to, new Dictionary<string, IReadOnlyList<string>>(), Has, workspacePermissions.CanView, canUpdate: false, cancellationToken,
            viewId: view?.Id ?? 0);

    /// <summary>Gives a loaded table as a reading, within the limits on values and text.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="component">Its data source or widget.</param>
    /// <param name="result">The loaded result.</param>
    /// <param name="table">The same result as a table.</param>
    /// <param name="from">First day of the range.</param>
    /// <param name="to">Last day of the range.</param>
    /// <returns>The reading.</returns>
    private static AnalystReading ToReading(StoredTile tile, ReportComponentRegistration component, ReportResult result, TableResult table, DateOnly from, DateOnly to)
    {
        static object? Shorten(object? value) => value is string text ? TextHelper.LimitLength(text, MaxTextLength) : value;

        var rows = table.Rows.Take(Math.Max(1, MaxValues / table.Columns.Count)).Select(row => (IReadOnlyList<object?>)[.. row.Select(Shorten)]).ToList();
        return new AnalystReading
        {
            Tile = tile.Title,
            From = from,
            To = to,
            Columns = [.. table.Columns.Select(column => column.Format.Kind == ReportFormatKind.Text
                ? $"{Shorten(column.Header)}"
                : $"{Shorten(column.Header)} ({$"{column.Format.Kind} {column.Format.CurrencyCode}".TrimEnd()})")],
            Rows = rows,
            Totals = result is SeriesResult lines ? FindTotals(tile, component, lines) : null,
            Cut = rows.Count < table.Rows.Count ? $"Only the first {rows.Count} of {table.Rows.Count} rows are here. Read a shorter range to get all of them." : null,
        };
    }

    /// <summary>Adds up each line whose measure can be added up. Lines are measures, or groups of the only measure.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="component">Its data source; a widget doesn't say whether its numbers add up.</param>
    /// <param name="lines">The lines.</param>
    /// <returns>The totals by line; null when there are none.</returns>
    private static Dictionary<string, decimal>? FindTotals(StoredTile tile, ReportComponentRegistration component, SeriesResult lines)
    {
        if (component.Schema is not { } schema || ReadView(tile) is not { } view)
        {
            return null;
        }

        var totals = new Dictionary<string, decimal>();
        foreach (var (index, line) in lines.Series.Index())
        {
            if (schema.Find(view.SplitBy is null ? view.Measures.ElementAtOrDefault(index) : view.Measures.FirstOrDefault())?.Additive == true)
            {
                totals[TextHelper.LimitLength(line.Name, MaxTextLength)] = line.Points.Sum(point => point.Value);
            }
        }

        return totals.Count == 0 ? null : totals;
    }

    /// <summary>Gives a dashboard's address in the list that shows every dashboard, which everyone who can open the dashboard can use.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <returns>The path.</returns>
    private static string PathOf(int dashboardId) => $"/admin/dashboards/{DashboardsWorkspacePage.AllSlug}/list/{dashboardId}/dashboard";

    /// <summary>Tells whether the signed-in user has a permission of the dashboards application.</summary>
    /// <param name="permission">The permission's name.</param>
    /// <returns>True when granted; false when nobody is signed in.</returns>
    private async Task<bool> Has(string permission) =>
        await users.Get() is { } user
        && permissions.Evaluate(new ApplicationPermissionEvaluationContext { ApplicationName = DashboardsApplication.IDENTIFIER, PermissionName = permission, User = user });

    /// <summary>Logs a dashboard created through AIRA.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="userId">The ID of the user who approved it.</param>
    [LoggerMessage(EventId = 50, EventName = "AIRA_DASHBOARD_CREATED", Level = LogLevel.Information, Message = "Dashboard {DashboardId} was created through AIRA for user {UserId}.")]
    private static partial void Created(ILogger logger, int dashboardId, int userId);
}
