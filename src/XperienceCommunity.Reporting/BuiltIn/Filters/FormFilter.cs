using CMS.DataEngine;
using CMS.OnlineForms;

using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportFilter<FormFilter>(ReportingFilters.Form, "{$xperiencecommunity.reporting.filters.form.displayname$}")]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Narrows form submission tiles to one Form Builder form, offering only the forms the person may view. Derive from it to limit what a person may see.</summary>
/// <param name="forms">Reads Form Builder forms.</param>
public class FormFilter(IInfoProvider<BizFormInfo> forms) : ReportFilter
{
    /// <summary>Gives one choice per form in a workspace the person may view. Reads the database.</summary>
    /// <param name="context">Who the choices are for.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The choices by display name; each value is the form's code name, the same on every environment.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken)
    {
        var all = (await forms.Get()
                .Columns(nameof(BizFormInfo.FormName), nameof(BizFormInfo.FormDisplayName), nameof(BizFormInfo.FormWorkspaceID))
                .OrderBy(nameof(BizFormInfo.FormDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .ToList();

        // Asked once per workspace, not per form.
        var viewable = new HashSet<int>();
        foreach (int workspaceId in all.Select(form => form.FormWorkspaceID).Distinct())
        {
            if (await context.CanView(new ReportWorkspace(typeof(FormsApplication), workspaceId)))
            {
                viewable.Add(workspaceId);
            }
        }

        return [.. all.Where(form => viewable.Contains(form.FormWorkspaceID)).Select(form => new ReportFilterOption(form.FormName, form.FormDisplayName))];
    }
}
