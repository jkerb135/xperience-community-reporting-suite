using CMS.DataEngine;
using CMS.OnlineForms;

using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportFilter<FormFilter>(ReportingFilters.Form, "{$xperiencecommunity.reporting.filters.form.displayname$}")]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Narrows form submission tiles to one or more Form Builder forms. Derive from it to limit what a person may see.</summary>
/// <param name="forms">Reads Form Builder forms.</param>
public class FormFilter(IInfoProvider<BizFormInfo> forms) : ReportFilter
{
    /// <summary>Gives one choice per form. Reads the database.</summary>
    /// <param name="context">Not used: totals count every form for everyone who can see a dashboard, so everyone gets the same choices.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The choices by display name; each value is the form's code name, the same on every environment.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        [.. (await forms.Get()
                .Columns(nameof(BizFormInfo.FormName), nameof(BizFormInfo.FormDisplayName))
                .OrderBy(nameof(BizFormInfo.FormDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(form => new ReportFilterOption(form.FormName, form.FormDisplayName))];

    /// <summary>Names the workspaces of the chosen forms. Reads the database.</summary>
    /// <param name="values">The forms' code names.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The workspaces; none when the forms were deleted.</returns>
    public override async Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(IReadOnlyList<string> values, CancellationToken cancellationToken) =>
        [.. (await forms.Get()
                .Columns(nameof(BizFormInfo.FormWorkspaceID))
                .WhereIn(nameof(BizFormInfo.FormName), [.. values])
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(form => form.FormWorkspaceID).Distinct().Select(workspaceId => new ReportWorkspace(typeof(FormsApplication), workspaceId))];
}
