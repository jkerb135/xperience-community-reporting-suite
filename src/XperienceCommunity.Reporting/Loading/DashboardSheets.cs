using CMS.Membership;

using XperienceCommunity.Reporting.Admin.Dashboard;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// What a person can see of a dashboard: the whole of it, some of its views, both or nothing. The only place that decides it. The permission
/// to open the Dashboards application is checked separately.
/// </summary>
/// <param name="Whole">Whether they can see the whole dashboard.</param>
/// <param name="Views">The views they can see, in their order.</param>
/// <param name="StartId">The ID of the view they start on; 0 for the whole dashboard.</param>
internal sealed record DashboardSheets(bool Whole, IReadOnlyList<StoredView> Views, int StartId)
{
    /// <summary>Gets the answer for a dashboard that is gone.</summary>
    public static DashboardSheets None { get; } = new(false, [], 0);

    /// <summary>Gets whether they can open the dashboard.</summary>
    public bool CanOpen => Whole || Views.Count > 0;

    /// <summary>Tells whether a tile is on anything they can see.</summary>
    /// <param name="tileId">The tile's ID; the tile is on the dashboard.</param>
    /// <returns>True when it is.</returns>
    public bool Shows(int tileId) => Whole || Views.Any(view => view.Shows(tileId));

    /// <summary>
    /// Finds where they see a tile, which decides its filter rules. A view they can't see, or one without the tile, isn't replaced by another,
    /// because its numbers would then stand under the wrong name.
    /// </summary>
    /// <param name="tileId">The tile's ID; the tile is on the dashboard.</param>
    /// <param name="viewId">The view they opened, 0 for the whole dashboard; null for what they start on, or else the first place that has the tile.</param>
    /// <returns>Whether they see the tile there, and the view; null for the whole dashboard.</returns>
    public (bool Found, StoredView? View) Locate(int tileId, int? viewId)
    {
        if (viewId == 0 || (viewId is null && Whole && Views.FirstOrDefault(view => view.Id == StartId)?.Shows(tileId) != true))
        {
            return (Whole, null);
        }

        var showing = Views.Where(view => view.Shows(tileId));
        var found = viewId is null ? showing.OrderByDescending(view => view.Id == StartId).FirstOrDefault() : showing.FirstOrDefault(view => view.Id == viewId);
        return (found is not null, found);
    }

    /// <summary>
    /// Finds what a person can see. Someone who may edit the dashboard sees every view, because they arrange them. A person starts on the
    /// first view that names them, otherwise on the whole dashboard, otherwise on the first view they can see.
    /// </summary>
    /// <param name="store">Reads the views, the person's roles and whether they are an administrator.</param>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="userId">The person; null for the developer's local assistant, which sees everything.</param>
    /// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the person may view a workspace in an application.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <param name="views">The dashboard's views with unsaved changes; null for the saved ones.</param>
    /// <returns>What they can see.</returns>
    public static async Task<DashboardSheets> Find(ITileStore store, StoredDashboard dashboard, int? userId, Func<string, Task<bool>> hasPermission,
        Func<ReportWorkspace, Task<bool>> canView, CancellationToken cancellationToken, IReadOnlyList<StoredView>? views = null)
    {
        views ??= await store.ListViews(dashboard.Id, cancellationToken);
        if (userId is not { } person)
        {
            return new DashboardSheets(true, views, 0);
        }

        IReadOnlyCollection<int> roles = [];
        bool isAdministrator = false;
        if (dashboard.Audience.IsRestricted || views.Any(view => view.IsRestricted))
        {
            roles = await store.ListRoles(person, cancellationToken);
            isAdministrator = await store.IsAdministrator(person, cancellationToken);
        }

        bool isInWorkspace = dashboard.WorkspaceId is not { } workspaceId || await DashboardAccess.CanView(workspaceId, canView);
        bool Sees(SheetAudience audience) => audience.IsRestricted ? isAdministrator || audience.Names(person, roles) : isInWorkspace;

        bool whole = Sees(dashboard.Audience);
        if (whole && await hasPermission(SystemPermissions.UPDATE))
        {
            return new DashboardSheets(true, views, 0);
        }

        IReadOnlyList<StoredView> seen = [.. views.Where(view => Sees(view.Audience))];
        var start = seen.FirstOrDefault(view => view.Audience.Names(person, roles)) ?? (whole ? null : seen.FirstOrDefault());
        return new DashboardSheets(whole, seen, start?.Id ?? 0);
    }
}
