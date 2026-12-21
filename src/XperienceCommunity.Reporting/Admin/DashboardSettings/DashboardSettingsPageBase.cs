using System.Globalization;

using CMS.DataEngine;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.Forms.Internal;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>Creates or edits a dashboard's name and default range. A new dashboard opens; an edited one stays on its settings.</summary>
/// <param name="formItems">Builds the form from the model.</param>
/// <param name="formData">Binds submitted values to the model.</param>
/// <param name="dashboards">Reads and saves dashboards.</param>
/// <param name="links">Builds the dashboard page's path.</param>
internal abstract class DashboardSettingsPageBase(
    IFormItemCollectionProvider formItems,
    IFormDataBinder formData,
    IInfoProvider<DashboardInfo> dashboards,
    IPageLinkGenerator links) : ModelEditPage<DashboardSettingsModel>(formItems, formData)
{
    private DashboardSettingsModel? model;

    /// <summary>Gets the edited dashboard's ID, or null on the create page.</summary>
    protected abstract int? DashboardId { get; }

    /// <inheritdoc />
    protected override DashboardSettingsModel Model => model ??= DashboardId is { } id && dashboards.Get(id) is { } dashboard
        ? new DashboardSettingsModel
        {
            Name = dashboard.DashboardDisplayName,
            DefaultRange = dashboard.DashboardDefaultRangeDays.ToString(CultureInfo.InvariantCulture),
        }
        : new DashboardSettingsModel();

    /// <summary>An edited dashboard must exist.</summary>
    /// <returns>Invalid when it doesn't.</returns>
    public override Task<PageValidationResult> ValidatePage() =>
        Task.FromResult(DashboardId is { } id && dashboards.Get(id) is null
            ? new PageValidationResult { IsValid = false, ErrorMessageKey = "This dashboard no longer exists." }
            : new PageValidationResult { IsValid = true });

    /// <inheritdoc />
    protected override async Task<ICommandResponse> ProcessFormData(DashboardSettingsModel model, ICollection<IFormItem> formItems)
    {
        // Read again, so a dashboard deleted while the form was open isn't created again.
        var dashboard = DashboardId is { } id ? dashboards.Get(id) : new DashboardInfo();
        if (dashboard is null)
        {
            return ResponseFrom(new FormSubmissionResult(FormSubmissionStatus.ValidationFailure) { Items = await formItems.OnlyVisible().GetClientProperties() })
                .AddErrorMessage("This dashboard no longer exists.");
        }

        dashboard.DashboardDisplayName = model.Name.Trim();
        dashboard.DashboardDefaultRangeDays = int.Parse(model.DefaultRange, CultureInfo.InvariantCulture);
        if (DashboardId is null)
        {
            // The code name names the dashboard's continuous integration file; Kentico makes it unique.
            dashboard.Generalized.EnsureCodeName();
        }

        dashboards.Set(dashboard);
        var parameters = new PageParameterValues { { typeof(DashboardSectionPage), dashboard.DashboardID } };
        // The breadcrumbs belong to the parent page and show the name, so all templates are fetched again after a rename too.
        return DashboardId is null
            ? NavigateTo(links.GetPath<DashboardPage>(parameters), refetchAllTemplates: true).AddSuccessMessage("Dashboard created.")
            : NavigateTo(links.GetPath<DashboardEditPage>(parameters), refetchAllTemplates: true).AddSuccessMessage("Dashboard saved.");
    }
}
