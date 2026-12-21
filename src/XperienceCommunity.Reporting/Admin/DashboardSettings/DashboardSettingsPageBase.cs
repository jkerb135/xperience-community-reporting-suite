using System.Globalization;

using CMS.DataEngine;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.Forms.Internal;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>Creates or edits a dashboard's name and default range. A new dashboard belongs to the switcher's workspace. A new dashboard opens; an edited one stays on its settings.</summary>
/// <param name="formItems">Builds the form from the model.</param>
/// <param name="formData">Binds submitted values to the model.</param>
/// <param name="dashboards">Reads and saves dashboards.</param>
/// <param name="access">Tells which dashboards and workspaces the user can open.</param>
/// <param name="links">Builds the dashboard page's path.</param>
internal abstract class DashboardSettingsPageBase(
    IFormItemCollectionProvider formItems,
    IFormDataBinder formData,
    IInfoProvider<DashboardInfo> dashboards,
    DashboardAccess access,
    IPageLinkGenerator links) : ModelEditPage<DashboardSettingsModel>(formItems, formData)
{
    private DashboardSettingsModel? model;

    /// <summary>Gets or sets the switcher's workspace ID, from the URL.</summary>
    [PageParameter(typeof(IntPageModelBinder), typeof(DashboardsWorkspacePage))]
    public int WorkspaceId { get; set; }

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

    /// <summary>An edited dashboard must exist and the user must be able to see the whole of it. Kentico asks before every command too.</summary>
    /// <returns>Invalid otherwise, with the same message for both.</returns>
    public override async Task<PageValidationResult> ValidatePage() =>
        DashboardId is { } id && await access.FindWhole(id, CancellationToken.None) is null
            ? new PageValidationResult { IsValid = false, ErrorMessageKey = DashboardAccess.MissingMessage }
            : new PageValidationResult { IsValid = true };

    /// <inheritdoc />
    protected override async Task<ICommandResponse> ProcessFormData(DashboardSettingsModel model, ICollection<IFormItem> formItems)
    {
        // A new dashboard goes into the workspace in the URL, so the user must be able to view it.
        if (DashboardId is null && WorkspaceId != DashboardsWorkspacePage.All
            && (await access.ListWorkspaces(CancellationToken.None)).All(workspace => workspace.Id != WorkspaceId))
        {
            return await Refuse(formItems, DashboardsWorkspacePage.MissingMessage);
        }

        // Read again, so a dashboard deleted while the form was open isn't created again.
        var dashboard = DashboardId is { } id ? dashboards.Get(id) : new DashboardInfo();
        if (dashboard is null)
        {
            return await Refuse(formItems, DashboardAccess.MissingMessage);
        }

        dashboard.DashboardDisplayName = model.Name.Trim();
        dashboard.DashboardDefaultRangeDays = int.Parse(model.DefaultRange, CultureInfo.InvariantCulture);
        if (DashboardId is null)
        {
            dashboard.DashboardWorkspaceID = WorkspaceId;
            // The code name names the dashboard's continuous integration file; Kentico makes it unique.
            dashboard.Generalized.EnsureCodeName();
        }

        dashboards.Set(dashboard);
        var parameters = new PageParameterValues { { typeof(DashboardsWorkspacePage), WorkspaceId }, { typeof(DashboardSectionPage), dashboard.DashboardID } };
        // The breadcrumbs belong to the parent page and show the name, so all templates are fetched again after a rename too.
        return DashboardId is null
            ? NavigateTo(links.GetPath<DashboardPage>(parameters), refetchAllTemplates: true).AddSuccessMessage("Dashboard created.")
            : NavigateTo(links.GetPath<DashboardEditPage>(parameters), refetchAllTemplates: true).AddSuccessMessage("Dashboard saved.");
    }

    /// <summary>Refuses a save: the form stays open with its values and shows the message.</summary>
    /// <param name="formItems">The form items.</param>
    /// <param name="message">Why the save was refused.</param>
    /// <returns>The response.</returns>
    private async Task<ICommandResponse> Refuse(ICollection<IFormItem> formItems, string message) =>
        ResponseFrom(new FormSubmissionResult(FormSubmissionStatus.ValidationFailure) { Items = await formItems.OnlyVisible().GetClientProperties() })
            .AddErrorMessage(message);
}
