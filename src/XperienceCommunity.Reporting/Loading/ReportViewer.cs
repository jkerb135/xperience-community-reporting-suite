using Kentico.Xperience.Admin.Base.Authentication;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Admin.Dashboard;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Who asks for a dashboard's data, and what they may see: the signed-in user, a user who gets it by email, or the developer's local assistant.</summary>
/// <param name="userId">The person's user ID; null only for the developer's local assistant.</param>
/// <param name="hasPermission">Tells whether the person has a permission of the dashboards application.</param>
/// <param name="canView">Tells whether the person may view the data of a workspace.</param>
/// <param name="hasApplicationPermission">Tells whether the person has a permission of any application; null for someone who gets no single records.</param>
internal sealed class ReportViewer(int? userId, Func<string, Task<bool>> hasPermission, Func<ReportWorkspace, Task<bool>> canView,
    Func<string, string, IReadOnlyList<ReportWorkspace>, Task<bool>>? hasApplicationPermission = null)
{
    /// <summary>
    /// Gets the person's user ID. Null is the developer's local assistant, which sees every view and has no limits. 0 is nobody's: a request
    /// without a signed-in user is checked like any other person, so it must never become null.
    /// </summary>
    public int? UserId { get; } = userId;

    /// <summary>Gets what tells whether the person has a permission of the dashboards application, by the permission's name.</summary>
    public Func<string, Task<bool>> HasPermission { get; } = hasPermission ?? throw new ArgumentNullException(nameof(hasPermission));

    /// <summary>Gets what tells whether the person may view the data of a workspace.</summary>
    public Func<ReportWorkspace, Task<bool>> CanView { get; } = canView ?? throw new ArgumentNullException(nameof(canView));

    /// <summary>
    /// Gets what tells whether the person has a permission of any application, by the application's identifier, the permission's name and the workspaces
    /// the tile reads. Null for everyone but the signed-in user, so no email or assistant ever gets single records.
    /// </summary>
    public Func<string, string, IReadOnlyList<ReportWorkspace>, Task<bool>>? HasApplicationPermission { get; } = hasApplicationPermission;

    /// <summary>
    /// Gets the dashboard's tiles with the person's unsaved changes, whose data gives the choices of filters while they edit it; null for everyone else,
    /// who gets those of the saved tiles.
    /// </summary>
    public IReadOnlyList<StoredTile>? EditedTiles { get; private init; }

    /// <summary>Gives the same person while they edit a dashboard.</summary>
    /// <param name="tiles">The dashboard's tiles with their unsaved changes.</param>
    /// <returns>The person.</returns>
    public ReportViewer Editing(IReadOnlyList<StoredTile> tiles) => new(UserId, HasPermission, CanView, HasApplicationPermission) { EditedTiles = tiles };

    /// <summary>Gets the person as filters see them. The local assistant has the user ID 0 there, so test <see cref="UserId"/> to tell it apart.</summary>
    public ReportFilterContext FilterContext => new(UserId ?? 0, CanView) { Viewer = this };

    /// <summary>Gives the signed-in user, with their own access to workspaces.</summary>
    /// <param name="users">Gives the signed-in user.</param>
    /// <param name="workspaces">Evaluates the user's access to workspaces.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <returns>The user; one with the ID 0 when nobody is signed in.</returns>
    public static async Task<ReportViewer> SignedIn(IAuthenticatedUserAccessor users, WorkspaceAccess workspaces, Func<string, Task<bool>> hasPermission) =>
        new(await SignedInId(users), hasPermission, workspaces.CanView, workspaces.HasPermission);

    /// <summary>Gives the signed-in user's ID.</summary>
    /// <param name="users">Gives the signed-in user.</param>
    /// <returns>The ID; 0, which is nobody's, without a user.</returns>
    public static async Task<int> SignedInId(IAuthenticatedUserAccessor users) => (await users.Get())?.UserID ?? 0;

    /// <summary>Gives a user of the administration, signed in or not, with the access the audience knows of.</summary>
    /// <param name="audience">What each user may see.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The user.</returns>
    public static ReportViewer InAudience(IDashboardAudience audience, int userId) =>
        new(userId, permission => Task.FromResult(audience.HasPermission(userId, permission)), workspace => audience.CanView(userId, workspace));
}
