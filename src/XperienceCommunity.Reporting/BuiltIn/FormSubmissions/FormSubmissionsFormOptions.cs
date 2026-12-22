using CMS.DataEngine;
using CMS.OnlineForms;
using CMS.Workspaces;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Lists the forms for a Forms setting to choose from: those the user can view, or every form when nobody is signed in, as for the local MCP server.</summary>
/// <param name="forms">Reads Form Builder forms.</param>
/// <param name="users">Gives the signed-in user.</param>
/// <param name="permissions">Evaluates the user's access to the forms' workspaces.</param>
internal sealed class FormSubmissionsFormOptions(IInfoProvider<BizFormInfo> forms, IAuthenticatedUserAccessor users, IWorkspacePermissionEvaluator permissions)
    : CodeNameOptions<BizFormInfo>(forms)
{
    /// <summary>Picks the forms the user can view.</summary>
    /// <param name="all">Every form.</param>
    /// <returns>The forms; every form when nobody is signed in.</returns>
    protected override async Task<List<BizFormInfo>> Offered(List<BizFormInfo> all)
    {
        if (await users.Get() is null)
        {
            return all;
        }

        var viewable = new HashSet<int>();
        foreach (int workspaceId in all.Select(form => form.FormWorkspaceID).Distinct())
        {
            if ((await permissions.Evaluate(WorkspaceDataPermissions.VIEW, typeof(FormsApplication), workspaceId)).Succeeded)
            {
                viewable.Add(workspaceId);
            }
        }

        return [.. all.Where(form => viewable.Contains(form.FormWorkspaceID))];
    }
}
