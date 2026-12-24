using System.Globalization;
using System.Text.Json;

using CMS.DataEngine;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.Forms.Internal;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>Creates or edits a dashboard's name, default range and who can see it, and on an existing dashboard its filters and who can see each view. A new dashboard belongs to the switcher's workspace. A new dashboard opens; an edited one stays on its settings.</summary>
/// <param name="formItems">Builds the form from the model.</param>
/// <param name="formData">Binds submitted values to the model.</param>
/// <param name="dashboards">Reads and saves dashboards.</param>
/// <param name="access">Tells which dashboards and workspaces the user can open.</param>
/// <param name="links">Builds the dashboard page's path.</param>
/// <param name="tiles">Reads the dashboard's tiles, to check the filters.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="activeDashboard">Tells the form's selector which filters the dashboard can have.</param>
/// <param name="registry">The registered data sources and filters.</param>
/// <param name="accessFields">Builds and reads the fields that tell who can see the dashboard and its views.</param>
/// <param name="permissions">Evaluates the permission to choose who can see it, and those of data sources.</param>
/// <param name="customerDataPlatform">Tells which data sources work on this site.</param>
/// <param name="options">Tells which data sources are included on this site.</param>
internal abstract class DashboardSettingsPageBase(
    IFormItemCollectionProvider formItems,
    IFormDataBinder formData,
    IInfoProvider<DashboardInfo> dashboards,
    DashboardAccess access,
    IPageLinkGenerator links,
    ITileStore tiles,
    TileFilters tileFilters,
    ActiveDashboardContext activeDashboard,
    ReportRegistry registry,
    AccessFields accessFields,
    IUIPermissionEvaluator permissions,
    CustomerDataPlatformDetector customerDataPlatform,
    IOptions<ReportingOptions> options) : ModelEditPage<DashboardSettingsModel>(formItems, formData)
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
            Filters = dashboard.DashboardFilters.Length == 0 ? [] : JsonSerializer.Deserialize<List<string>>(dashboard.DashboardFilters) ?? [],
            FilterByAnyItem = dashboard.DashboardFilterByAnyItem,
        }
        : new DashboardSettingsModel();

    /// <summary>
    /// Builds the form. On the edit form, first tells the filter selector which filters the dashboard can have (reads the dashboard's tiles);
    /// the create form leaves out the fields about filters, since a new dashboard starts without any. The fields that tell who can see the dashboard and its
    /// views come last, and only for a user who may choose that.
    /// </summary>
    /// <returns>The form items.</returns>
    protected override async Task<ICollection<IFormItem>> GetFormItems()
    {
        // Before the selector is built: Kentico builds the form to show it and to route a selector's search to it.
        if (DashboardId is { } id && await tiles.FindDashboard(id, CancellationToken.None) is { } dashboard)
        {
            activeDashboard.Filters = await Selectable(dashboard);
        }

        var items = await base.GetFormItems();
        if (DashboardId is null)
        {
            items = [.. items.Where(item => item is not IFormComponent { Name: nameof(DashboardSettingsModel.Filters) or nameof(DashboardSettingsModel.FilterByAnyItem) })];
        }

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

        if (DashboardId is { } edited)
        {
            // Checked again on save: the submitted values come from the browser.
            var stored = await tiles.FindDashboard(edited, CancellationToken.None);
            if (stored is null)
            {
                return await Refuse(formItems, DashboardAccess.MissingMessage);
            }

            var chosen = (model.Filters ?? []).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (await FindFilterProblem(stored, chosen, model.FilterByAnyItem) is { } problem)
            {
                return await Refuse(formItems, problem);
            }

            dashboard.DashboardFilters = JsonSerializer.Serialize(chosen);
            dashboard.DashboardFilterByAnyItem = model.FilterByAnyItem;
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

    /// <summary>
    /// Lists the filters a dashboard can have: those its saved tiles read or offer, those it has that still exist, and those of the other data sources and
    /// widgets the user may use, so that filters can be set up before the tiles.
    /// </summary>
    /// <param name="dashboard">The dashboard.</param>
    /// <returns>Each filter once, with its identifier in the name when another one has the same name. Reads the dashboard's tiles.</returns>
    protected async Task<IReadOnlyList<SelectableFilter>> Selectable(StoredDashboard dashboard)
    {
        var used = (await tiles.List(dashboard.Id, CancellationToken.None)).SelectMany(tile => tileFilters.Of(tile, dashboard)).ToList();
        var usable = await registry.ListUsable(customerDataPlatform.IsEnabled, async permission => (await permissions.Evaluate(permission)).Succeeded);
        var others = dashboard.Filters.Select(filter => registry.FindFilter(filter, dashboard)).OfType<ReportFilterRegistration>()
            .Concat(usable.Where(component => options.Value.IsIncluded(component.Identifier)).SelectMany(component => component.FiltersOn(dashboard)));
        return [.. used.Select(filter => (Filter: filter, IsUsed: true)).Concat(others.Select(filter => (Filter: filter, IsUsed: false)))
            .DistinctBy(item => item.Filter.Identifier, StringComparer.OrdinalIgnoreCase)
            .GroupBy(item => item.Filter.DisplayName, StringComparer.CurrentCultureIgnoreCase)

            // Two filters of one name, for example the library's and the site's own, can only be told apart by their identifiers.
            .SelectMany(named => named.Select(item => new SelectableFilter(item.Filter.Identifier,
                named.Count() > 1 ? $"{item.Filter.DisplayName} [{item.Filter.Identifier}]" : item.Filter.DisplayName, item.IsUsed)))];
    }

    /// <summary>
    /// Says why a dashboard can't have the chosen filters: one doesn't exist or belongs to a data source the user may not use, one that is taken away has
    /// values set by a saved view or tile, or a view opens with values that would no longer apply, so its numbers would change without anyone noticing.
    /// </summary>
    /// <param name="dashboard">The dashboard as it is saved.</param>
    /// <param name="chosen">The filters chosen.</param>
    /// <param name="byAnyItem">Whether any chart item is to filter the dashboard.</param>
    /// <returns>The message; null when they can be saved. Reads the dashboard's tiles and views.</returns>
    protected async Task<string?> FindFilterProblem(StoredDashboard dashboard, IReadOnlyList<string> chosen, bool byAnyItem)
    {
        // One that no longer exists may stay until the editor removes it.
        var selectable = (await Selectable(dashboard)).Select(filter => filter.Identifier).Concat(dashboard.Filters).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (chosen.FirstOrDefault(filter => !selectable.Contains(filter)) is { } unoffered)
        {
            return ReportingText.Get("settings.filters.unoffered", unoffered);
        }

        string Name(string filter) => registry.FindFilter(filter, dashboard)?.DisplayName ?? filter;
        var views = await tiles.ListViews(dashboard.Id, CancellationToken.None);
        foreach (string removed in dashboard.Filters.Except(chosen, StringComparer.OrdinalIgnoreCase))
        {
            if (views.FirstOrDefault(view => view.FindFilter(removed) is not null) is { } view)
            {
                return ReportingText.Get("settings.filters.usedbyview", Name(removed), view.Name);
            }

            if ((await tiles.List(dashboard.Id, CancellationToken.None)).FirstOrDefault(tile => tile.FindFilter(removed)?.Mode == TileFilterMode.Fixed) is { } tile)
            {
                return ReportingText.Get("settings.filters.usedbytile", Name(removed), tile.Title);
            }
        }

        if (dashboard.FiltersByAnyItem && !byAnyItem)
        {
            foreach (var view in views)
            {
                if (view.Filters.FirstOrDefault(rule => rule.Value.Mode == ViewFilterMode.Preset && !chosen.Contains(rule.Key, StringComparer.OrdinalIgnoreCase)).Key is { } preset)
                {
                    return ReportingText.Get("settings.filterbyanyitem.usedbyview", Name(preset), view.Name);
                }
            }
        }

        return null;
    }

    /// <summary>Refuses a save: the form stays open with its values and shows the message.</summary>
    /// <param name="formItems">The form items.</param>
    /// <param name="message">Why the save was refused.</param>
    /// <returns>The response.</returns>
    private async Task<ICommandResponse> Refuse(ICollection<IFormItem> formItems, string message) =>
        ResponseFrom(new FormSubmissionResult(FormSubmissionStatus.ValidationFailure) { Items = await formItems.OnlyVisible().GetClientProperties() })
            .AddErrorMessage(message);
}
