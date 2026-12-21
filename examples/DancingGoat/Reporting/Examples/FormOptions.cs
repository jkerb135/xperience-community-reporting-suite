#nullable enable

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

using CMS.DataEngine;
using CMS.OnlineForms;

using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;
using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace DancingGoat.Reporting.Examples;

/// <summary>Lists the Form Builder forms the user can view for a Form drop-down.</summary>
/// <param name="forms">Reads Form Builder forms.</param>
/// <param name="users">Gives the signed-in user.</param>
/// <param name="permissions">Evaluates the user's access to the forms' workspaces.</param>
public sealed class FormOptions(IInfoProvider<BizFormInfo> forms, IAuthenticatedUserAccessor users, IWorkspacePermissionEvaluator permissions)
    : IDropDownOptionsProvider
{
    /// <summary>Gives one option per form, by display name. Reads the database.</summary>
    /// <returns>The options; each value is the form's ID.</returns>
    public async Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        (await forms.ListViewable(users, permissions))
            .Select(form => new DropDownOptionItem { Value = form.FormID.ToString(CultureInfo.InvariantCulture), Text = form.FormDisplayName });

    /// <summary>Finds the form chosen in the drop-down. Reads the database.</summary>
    /// <param name="forms">Reads Form Builder forms.</param>
    /// <param name="value">The chosen option's value.</param>
    /// <returns>The form, or null when none is chosen or the form was deleted.</returns>
    public static BizFormInfo? Find(IInfoProvider<BizFormInfo> forms, string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? forms.Get(id) : null;
}
