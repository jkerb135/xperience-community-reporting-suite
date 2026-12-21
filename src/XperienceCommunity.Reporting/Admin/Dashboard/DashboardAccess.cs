using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;
using Kentico.Xperience.Admin.Base.UIPages;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// Decides which dashboards the signed-in user can open: those they can see the whole of, or a view of.
/// Every page of a dashboard asks it before anything else. The permissions of the Dashboards application are checked separately.
/// </summary>
/// <param name="store">Reads dashboards and workspaces.</param>
/// <param name="permissions">Evaluates the user's access to a workspace; administrators have access to all.</param>
/// <param name="users">Gives the signed-in user.</param>
internal sealed class DashboardAccess(ITileStore store, IWorkspacePermissionEvaluator permissions, IAuthenticatedUserAccessor users)
{
    /// <summary>Answers for a dashboard that is gone and, so that nobody can find out which dashboards exist, for one the user can't open.</summary>
    internal const string MissingMessage = "This dashboard no longer exists.";

    /// <summary>Gives the access that opens the unrestricted dashboards and views of a workspace. Having one of these is enough.</summary>
    /// <param name="workspaceId">The workspace.</param>
    /// <returns>The applications in that workspace.</returns>
    public static IReadOnlyList<ReportWorkspace> OpenedBy(int workspaceId) =>
        [new(typeof(ContentHubApplication), workspaceId), new(typeof(FormsApplication), workspaceId)];

    /// <summary>Tells whether someone can view a workspace in one of the applications.</summary>
    /// <param name="workspaceId">The workspace. For one that no longer exists only administrators get true.</param>
    /// <param name="canView">Tells whether they may view a workspace in an application.</param>
    /// <returns>True when they can.</returns>
    public static async Task<bool> CanView(int workspaceId, Func<ReportWorkspace, Task<bool>> canView)
    {
        foreach (var access in OpenedBy(workspaceId))
        {
            if (await canView(access))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Decides whether a user, signed in or not, can open a dashboard, including the permission of the Dashboards application.</summary>
    /// <param name="audience">What each user may see.</param>
    /// <param name="store">Reads the dashboard's views and who can see them.</param>
    /// <param name="userId">The user.</param>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>True when the user can open it.</returns>
    public static async Task<bool> CanOpen(IDashboardAudience audience, ITileStore store, int userId, StoredDashboard dashboard, CancellationToken cancellationToken) =>
        (await SheetsOf(audience, store, userId, dashboard, cancellationToken)).CanOpen;

    /// <summary>Finds what a user, signed in or not, can see of a dashboard.</summary>
    /// <param name="audience">What each user may see.</param>
    /// <param name="store">Reads the dashboard's views and who can see them.</param>
    /// <param name="userId">The user.</param>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <param name="views">The dashboard's views with unsaved changes; null for the saved ones.</param>
    /// <returns>What they can see; nothing without the permission of the Dashboards application.</returns>
    public static async Task<DashboardSheets> SheetsOf(IDashboardAudience audience, ITileStore store, int userId, StoredDashboard dashboard,
        CancellationToken cancellationToken, IReadOnlyList<StoredView>? views = null) =>
        audience.HasPermission(userId, SystemPermissions.VIEW)
            ? await DashboardSheets.Find(store, dashboard, userId, permission => Task.FromResult(audience.HasPermission(userId, permission)),
                workspace => Task.FromResult(audience.CanView(userId, workspace)), cancellationToken, views)
            : DashboardSheets.None;

    /// <summary>Reads a dashboard the user can see the whole of. Only such a dashboard can be edited, moved or deleted, by a user with the permission for it.</summary>
    /// <param name="dashboardId">The dashboard's ID, from the client.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The dashboard; null when it doesn't exist or the user can't see the whole of it.</returns>
    public async Task<StoredDashboard?> FindWhole(int dashboardId, CancellationToken cancellationToken) =>
        await store.FindDashboard(dashboardId, cancellationToken) is { } dashboard && (await SheetsOf(dashboard, cancellationToken)).Whole ? dashboard : null;

    /// <summary>Tells whether the user would see the whole dashboard if other people could.</summary>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="audience">Who could see the whole of it.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>True when they would.</returns>
    public async Task<bool> WouldSeeWhole(int dashboardId, SheetAudience audience, CancellationToken cancellationToken) =>
        await store.FindDashboard(dashboardId, cancellationToken) is { } dashboard
        && (await SheetsOf(dashboard with { Audience = audience }, cancellationToken)).Whole;

    /// <summary>Reads a dashboard the user can open.</summary>
    /// <param name="dashboardId">The dashboard's ID, from the client.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The dashboard; null when it doesn't exist or the user can't open it.</returns>
    public async Task<StoredDashboard?> Find(int dashboardId, CancellationToken cancellationToken) =>
        await store.FindDashboard(dashboardId, cancellationToken) is { } dashboard && (await SheetsOf(dashboard, cancellationToken)).CanOpen ? dashboard : null;

    /// <summary>Reads every dashboard the user can open.</summary>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The dashboards by display name, each with the number of its tiles that are on what the user can see.</returns>
    public async Task<IReadOnlyList<(StoredDashboard Dashboard, int TileCount)>> List(CancellationToken cancellationToken)
    {
        var visible = new List<(StoredDashboard Dashboard, int TileCount)>();
        foreach (var item in await store.ListDashboards(cancellationToken))
        {
            var sheets = await SheetsOf(item.Dashboard, cancellationToken);
            if (sheets.CanOpen)
            {
                visible.Add(sheets.Whole ? item : item with { TileCount = sheets.Views.SelectMany(view => view.Places).DistinctBy(place => place.TileId).Count() });
            }
        }

        return visible;
    }

    /// <summary>Reads the workspaces the user can put a dashboard in.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The workspaces by display name.</returns>
    public async Task<IReadOnlyList<StoredWorkspace>> ListWorkspaces(CancellationToken cancellationToken)
    {
        var viewable = new List<StoredWorkspace>();
        foreach (var workspace in await store.ListWorkspaces(cancellationToken))
        {
            if (await CanView(workspace.Id, permissions.CanView))
            {
                viewable.Add(workspace);
            }
        }

        return viewable;
    }

    /// <summary>Finds what the user can see of a dashboard.</summary>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>What they can see. All views are given only to those who can see each: the permission to edit isn't asked for here.</returns>
    private async Task<DashboardSheets> SheetsOf(StoredDashboard dashboard, CancellationToken cancellationToken) =>
        await DashboardSheets.Find(store, dashboard, (await users.Get())?.UserID ?? 0, _ => Task.FromResult(false), permissions.CanView, cancellationToken);
}
