using System.Globalization;

using CMS.Membership;

using Kentico.Xperience.Admin.Base.Authentication;
using Kentico.Xperience.Admin.Base.UIPages;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// Decides which dashboards the signed-in user can open: those they can see the whole of, or a view of.
/// Every page of a dashboard asks it before anything else. The permissions of the Dashboards application are checked separately.
/// </summary>
/// <param name="store">Reads dashboards and workspaces.</param>
/// <param name="permissions">Evaluates the user's access to a workspace; administrators have access to all.</param>
/// <param name="users">Gives the signed-in user.</param>
internal sealed class DashboardAccess(ITileStore store, WorkspaceAccess permissions, IAuthenticatedUserAccessor users)
{
    /// <summary>Answers for a dashboard that is gone and, so that nobody can find out which dashboards exist, for one the user can't open.</summary>
    internal static string MissingMessage => ReportingText.Get("dashboards.missing");

    /// <summary>Answers for a workspace value the user can't pick.</summary>
    internal static string PickWorkspaceMessage => ReportingText.Get("dashboards.pickworkspace");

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
            ? await DashboardSheets.Find(store, dashboard, ReportViewer.InAudience(audience, userId), cancellationToken, views)
            : DashboardSheets.None;

    /// <summary>Reads a dashboard the user can see the whole of. Only such a dashboard can be edited, moved or deleted, by a user with the permission for it.</summary>
    /// <param name="dashboardId">The dashboard's ID, from the client.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The dashboard; null when it doesn't exist or the user can't see the whole of it.</returns>
    public async Task<StoredDashboard?> FindWhole(int dashboardId, CancellationToken cancellationToken) =>
        await store.FindDashboard(dashboardId, cancellationToken) is { } dashboard && (await SheetsOf(dashboard, cancellationToken)).Whole ? dashboard : null;

    /// <summary>Tells whether the user would see the whole dashboard if other people could.</summary>
    /// <param name="dashboard">The dashboard, saved or about to be created.</param>
    /// <param name="audience">Who could see the whole of it.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>True when they would.</returns>
    public async Task<bool> WouldSeeWhole(StoredDashboard dashboard, SheetAudience audience, CancellationToken cancellationToken) =>
        (await SheetsOf(dashboard with { Audience = audience }, cancellationToken)).Whole;

    /// <summary>Gives who can see a new dashboard until someone chooses: the user who creates it, and administrators.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The audience; without people when the user is an administrator, who sees every dashboard anyway and can't be chosen.</returns>
    public async Task<SheetAudience> OnlyUser(CancellationToken cancellationToken)
    {
        int userId = await ReportViewer.SignedInId(users);
        return new SheetAudience(true, [], await store.IsAdministrator(userId, cancellationToken) ? [] : [userId]);
    }

    /// <summary>Reads a dashboard the user can open.</summary>
    /// <param name="dashboardId">The dashboard's ID, from the client.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The dashboard; null when it doesn't exist or the user can't open it.</returns>
    public async Task<StoredDashboard?> Find(int dashboardId, CancellationToken cancellationToken) =>
        await store.FindDashboard(dashboardId, cancellationToken) is { } dashboard && (await SheetsOf(dashboard, cancellationToken)).CanOpen ? dashboard : null;

    /// <summary>Reads every dashboard the user can open.</summary>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The dashboards by display name, each with the number of its tiles that are on what the user can see, and whether that is the whole dashboard.</returns>
    public async Task<IReadOnlyList<(StoredDashboard Dashboard, int TileCount, bool IsWhole)>> List(CancellationToken cancellationToken)
    {
        var visible = new List<(StoredDashboard Dashboard, int TileCount, bool IsWhole)>();
        foreach (var (dashboard, tileCount) in await store.ListDashboards(cancellationToken))
        {
            var sheets = await SheetsOf(dashboard, cancellationToken);
            if (sheets.CanOpen)
            {
                visible.Add((dashboard, sheets.Whole ? tileCount : sheets.Views.SelectMany(view => view.Places).DistinctBy(place => place.TileId).Count(), sheets.Whole));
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

    /// <summary>Finds a workspace the user picked in a dialog, among those they can put a dashboard in.</summary>
    /// <param name="value">The drop-down's value, from the client: a workspace's ID, or "0" to share the dashboard.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>Whether the value is one the user may pick, and the workspace's ID; null for a shared dashboard.</returns>
    public async Task<(bool Found, int? WorkspaceId)> FindWorkspace(string? value, CancellationToken cancellationToken)
    {
        if (value == "0")
        {
            return (true, null);
        }

        var workspace = (await ListWorkspaces(cancellationToken)).FirstOrDefault(workspace => workspace.Id.ToString(CultureInfo.InvariantCulture) == value);
        return (workspace is not null, workspace?.Id);
    }

    /// <summary>
    /// Copies a dashboard the user can see the whole of, with its tiles, default range, audience and views, into a workspace they can pick. Subscriptions
    /// and drafts stay with the original. Writes to the database in one transaction.
    /// </summary>
    /// <param name="dashboardId">The dashboard's ID, from the client.</param>
    /// <param name="name">The copy's name; empty for the original's name followed by " (copy)".</param>
    /// <param name="workspace">The drop-down's value for the copy's workspace, from the client.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <returns>The copy's ID, or why there is none: <see cref="MissingMessage"/> for a dashboard the user can't see the whole of.</returns>
    public async Task<(int? Id, string? Problem)> Clone(int dashboardId, string? name, string? workspace, CancellationToken cancellationToken)
    {
        if (await FindWhole(dashboardId, cancellationToken) is not { } original)
        {
            return (null, MissingMessage);
        }

        var (found, workspaceId) = await FindWorkspace(workspace, cancellationToken);
        if (!found)
        {
            return (null, PickWorkspaceMessage);
        }

        // The copy gets a code name of its own; the tiles keep their IDs only to link them to the copied views.
        string displayName = string.IsNullOrWhiteSpace(name) ? ReportingText.Get("dashboards.copyname", original.DisplayName) : name.Trim();
        var copy = original with { CodeName = string.Empty, DisplayName = displayName[..Math.Min(displayName.Length, DashboardInfo.DisplayNameMaxLength)], WorkspaceId = workspaceId };
        int id = await store.AddDashboard(copy, await store.List(dashboardId, cancellationToken), await store.ListViews(dashboardId, cancellationToken), cancellationToken);
        return (id, null);
    }

    /// <summary>Finds what the user can see of a dashboard.</summary>
    /// <param name="dashboard">The dashboard.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>What they can see. All views are given only to those who can see each: the permission to edit isn't asked for here.</returns>
    private async Task<DashboardSheets> SheetsOf(StoredDashboard dashboard, CancellationToken cancellationToken) =>
        // Answers false for every permission, because the only one asked for is the one to edit, which would add views the user can't see.
        await DashboardSheets.Find(store, dashboard, await ReportViewer.SignedIn(users, permissions, hasPermission: _ => Task.FromResult(false)), cancellationToken);
}
