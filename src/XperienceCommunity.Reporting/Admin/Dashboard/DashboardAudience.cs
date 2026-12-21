using System.Reflection;

using CMS;
using CMS.Core;
using CMS.DataEngine;
using CMS.Membership;
using CMS.Membership.Internal;
using CMS.Workspaces;
using CMS.Workspaces.Internal;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.UIPages;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// Reads users and their access from Kentico. Uses Kentico's internal evaluators, the only ones that take another user than the signed-in
/// one, so they are used only where nobody is signed in or another user is asked about.
/// </summary>
/// <param name="users">Reads users.</param>
/// <param name="roles">Reads roles.</param>
/// <param name="workspaces">Reads workspace names.</param>
/// <param name="permissions">Evaluates application permissions of a user.</param>
/// <param name="workspacePermissions">Evaluates workspace permissions of a user.</param>
/// <param name="localization">Resolves names given as resource strings.</param>
internal sealed class DashboardAudience(
    IInfoProvider<UserInfo> users,
    IInfoProvider<RoleInfo> roles,
    IInfoProvider<WorkspaceInfo> workspaces,
    IApplicationPermissionEvaluator permissions,
    IWorkspaceDataPermissionEvaluator workspacePermissions,
    ILocalizationService localization) : IDashboardAudience
{
    private Dictionary<int, UserInfo> listed = [];

    /// <inheritdoc />
    public async Task<IReadOnlyList<AudienceUser>> ListUsers(CancellationToken cancellationToken)
    {
        listed = (await users.Get()
                .WhereTrue(nameof(UserInfo.UserEnabled))
                .WhereTrue(nameof(UserInfo.UserAdministrationAccess))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .ToDictionary(user => user.UserID);
        return [.. listed.Values.Select(user => new AudienceUser(user.UserID, Name(user), user.IsAdministrator(), user.Email))];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ViewPerson>> ListRoles(CancellationToken cancellationToken) =>
        [.. (await roles.Get().GetEnumerableTypedResultAsync(cancellationToken: cancellationToken)).Select(role => new ViewPerson(role.RoleID, role.RoleDisplayName))];

    /// <inheritdoc />
    public bool HasPermission(int userId, string permission) => Evaluate(userId, DashboardsApplication.IDENTIFIER, permission);

    /// <inheritdoc />
    public bool CanView(int userId, ReportWorkspace workspace) =>
        workspacePermissions.EvaluateApplicationPermission(WorkspaceDataPermissions.VIEW, Application(workspace).Identifier, workspace.WorkspaceId, listed[userId]);

    /// <inheritdoc />
    public bool CanOpenUsers(int userId) => Evaluate(userId, UsersApplication.IDENTIFIER, SystemPermissions.VIEW);

    /// <inheritdoc />
    public string Describe(string permission)
    {
        // A site can declare permissions of its own on the application with page extenders.
        var declaring = AssemblyDiscoveryHelper.GetAssemblies(discoverableOnly: true)
            .SelectMany(assembly => assembly.GetCustomAttributes<PageExtenderAttribute>())
            .Select(extender => extender.ExtenderType)
            .Where(typeof(PageExtender<DashboardsApplication>).IsAssignableFrom)
            .Prepend(typeof(DashboardsApplication));
        var name = declaring.SelectMany(type => type.GetCustomAttributes<UIPermissionAttribute>())
            .FirstOrDefault(declared => declared.Name == permission)?.DisplayName;
        return $"“{(string.IsNullOrEmpty(name) ? permission : localization.LocalizeString(name))}” for Dashboards";
    }

    /// <inheritdoc />
    public string Describe(ReportWorkspace workspace) =>
        $"“View” for {localization.LocalizeString(Application(workspace).Name)} in the workspace “{workspaces.Get(workspace.WorkspaceId)?.WorkspaceDisplayName ?? "(deleted)"}”";

    /// <summary>Finds how an application is registered in the administration.</summary>
    /// <param name="workspace">The application and workspace.</param>
    /// <returns>The registration.</returns>
    /// <exception cref="InvalidOperationException">When the type isn't a registered application.</exception>
    private static UIApplicationAttribute Application(ReportWorkspace workspace) =>
        workspace.ApplicationType.Assembly.GetCustomAttributes<UIApplicationAttribute>().FirstOrDefault(application => application.Type == workspace.ApplicationType)
            ?? throw new InvalidOperationException($"{workspace.ApplicationType} isn't registered as an application in its own assembly.");

    /// <summary>Gives the name to show for a user: the full name with the user name, or the user name alone.</summary>
    /// <param name="user">The user.</param>
    /// <returns>The name.</returns>
    private static string Name(UserInfo user) =>
        $"{user.FirstName} {user.LastName}".Trim() is { Length: > 0 } fullName ? $"{fullName} ({user.UserName})" : user.UserName;

    /// <summary>Asks Kentico whether a listed user has an application permission.</summary>
    /// <param name="userId">The user's ID.</param>
    /// <param name="application">The application's identifier.</param>
    /// <param name="permission">The permission's name.</param>
    /// <returns>True when granted.</returns>
    private bool Evaluate(int userId, string application, string permission) =>
        permissions.Evaluate(new ApplicationPermissionEvaluationContext { ApplicationName = application, PermissionName = permission, User = listed[userId] });
}
