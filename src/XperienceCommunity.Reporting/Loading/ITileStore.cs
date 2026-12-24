namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads and replaces stored tiles, and reads, creates and replaces whole dashboards.</summary>
internal interface ITileStore
{
    /// <summary>Finds a dashboard by its code name, ignoring case.</summary>
    /// <param name="codeName">The code name.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The dashboard, or null when no dashboard has that code name.</returns>
    public Task<StoredDashboard?> FindDashboard(string codeName, CancellationToken cancellationToken);

    /// <summary>Finds a dashboard by its ID, whoever may open it.</summary>
    /// <param name="dashboardId">The ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The dashboard, or null when no dashboard has that ID.</returns>
    public Task<StoredDashboard?> FindDashboard(int dashboardId, CancellationToken cancellationToken);

    /// <summary>Reads every workspace of the site.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The workspaces by display name.</returns>
    public Task<IReadOnlyList<StoredWorkspace>> ListWorkspaces(CancellationToken cancellationToken);

    /// <summary>Reads every dashboard and counts its tiles.</summary>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The dashboards by display name, each with its number of tiles.</returns>
    public Task<IReadOnlyList<(StoredDashboard Dashboard, int TileCount)>> ListDashboards(CancellationToken cancellationToken);

    /// <summary>Stores a new dashboard with its audience, tiles and views in one transaction.</summary>
    /// <param name="dashboard">The dashboard, with a code name no dashboard has yet, or empty to have one made from the display name; its ID is ignored.</param>
    /// <param name="newTiles">The tiles, already checked; the dashboard ID of each is ignored, and the ID in the placement only links it to the views.</param>
    /// <param name="newViews">The views in their order, already checked; the ID in each place is that of a tile in <paramref name="newTiles"/>. Empty for none.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new dashboard's ID.</returns>
    public Task<int> AddDashboard(StoredDashboard dashboard, IReadOnlyList<StoredTile> newTiles, IReadOnlyList<StoredView> newViews, CancellationToken cancellationToken);

    /// <summary>Lists the dashboards saved before a dashboard had one list of filters.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>Each dashboard's ID, the filters it hid, and those editors added of the ones dimensions offer.</returns>
    public Task<IReadOnlyList<(int DashboardId, IReadOnlyList<string> Hidden, IReadOnlyList<string> Added)>> ListWithoutFilterList(CancellationToken cancellationToken);

    /// <summary>Gives a dashboard its list of filters, and lets only those filter it. Does nothing when it has a list by now.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="filters">The identifiers of the filters.</param>
    /// <param name="cancellationToken">Cancels the read and the write.</param>
    /// <returns>A task that completes when it is saved.</returns>
    public Task WriteFilterList(int dashboardId, IReadOnlyList<string> filters, CancellationToken cancellationToken);

    /// <summary>Replaces a dashboard's display name, default range, workspace and all its tiles in one transaction; its code name stays. A new tile of the same data source or widget with the same title takes the place of the old one, so it stays in the views.</summary>
    /// <param name="dashboard">The dashboard, with the ID of the one to replace; its code name is ignored.</param>
    /// <param name="newTiles">The tiles, already checked; the dashboard ID and the ID in the placement of each are ignored.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <exception cref="InvalidOperationException">When the dashboard no longer exists.</exception>
    public Task ReplaceDashboard(StoredDashboard dashboard, IReadOnlyList<StoredTile> newTiles, CancellationToken cancellationToken);

    /// <summary>Reads one tile from the database.</summary>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The tile, or null when no tile has that ID.</returns>
    public Task<StoredTile?> Find(int tileId, CancellationToken cancellationToken);

    /// <summary>Reads every tile of a dashboard.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The tiles in reading order: by row, then column.</returns>
    public Task<IReadOnlyList<StoredTile>> List(int dashboardId, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces a dashboard's tiles, views and filters in one transaction and marks the dashboard modified. A tile whose ID the dashboard has keeps it, and is
    /// written only when something about it changed; any other tile gets a new ID. Who can see a view the dashboard has stays as it is saved.
    /// </summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="newTiles">Every tile, already checked; the dashboard ID of each is ignored.</param>
    /// <param name="newViews">Every view in its order, already checked; the ID in each place is that of a tile in <paramref name="newTiles"/>.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <param name="filters">The filters, already checked; null leaves them as they are.</param>
    public Task ReplaceTiles(int dashboardId, IReadOnlyList<StoredTile> newTiles, IReadOnlyList<StoredView> newViews, CancellationToken cancellationToken, FilterList? filters = null);

    /// <summary>Changes who can see views of a dashboard, in one transaction. The whole dashboard's audience is saved with its other settings.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="audiences">Who can see each view, by the view's ID, already checked; a view that isn't on the dashboard is skipped.</param>
    /// <param name="cancellationToken">Cancels the writes.</param>
    public Task SaveViewAudiences(int dashboardId, IReadOnlyDictionary<int, SheetAudience> audiences, CancellationToken cancellationToken);

    /// <summary>Reads every view of a dashboard.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The views in their order, without tiles that are gone.</returns>
    /// <exception cref="System.Text.Json.JsonException">When a view can't be read; then nothing may be shown to people who could be in it.</exception>
    public Task<IReadOnlyList<StoredView>> ListViews(int dashboardId, CancellationToken cancellationToken);

    /// <summary>Reads the roles of a user of the administration.</summary>
    /// <param name="userId">The user's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The IDs of the roles.</returns>
    public Task<IReadOnlyCollection<int>> ListRoles(int userId, CancellationToken cancellationToken);

    /// <summary>Tells whether a user is an administrator, who has every permission.</summary>
    /// <param name="userId">The user's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>True for an administrator; false when there is no such user.</returns>
    public Task<bool> IsAdministrator(int userId, CancellationToken cancellationToken);
}
