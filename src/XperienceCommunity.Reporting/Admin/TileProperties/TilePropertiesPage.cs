using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;
using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.Forms.Internal;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Admin.TileProperties;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Views;

[assembly: UIPage(
    parentType: typeof(DashboardPage),
    slug: PageParameterConstants.PARAMETERIZED_SLUG,
    uiPageType: typeof(TilePropertiesPage),
    name: "{$xperiencecommunity.reporting.tileproperties.name$}",
    templateName: TemplateNames.EDIT,
    order: UIPageOrder.NoOrder)]

namespace XperienceCommunity.Reporting.Admin.TileProperties;

/// <summary>
/// The tile properties panel: the title and description, for a data source tile the view and the fields that view uses, then the settings class of the
/// data source or the properties class of the custom widget, and what the tile does with each dashboard filter, built by Kentico's form engine with its own components, rules, visibility
/// conditions and categories. Saving runs Kentico's server-side rules, checks the view against the data source, and stores both as JSON.
/// </summary>
/// <param name="formItems">Builds form items from the model and from the settings class.</param>
/// <param name="formData">Binds submitted values.</param>
/// <param name="access">Tells whether the user can open the dashboard.</param>
/// <param name="commands">Finds the tile and stores it after checking the user, the dashboard and the data source's or widget's permission.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on, for the data source's name.</param>
/// <param name="permissions">Evaluates the Update permission and the data source's or widget's permission.</param>
/// <param name="workspacePermissions">Evaluates the user's access to the workspaces the tile reads from.</param>
/// <param name="links">Builds the dashboard's path.</param>
/// <param name="users">Gives the signed-in user, whose filter values can be chosen.</param>
/// <param name="services">Creates the data source, to read its detail columns.</param>
/// <param name="filters">Lists the filters the tile reads, with their values.</param>
/// <param name="drafts">Reads the dashboard as the user is editing it.</param>
[UIEvaluatePermission(SystemPermissions.UPDATE)]
[UIPageLocation(PageLocationEnum.SidePanel)]
[UIBreadcrumbs(false)]
[UINavigation(false)]
internal sealed class TilePropertiesPage(
    IFormItemCollectionProvider formItems,
    IFormDataBinder formData,
    DashboardAccess access,
    DashboardCommands commands,
    CustomerDataPlatformDetector customerDataPlatform,
    IUIPermissionEvaluator permissions,
    WorkspaceAccess workspacePermissions,
    IPageLinkGenerator links,
    IAuthenticatedUserAccessor users,
    IServiceProvider services,
    DashboardFilters filters,
    DashboardDrafts drafts) : ModelEditPage<TilePropertiesModel>(formItems, formData)
{
    /// <summary>Shown when the tile isn't on the dashboard, or its data source or widget is gone, unavailable or not permitted.</summary>
    private static string MissingMessage => ReportingText.Get("tileproperties.missing");

    /// <summary>Which views show each view field that isn't a slot of the view; the Grain field has its own rule.</summary>
    private static readonly Dictionary<string, ReportViewKind[]> shownFor = new()
    {
        [nameof(TilePropertiesModel.TileSortBy)] = [ReportViewKind.Table],
        [nameof(TilePropertiesModel.TileRowsSortBy)] = [ReportViewKind.Rows],
        [nameof(TilePropertiesModel.TileSortDescending)] = [ReportViewKind.Table, ReportViewKind.Rows],
        [nameof(TilePropertiesModel.TileTopGroups)] = [ReportViewKind.Bar, ReportViewKind.Column, ReportViewKind.Donut],
        [nameof(TilePropertiesModel.TileTopRows)] = [ReportViewKind.Table],
        [nameof(TilePropertiesModel.TileTopDetailRows)] = [ReportViewKind.Rows],
        [nameof(TilePropertiesModel.TileOther)] = [ReportViewKind.Bar, ReportViewKind.Column, ReportViewKind.Donut],
        [nameof(TilePropertiesModel.TileArrangement)] = [ReportViewKind.Bar, ReportViewKind.Column],
        [nameof(TilePropertiesModel.TileCompare)] = [ReportViewKind.Number],
        [nameof(TilePropertiesModel.TileMonthlyTarget)] = [ReportViewKind.Number],
        [nameof(TilePropertiesModel.TileTarget)] = [ReportViewKind.Number],
    };

    private Editing? editing;
    private bool loaded;
    private TilePropertiesModel? model;

    /// <summary>The fields of each settings class in the current form, bound to the settings rather than to the model.</summary>
    private readonly List<(Type SettingsType, IReadOnlyList<IFormComponent> Fields)> settingsFields = [];

    /// <summary>Gets or sets the switcher's workspace ID, from the URL.</summary>
    [PageParameter(typeof(IntPageModelBinder), typeof(DashboardsWorkspacePage))]
    public int WorkspaceId { get; set; }

    /// <summary>Gets or sets the dashboard's ID, from the URL.</summary>
    [PageParameter(typeof(IntPageModelBinder), typeof(DashboardSectionPage))]
    public int DashboardId { get; set; }

    /// <summary>Gets or sets the tile's ID, from the URL.</summary>
    [PageParameter(typeof(IntPageModelBinder))]
    public int TileId { get; set; }

    /// <inheritdoc />
    protected override TilePropertiesModel Model => model ??= new TilePropertiesModel();

    /// <summary>The tile must be on the dashboard of the URL, which the user can open, with a registered data source or widget.</summary>
    /// <returns>Invalid otherwise.</returns>
    public override async Task<PageValidationResult> ValidatePage() =>
        await Load() is null
            ? new PageValidationResult { IsValid = false, ErrorMessageKey = MissingMessage }
            : new PageValidationResult { IsValid = true };

    /// <inheritdoc />
    public override async Task ConfigurePage()
    {
        PageConfiguration.Headline = ReportingText.Get("tileproperties.headline", (await Load())?.Tile.Title);
        PageConfiguration.SubmitConfiguration.Label = ReportingText.Get("tileproperties.apply");
        await base.ConfigurePage();
    }

    /// <summary>Builds the title, description and view fields from the model, then the settings class's own form, then the filters.</summary>
    /// <returns>The form items.</returns>
    protected override async Task<ICollection<IFormItem>> GetFormItems()
    {
        var items = await base.GetFormItems();
        if (await Load() is not { } current)
        {
            return items;
        }

        var component = current.Component;
        if (component.Kind == ReportComponentKind.Widget)
        {
            // A custom widget has a title, a description, filters and its own properties, no view.
            items = [.. items.Where(item => item is IFormComponent
            {
                Name: nameof(TilePropertiesModel.TileTitle) or nameof(TilePropertiesModel.TileDescription)
                    or nameof(TilePropertiesModel.TileFilterRules)
            })];
        }
        else
        {
            await ConfigureViewFields(items.OfType<IFormComponent>().ToDictionary(field => field.Name), component, current.Settings.Own);

            if (!PicksDate(component.Schema!))
            {
                items.Remove(items.First(item => item is IFormComponent { Name: nameof(TilePropertiesModel.TileDate) }));
            }
        }

        var filterField = items.OfType<TileFiltersComponent>().Single();
        items.Remove(filterField);

        // The data source's settings, then those of its extenders under the same heading, unless their classes declare headings of their own.
        settingsFields.Clear();
        foreach (object settings in current.Settings.All)
        {
            var settingsItems = await FormItemCollectionProvider.GetFormItems(settings, CancellationToken.None);
            settingsFields.Add((settings.GetType(), [.. settingsItems.OfType<IFormComponent>()]));
            if (component.Kind == ReportComponentKind.DataSource && settingsFields.Count == 1)
            {
                items.Add(new FormCategory { Title = ReportingText.Get("tileproperties.settings", component.DisplayNameFor(customerDataPlatform.IsEnabled)), Collapsible = false });
            }

            foreach (var item in settingsItems)
            {
                items.Add(item);
            }
        }

        // Last, under a heading of their own. A filter the tile's settings leave out isn't listed, but keeps its rule.
        var viewer = (await ReportViewer.SignedIn(users, workspacePermissions, Has)).Editing((await drafts.Read(DashboardId, CancellationToken.None)).Tiles);
        filterField.Properties.Filters = await filters.ListFor(current.Tile, await drafts.FindDashboard(DashboardId, CancellationToken.None), viewer.FilterContext, CancellationToken.None);
        if (filterField.Properties.Filters.Count > 0)
        {
            items.Add(new FormCategory { Title = ReportingText.Get("tileproperties.filters"), Collapsible = true, IsCollapsed = false });
            items.Add(filterField);
        }

        return items;
    }

    /// <summary>
    /// Saves after Kentico's rules passed: binds the view fields to the model and the settings fields to new settings, checks the view
    /// against the data source, stores the tile in the user's draft, and returns to the dashboard.
    /// </summary>
    /// <param name="args">The submitted form.</param>
    /// <param name="items">The form items with their submitted values.</param>
    /// <param name="formFieldValueProvider">The submitted values.</param>
    /// <returns>A navigation back to the dashboard, or the form with an error.</returns>
    protected override async Task<ICommandResponse> SubmitInternal(FormSubmissionCommandArguments args, ICollection<IFormItem> items, IFormFieldValueProvider formFieldValueProvider)
    {
        if (await Load() is not { } current)
        {
            return await Refuse(items, MissingMessage);
        }

        var settingsNames = settingsFields.SelectMany(settings => settings.Fields).Select(field => field.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        BindComponentsToModel(Model, [.. items.OfType<IFormComponent>().Where(field => !settingsNames.Contains(field.Name))]);

        var (rules, rulesProblem) = Model.ToFilterRules(current.Filters);
        if (rulesProblem is not null)
        {
            return await Refuse(items, rulesProblem);
        }

        string? viewJson = null;
        if (current.Component.Kind == ReportComponentKind.DataSource)
        {
            var view = Model.ToView(current.Component.Schema);
            if (view is null || !ReportViews.Offered(current.Component.Schema!).Contains(view.Kind!.Value))
            {
                return await Refuse(items, ReportingText.Get("tileproperties.viewmissing"));
            }

            if (ReportViews.FindProblem(view, current.Component.Schema!) is { } problem)
            {
                return await Refuse(items, problem);
            }

            viewJson = ReportViews.Write(view);
        }

        // New instances, so hidden fields keep their defaults, as Kentico's own forms do.
        var submitted = TileSettings.Defaults(current.Component);
        foreach (var (settingsType, fields) in settingsFields)
        {
            FormDataBinder.BindSubmittedData(submitted.Of(settingsType)!, [.. fields]);
        }

        string? settingsJson = TileSettingsJson.Write(submitted.All);

        if (await commands.SaveProperties(DashboardId, await Has(SystemPermissions.UPDATE), TileId, await ReportViewer.SignedIn(users, workspacePermissions, Has),
                Model.TileTitle, Model.TileDescription, viewJson, settingsJson, CancellationToken.None, rules)
            is { } refused)
        {
            return await Refuse(items, refused);
        }

        // Back to the dashboard without reloading it; the dashboard reloads the tiles whose last-modified time changed.
        string dashboardPath = links.GetPath<DashboardPage>(new PageParameterValues { { typeof(DashboardsWorkspacePage), WorkspaceId }, { typeof(DashboardSectionPage), DashboardId } });
        return NavigateTo(dashboardPath, refetchAllTemplates: false).AddSuccessMessage(ReportingText.Get("tileproperties.applied"));
    }

    /// <summary>Gives a drop-down's options in Kentico's "value;text" lines.</summary>
    /// <param name="fields">The fields offered.</param>
    /// <returns>The options text.</returns>
    private static string Options(IEnumerable<(string Value, string Text)> fields) =>
        string.Join("\r\n", fields.Select(field => $"{field.Value};{field.Text}"));

    /// <summary>Gives the dates a tile can follow, as the form's drop-down holds them.</summary>
    /// <param name="schema">The data source's description.</param>
    /// <returns>The value and text of each: the dates, then all dates when the data source can ignore the range.</returns>
    private static List<(string Value, string Text)> DateChoices(ReportSourceSchema schema) =>
    [
        .. schema.Dates.OrderBy(date => date.IsAdditional).Select(date => (date.Identifier, date.DisplayName)),
        .. schema.OffersAllDates ? [(TilePropertiesModel.AllDates, ReportingText.Get("tileproperties.date.all"))] : Array.Empty<(string, string)>(),
    ];

    /// <summary>
    /// Tells whether the form has the Date field. With one choice there is nothing to pick, unless the tile follows a date the data source no longer
    /// has: saving must not replace it unseen.
    /// </summary>
    /// <param name="schema">The data source's description.</param>
    /// <returns>True when the form has the field.</returns>
    private bool PicksDate(ReportSourceSchema schema) =>
        DateChoices(schema) is var dates && (dates.Count > 1 || dates.All(date => date.Value != Model.TileDate));

    /// <summary>Reads the view kind the form currently has.</summary>
    /// <param name="values">The form's values.</param>
    /// <returns>The kind, or null when none is picked.</returns>
    private static ReportViewKind? ViewIn(IFormFieldValueProvider values) =>
        values.TryGet<string>(nameof(TilePropertiesModel.TileView), out string? view) && Enum.TryParse<ReportViewKind>(view, out var kind) ? kind : null;

    /// <summary>
    /// Fills the view fields' choices from the data source's description and shows each field only for the views that use it. Grain
    /// shows for Line, and for Bar, Column, Donut or Table views grouped by the time dimension. A Bar or Column by the time
    /// dimension shows every period, so Top N and "Other" are hidden.
    /// </summary>
    /// <param name="fields">The model's fields by name.</param>
    /// <param name="component">The data source.</param>
    /// <param name="settings">The stored settings, for the detail columns a Rows view can sort by.</param>
    private async Task ConfigureViewFields(IReadOnlyDictionary<string, IFormComponent> fields, ReportComponentRegistration component, object? settings)
    {
        var schema = component.Schema!.ForForm();
        var views = ReportViews.Offered(schema);
        var time = schema.TimeDimension;
        var dates = (DropDownComponent)fields[nameof(TilePropertiesModel.TileDate)];
        dates.Properties.Options = Options(DateChoices(component.Schema!));

        var view = (DropDownComponent)fields[nameof(TilePropertiesModel.TileView)];
        view.Properties.Options = Options(views.Select(kind => (kind.ToString(), ReportViews.NameOf(kind))));
        view.Properties.ExplanationText = ReportingText.Get("tileproperties.offeredviews", string.Join(", ", views.Select(ReportViews.NameOf)));

        // Each slot has one field in the form; views with the same slot share it.
        string[] byView = [nameof(TilePropertiesModel.TileView)];
        foreach (var slot in Enum.GetValues<ReportViewKind>().SelectMany(ReportViewSlot.Of).Distinct())
        {
            var field = fields[TilePropertiesModel.FieldFor(slot)];
            if (field is DropDownComponent choice)
            {
                choice.Properties.Options = Options(schema.Fields.Where(slot.Accepts).Select(fitting => (fitting.Identifier, fitting.DisplayName)));
            }

            field.AddVisibilityCondition(new TileFieldCondition(byView, values => ViewIn(values) is { } kind && ReportViewSlot.Of(kind).Contains(slot)));
        }

        if (time is not null)
        {
            ((DropDownComponent)fields[nameof(TilePropertiesModel.TileGroupBy)]).Properties.ExplanationText = ReportingText.Get("tileproperties.grainhint", time.DisplayName);
        }

        // The table's columns: what it groups by, then its measures.
        ((DropDownComponent)fields[nameof(TilePropertiesModel.TileSortBy)]).Properties.Options =
            Options(schema.Fields.OrderBy(field => field.Kind == ReportFieldKind.Measure).Select(field => (field.Identifier, field.DisplayName)));
        if (schema.HasRows)
        {
            ((DropDownComponent)fields[nameof(TilePropertiesModel.TileRowsSortBy)]).Properties.Options =
                Options((await RowColumns(component, settings)).Select(column => (column.Identifier, column.DisplayName)));
        }

        // The selectors' choices depend on the data source, so their provider is closed over its type here.
        ((GeneralSelectorComponent)fields[nameof(TilePropertiesModel.TileMeasures)]).Properties.DataProviderType =
            typeof(MeasureOptions<>).MakeGenericType(component.ComponentType);
        ((GeneralSelectorComponent)fields[nameof(TilePropertiesModel.TileGroupings)]).Properties.DataProviderType =
            typeof(GroupingOptions<>).MakeGenericType(component.ComponentType);

        foreach (var (name, kinds) in shownFor)
        {
            fields[name].AddVisibilityCondition(new TileFieldCondition(byView, values => ViewIn(values) is { } kind && kinds.Contains(kind)));
        }

        // A comparison needs a range, which a tile of all dates ignores. A field can't depend on one that isn't in the form.
        bool picksDate = PicksDate(component.Schema!);
        string[] comparing = [nameof(TilePropertiesModel.TileCompare), nameof(TilePropertiesModel.TileMonthlyTarget), nameof(TilePropertiesModel.TileTarget)];
        foreach (string name in comparing)
        {
            fields[name].AddVisibilityCondition(new TileFieldCondition(picksDate ? [nameof(TilePropertiesModel.TileDate)] : [],
                values => (picksDate && values.TryGet<string>(nameof(TilePropertiesModel.TileDate), out string? date) ? date : Model.TileDate) != TilePropertiesModel.AllDates));
        }

        // The measure decides which of the two target fields shows.
        foreach (bool monthly in new[] { true, false })
        {
            fields[monthly ? nameof(TilePropertiesModel.TileMonthlyTarget) : nameof(TilePropertiesModel.TileTarget)].AddVisibilityCondition(new TileFieldCondition(
                [nameof(TilePropertiesModel.TileCompare), nameof(TilePropertiesModel.TileMeasure)],
                values => values.TryGet<string>(nameof(TilePropertiesModel.TileCompare), out string? compare) && compare == nameof(ReportComparison.Target)
                    && values.TryGet<string>(nameof(TilePropertiesModel.TileMeasure), out string? measure) && !string.IsNullOrEmpty(measure)
                    && TilePropertiesModel.AddsUp(schema, measure) == monthly));
        }

        // Averages and unique counts can't be stacked, which leaves no choice.
        fields[nameof(TilePropertiesModel.TileArrangement)].AddVisibilityCondition(new TileFieldCondition(
            [nameof(TilePropertiesModel.TileSplitBy), nameof(TilePropertiesModel.TileMeasure)],
            values => values.TryGet<string>(nameof(TilePropertiesModel.TileSplitBy), out string? split) && !string.IsNullOrEmpty(split)
                && values.TryGet<string>(nameof(TilePropertiesModel.TileMeasure), out string? measure) && TilePropertiesModel.AddsUp(schema, measure)));

        bool GroupsByDate(IFormFieldValueProvider values) => time is not null
            && values.TryGet<string>(nameof(TilePropertiesModel.TileGroupBy), out string? group) && string.Equals(group, time.Identifier, StringComparison.OrdinalIgnoreCase);
        foreach (string name in new[] { nameof(TilePropertiesModel.TileTopGroups), nameof(TilePropertiesModel.TileOther) })
        {
            fields[name].AddVisibilityCondition(new TileFieldCondition([nameof(TilePropertiesModel.TileView), nameof(TilePropertiesModel.TileGroupBy)],
                values => ViewIn(values) == ReportViewKind.Donut || !GroupsByDate(values)));
        }

        fields[nameof(TilePropertiesModel.TileGrain)].AddVisibilityCondition(new TileFieldCondition(
            [nameof(TilePropertiesModel.TileView), nameof(TilePropertiesModel.TileGroupBy), nameof(TilePropertiesModel.TileGroupings)],
            values => ViewIn(values) switch
            {
                ReportViewKind.Line => true,
                ReportViewKind.Bar or ReportViewKind.Column or ReportViewKind.Donut => GroupsByDate(values),
                ReportViewKind.Table => time is not null
                    && values.TryGet<IEnumerable<string>>(nameof(TilePropertiesModel.TileGroupings), out var groups)
                    && (groups ?? []).Contains(time.Identifier, StringComparer.OrdinalIgnoreCase),
                ReportViewKind.Number or ReportViewKind.Map or ReportViewKind.Rows or null or _ => false,
            }));
    }

    /// <summary>Reads the detail columns a Rows view of the data source shows with the stored settings.</summary>
    /// <param name="component">The data source.</param>
    /// <param name="settings">The stored settings.</param>
    /// <returns>The columns; none when the user can't view a workspace they come from, or the data source fails to give them, so the panel still opens.</returns>
    private async Task<IReadOnlyList<ReportColumn>> RowColumns(ReportComponentRegistration component, object? settings)
    {
        try
        {
            var source = (ReportDataSource)services.GetRequiredService(component.ComponentType);
            foreach (var workspace in await source.GetWorkspacesWithSettings(settings, CancellationToken.None))
            {
                if (!await workspacePermissions.CanView(workspace))
                {
                    return [];
                }
            }

            return await component.Schema!.ReadRowColumns(source, settings, CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return [];
        }
    }

    /// <summary>
    /// Reads the tile once per request: it must be on the dashboard of the URL, which the user can see the whole of, with a registered data source or
    /// widget that works with the site's contact model and whose permission the user has.
    /// </summary>
    /// <returns>The tile, its data source or widget and its stored settings; null when it can't be edited.</returns>
    private async Task<Editing?> Load()
    {
        if (loaded)
        {
            return editing;
        }

        loaded = true;
        if (await access.FindWhole(DashboardId, CancellationToken.None) is not { } dashboard)
        {
            return null;
        }

        var (tile, component, _) = await commands.FindEditable(DashboardId, await Has(SystemPermissions.UPDATE), TileId, Has, CancellationToken.None);
        if (tile is null || component is null)
        {
            return null;
        }

        ReportViews.TryRead(tile.View, out var view);
        var known = component.FiltersOn(dashboard);
        model = TilePropertiesModel.From(tile.Title, tile.Description, view, known
            .Select(filter => (filter.Identifier, Rule: tile.FindFilter(filter.Identifier)))
            .Where(filter => filter.Rule is not null)
            .ToDictionary(filter => filter.Identifier, filter => filter.Rule!), component.Schema);

        // Settings that can't be read open at their defaults, so the editor can fix them.
        TileSettings.TryRead(tile.Properties, component, out var settings);
        return editing = new Editing(tile, component, settings, known);
    }

    /// <summary>Tells whether the current user has a permission of the dashboards application.</summary>
    /// <param name="permission">The permission's name.</param>
    /// <returns>True when the user has it.</returns>
    private async Task<bool> Has(string permission) => (await permissions.Evaluate(permission)).Succeeded;

    /// <summary>Refuses a save: the form stays open with its values and shows the message.</summary>
    /// <param name="items">The form items.</param>
    /// <param name="message">Why the save was refused.</param>
    /// <returns>The response.</returns>
    private async Task<ICommandResponse> Refuse(ICollection<IFormItem> items, string message) =>
        ResponseFrom(new FormSubmissionResult(FormSubmissionStatus.ValidationFailure) { Items = await items.OnlyVisible().GetClientProperties() })
            .AddErrorMessage(message);

    /// <summary>The tile being edited.</summary>
    /// <param name="Tile">The stored tile.</param>
    /// <param name="Component">Its data source or widget.</param>
    /// <param name="Settings">Its settings or properties as stored, or at their defaults.</param>
    /// <param name="Filters">The filters it can have rules for on this dashboard.</param>
    private sealed record Editing(StoredTile Tile, ReportComponentRegistration Component, TileSettings Settings, IReadOnlyList<ReportFilterRegistration> Filters);
}
