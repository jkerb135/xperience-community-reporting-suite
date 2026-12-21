using CMS.Workspaces;

using Kentico.Xperience.Admin.Base;

namespace XperienceCommunity.Reporting.Admin;

/// <summary>Checks the workspaces tiles read from against the signed-in user.</summary>
internal static class WorkspacePermissionEvaluatorExtensions
{
    /// <summary>Tells whether the current user may view an application's data in a workspace.</summary>
    /// <param name="permissions">Kentico's evaluator.</param>
    /// <param name="workspace">The application and workspace.</param>
    /// <returns>True when the user has the application's View permission there.</returns>
    public static async Task<bool> CanView(this IWorkspacePermissionEvaluator permissions, ReportWorkspace workspace) =>
        (await permissions.Evaluate(WorkspaceDataPermissions.VIEW, workspace.ApplicationType, workspace.WorkspaceId)).Succeeded;
}
