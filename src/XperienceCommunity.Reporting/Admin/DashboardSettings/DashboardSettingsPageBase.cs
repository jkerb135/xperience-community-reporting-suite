using System.Globalization;

using CMS.DataEngine;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.Forms.Internal;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>Creates or edits a dashboard's name, default range and who can see it, and on an existing dashboard who can see each view. A new dashboard belongs to the switcher's workspace. A new dashboard opens; an edited one stays on its settings.</summary>
/// <param name="formItems">Builds the form from the model.</param>
/// <param name="formData">Binds submitted values to the model.</param>
/// <param name="dashboards">Reads and saves dashboards.</param>
/// <param name="access">Tells which dashboards and workspaces the user can open.</param>
/// <param name="links">Builds the dashboard page's path.</param>
/// <param name="tiles">Reads and saves what belongs to a dashboard.</param>
/// <param name="accessFields">Builds and reads the fields that tell who can see the dashboard and its views.</param>
/// <param name="permissions">Evaluates the permission to choose who can see it.</param>
internal abstract class DashboardSettingsPageBase(
    IFormItemCollectionProvider formItems,
    IFormDataBinder formData,
    IInfoProvider<DashboardInfo> dashboards,
    DashboardAccess access,
    IPageLinkGenerator links,
    ITileStore tiles,
    AccessFields accessFields,
    IUIPermissionEvaluator permissions) : ModelEditPage<DashboardSettingsModel>(formItems, formData)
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

    /// <summary>
    /// Builds the form. The fields that tell who can see the dashboard and its views come last, and only for a user who may choose that.
    /// </summary>
    /// <returns>The form items.</returns>
    protected override async Task<ICollection<IFormItem>> GetFormItems()
    {
        var items = await base.GetFormItems();
        if ((await permissions.Evaluate(ReportingPermissions.ManageAccess)).Succeeded)
        {
            var saved = DashboardId is { } edited ? await tiles.FindDashboard(edited, CancellationToken.None) : null;
            var views = saved is null ? [] : await tiles.ListViews(saved.Id, CancellationToken.None);
            items = [.. items, .. await accessFields.Build(saved?.Audience ?? await access.OnlyUser(CancellationToken.None), views, CancellationToken.None)];
        }

        return items;
    }

    /// <summary>Saves after Kentico's rules passed. Binds only the model's own fields to it.</summary>
    /// <param name="args">The submitted form.</param>
    /// <param name="items">The form items with their submitted values.</param>
    /// <param name="formFieldValueProvider">The submitted values.</param>
    /// <returns>What <see cref="ProcessFormData"/> answers.</returns>
    protected override async Task<ICommandResponse> SubmitInternal(FormSubmissionCommandArguments args, ICollection<IFormItem> items, IFormFieldValueProvider formFieldValueProvider)
    {
        BindComponentsToModel(Model, [.. items.OfType<IFormComponent>().Where(field => !AccessFields.Owns(field))]);
        return await ProcessFormData(Model, items);
    }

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

        // Empty for a user who may not choose who can see it, whose form has no such fields.
        var views = DashboardId is { } existing ? await tiles.ListViews(existing, CancellationToken.None) : [];
        var audiences = await accessFields.Read(formItems, views.Select(view => view.Id), CancellationToken.None);
        if (await FindAudience(audiences) is { } whole)
        {
            var changed = DashboardId is { } saved ? await tiles.FindDashboard(saved, CancellationToken.None) : null;
            changed ??= new StoredDashboard(0, string.Empty, model.Name, 0, WorkspaceId > 0 ? WorkspaceId : null);
            if (!await access.WouldSeeWhole(changed, whole, CancellationToken.None))
            {
                return await Refuse(formItems, ReportingText.Get("settings.access.lockedout"));
            }

            dashboard.SetAudience(whole);
        }

        dashboard.DashboardDisplayName = model.Name.Trim();
        dashboard.DashboardDefaultRangeDays = int.Parse(model.DefaultRange, CultureInfo.InvariantCulture);
        if (DashboardId is null)
        {
            dashboard.DashboardWorkspaceID = WorkspaceId;

            // Nobody chose filters yet, but selecting a chart item works from the start.
            dashboard.DashboardFilters = "[]";
            dashboard.DashboardFilterByAnyItem = true;
            // The code name names the dashboard's continuous integration file; Kentico makes it unique.
            dashboard.Generalized.EnsureCodeName();
        }

        using (var scope = new CMSTransactionScope())
        {
            dashboards.Set(dashboard);
            await tiles.SaveViewAudiences(dashboard.DashboardID, audiences, CancellationToken.None);
            scope.Commit();
        }

        var parameters = new PageParameterValues { { typeof(DashboardsWorkspacePage), WorkspaceId }, { typeof(DashboardSectionPage), dashboard.DashboardID } };
        // The breadcrumbs belong to the parent page and show the name, so all templates are fetched again after a rename too.
        return DashboardId is null
            ? NavigateTo(links.GetPath<DashboardPage>(parameters), refetchAllTemplates: true).AddSuccessMessage(audiences.ContainsKey(AccessFields.Whole) ? ReportingText.Get("settings.created") : ReportingText.Get("settings.created.private"))
            : NavigateTo(links.GetPath<DashboardEditPage>(parameters), refetchAllTemplates: true).AddSuccessMessage(ReportingText.Get("settings.saved"));
    }

    /// <summary>Gives who can see the whole dashboard once it is saved.</summary>
    /// <param name="chosen">What the form's fields say; empty for a user who may not choose it.</param>
    /// <returns>The choice. Without one, a new dashboard is the user's alone; null leaves an edited one as it is.</returns>
    protected async Task<SheetAudience?> FindAudience(IReadOnlyDictionary<int, SheetAudience> chosen) =>
        chosen.TryGetValue(AccessFields.Whole, out var whole) ? whole
            : DashboardId is null ? await access.OnlyUser(CancellationToken.None)
            : null;

    /// <summary>Refuses a save: the form stays open with its values and shows the message.</summary>
    /// <param name="formItems">The form items.</param>
    /// <param name="message">Why the save was refused.</param>
    /// <returns>The response.</returns>
    private async Task<ICommandResponse> Refuse(ICollection<IFormItem> formItems, string message) =>
        ResponseFrom(new FormSubmissionResult(FormSubmissionStatus.ValidationFailure) { Items = await formItems.OnlyVisible().GetClientProperties() })
            .AddErrorMessage(message);
}
