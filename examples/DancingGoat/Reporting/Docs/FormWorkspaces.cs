#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using CMS.DataEngine;
using CMS.OnlineForms;
using CMS.Workspaces;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using XperienceCommunity.Reporting;

namespace DancingGoat.Reporting.Docs;

// docs:start form-workspaces
/// <summary>Keeps the forms of a workspace to the users who can view its forms.</summary>
public static class FormWorkspaces
{
    /// <summary>Names the workspace a tile about a form reads from.</summary>
    /// <param name="form">The chosen form, or null when none is chosen or it was deleted.</param>
    /// <returns>The form's workspace in the Forms application; none without a form.</returns>
    public static IReadOnlyList<ReportWorkspace> GetWorkspaces(this BizFormInfo? form) =>
        form is null ? [] : [new ReportWorkspace(typeof(FormsApplication), form.FormWorkspaceID)];

    /// <summary>Lists the forms to offer in a Form drop-down, by display name. Reads the database.</summary>
    /// <param name="forms">Reads Form Builder forms.</param>
    /// <param name="users">Gives the signed-in user.</param>
    /// <param name="permissions">Evaluates that user's access to a workspace.</param>
    /// <returns>The forms the user can view; every form when nobody is signed in, as for the local MCP server.</returns>
    public static async Task<IEnumerable<BizFormInfo>> ListViewable(this IInfoProvider<BizFormInfo> forms, IAuthenticatedUserAccessor users,
        IWorkspacePermissionEvaluator permissions)
    {
        var all = (await forms.Get().OrderBy(nameof(BizFormInfo.FormDisplayName)).GetEnumerableTypedResultAsync()).ToList();
        if (await users.Get() is null)
        {
            return all;
        }

        var viewable = new HashSet<int>();
        foreach (var workspaceId in all.Select(form => form.FormWorkspaceID).Distinct())
        {
            if ((await permissions.Evaluate(WorkspaceDataPermissions.VIEW, typeof(FormsApplication), workspaceId)).Succeeded)
            {
                viewable.Add(workspaceId);
            }
        }

        return all.Where(form => viewable.Contains(form.FormWorkspaceID));
    }
}
// docs:end form-workspaces
