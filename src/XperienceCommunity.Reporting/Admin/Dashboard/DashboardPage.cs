using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Export;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Results;
using XperienceCommunity.Reporting.Views;

[assembly: UIPage(
    parentType: typeof(DashboardSectionPage),
    slug: "dashboard",
    uiPageType: typeof(DashboardPage),
    name: "{$xperiencecommunity.reporting.dashboard.name$}",
    templateName: "@xperience-community/reporting/Dashboard",
    order: 100,
    Icon = Icons.Graph)]

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// One dashboard: its range bar, Filters panel and tile grid, and in edit mode the layout, picker and tile commands. Every command reads the
/// dashboard from the URL and checks its permission on the server.
/// </summary>
/// <param name="access">Reads the dashboard when the user can open it.</param>
/// <param name="visibility">Reads the dashboard's tiles and tells which the user may see.</param>
/// <param name="loader">Loads one tile's data.</param>
/// <param name="exporter">Exports one tile.</param>
/// <param name="commands">Changes tiles.</param>
/// <param name="drafts">Keeps the user's unsaved changes.</param>
/// <param name="registry">The registered data sources, widgets and filters.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="permissions">Evaluates the user's permissions in the Dashboards application.</param>
/// <param name="workspacePermissions">Evaluates the user's access to the workspaces tiles read from.</param>
/// <param name="users">Gives the signed-in user.</param>
/// <param name="filters">Reads the dashboard's filters.</param>
/// <param name="filterList">Changes which filters the dashboard has.</param>
/// <param name="filterChoices">Names the values tiles always use.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="services">Creates what finds missing access.</param>
/// <param name="timeProvider">Gives today's date in the server's time zone.</param>
/// <param name="options">The longest range.</param>
/// <param name="logger">Receives a failed look for missing access.</param>
[UIEvaluatePermission(SystemPermissions.VIEW)]
internal sealed partial class DashboardPage(
    DashboardAccess access,
    TileVisibility visibility,
    TileLoader loader,
    TileExporter exporter,
    DashboardCommands commands,
    DashboardDrafts drafts,
    ReportRegistry registry,
    CustomerDataPlatformDetector customerDataPlatform,
    IUIPermissionEvaluator permissions,
    WorkspaceAccess workspacePermissions,
    IAuthenticatedUserAccessor users,
    DashboardFilters filters,
    FilterCommands filterList,
    FilterChoices filterChoices,
    TileFilters tileFilters,
    IServiceProvider services,
    TimeProvider timeProvider,
    IOptions<ReportingOptions> options,
    ILogger<DashboardPage> logger) : Page<DashboardClientProperties>
{
    /// <summary>Writes results for the client: camel case, enums as names, the result's shape as "shape".</summary>
    private static readonly JsonSerializerOptions resultJson = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter(), new ResultCellConverter() } };

    /// <summary>Gets or sets the dashboard's ID, from the URL.</summary>
    [PageParameter(typeof(IntPageModelBinder), typeof(DashboardSectionPage))]
    public int DashboardId { get; set; }

    /// <summary>The dashboard must exist and the user must be able to open it. Kentico asks before every command too.</summary>
    /// <returns>Invalid otherwise, with the same message for both.</returns>
    public override async Task<PageValidationResult> ValidatePage() =>
        await access.Find(DashboardId, CancellationToken.None) is null
            ? new PageValidationResult { IsValid = false, ErrorMessageKey = DashboardAccess.MissingMessage }
            : new PageValidationResult { IsValid = true };

    /// <inheritdoc />
    public override async Task<DashboardClientProperties> ConfigureTemplateProperties(DashboardClientProperties properties)
    {
        var dashboard = await access.Find(DashboardId, CancellationToken.None) ?? throw new InvalidOperationException(DashboardAccess.MissingMessage);
        var saved = await Read(draft: false, null, CancellationToken.None);
        properties.DashboardId = DashboardId;
        properties.Name = dashboard.DisplayName;
        properties.DefaultRangeDays = dashboard.DefaultRangeDays;
        properties.MaxRangeDays = options.Value.MaxRangeDays;
        properties.Day = ServerDay.Now(timeProvider);
        properties.CanUpdate = await CanUpdate(CancellationToken.None);
        properties.CanExport = await Has(ReportingPermissions.Export);
        properties.Tiles = saved.Tiles;
        properties.Filters = saved.Filters;
        properties.Views = saved.Views;
        properties.ViewId = saved.ViewId;
        properties.Whole = saved.Whole;
        properties.FilterCount = saved.FilterCount;
        properties.CanManageAccess = await Has(ReportingPermissions.ManageAccess);
        properties.Draft = saved.DraftSince is null ? null : await Read(draft: true, null, CancellationToken.None);
        return properties;
    }

    /// <summary>Gives the current day to a page that was left open past midnight.</summary>
    /// <returns>The day in the server's time zone.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public Task<ICommandResponse<ServerDay>> GetDay() => Task.FromResult(ResponseFrom(ServerDay.Now(timeProvider)));

    /// <summary>Loads one tile for the range and filter values; the client gets the outcome's state and data, nothing more.</summary>
    /// <param name="arguments">The tile, range and filter values.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The tile's state, message and result.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<LoadTileResult>> LoadTile(LoadTileArguments arguments, CancellationToken cancellationToken)
    {
        if (!TryParseDay(arguments.From, out var from) || !TryParseDay(arguments.To, out var to))
        {
            return ResponseFrom(new LoadTileResult(nameof(TileState.InvalidRequest), ReportingText.Get("range.invalid"), null, null));
        }

        if (await FindDraft(arguments, cancellationToken) is not { } asked)
        {
            return ResponseFrom(new LoadTileResult(nameof(TileState.NotFound), TileOutcome.NotFound.Message, null, null));
        }

        var outcome = await loader.Load(DashboardId, arguments.TileId, asked.Viewer, from, to, arguments.Filters ?? [],
            await CanUpdate(cancellationToken), cancellationToken, draft: asked.Draft, viewId: arguments.ViewId, draftView: asked.View, draftDashboard: asked.Dashboard);
        return ResponseFrom(new LoadTileResult(outcome.State.ToString(), outcome.Message, outcome.ComponentIdentifier,
            outcome.Result is null ? null : JsonSerializer.Serialize(outcome.Result is TableResult table ? table.WithOffsets(timeProvider.LocalTimeZone) : outcome.Result, resultJson), outcome.IsFiltered, outcome.LeavesOutTestTraffic));
    }

    /// <summary>Lists the records behind a number, bar, slice, country or point. The loader checks the person's access to them on every request.</summary>
    /// <param name="arguments">The tile, range and filter values, and what was selected.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Up to <see cref="TableResult.MaxRows"/> records, or why there are none.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<ListRecordsResult>> ListRecords(ListRecordsArguments arguments, CancellationToken cancellationToken)
    {
        if (!TryParseDay(arguments.From, out var from) || !TryParseDay(arguments.To, out var to))
        {
            return ResponseFrom(new ListRecordsResult(ReportingText.Get("range.invalid"), null, false));
        }

        if (await FindDraft(arguments, cancellationToken) is not { } asked)
        {
            return ResponseFrom(new ListRecordsResult(TileOutcome.NotFound.Message, null, false));
        }

        var outcome = await loader.Load(DashboardId, arguments.TileId, asked.Viewer, from, to, arguments.Filters ?? [],
            await CanUpdate(cancellationToken), cancellationToken, draft: asked.Draft, viewId: arguments.ViewId, draftView: asked.View, recordsKey: arguments.RecordsKey ?? string.Empty, draftDashboard: asked.Dashboard);
        return ResponseFrom(outcome.Result switch
        {
            TableResult { Rows.Count: > 0 } records => new ListRecordsResult(null,
                JsonSerializer.Serialize<ReportResult>(new TableResult(records.Columns, [.. records.Rows.Take(TableResult.MaxRows)]).WithOffsets(timeProvider.LocalTimeZone), resultJson), records.Rows.Count > TableResult.MaxRows, outcome.IsFiltered, outcome.Count?.Visible, outcome.Count?.Hidden),
            EmptyReportResult empty => new ListRecordsResult(empty.Message, null, false, outcome.IsFiltered, outcome.Count?.Visible, outcome.Count?.Hidden),
            _ => new ListRecordsResult(outcome.Message ?? ReportingText.Get("results.nodata.always"), null, false),
        });
    }

    /// <summary>Exports one tile as a CSV file for the range and filter values, and logs who did.</summary>
    /// <param name="arguments">The tile, range, filter values and time zone.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The file, or no file and a message that says why.</returns>
    [PageCommand(Permission = ReportingPermissions.Export)]
    public async Task<ICommandResponse<ExportTileResult>> ExportTile(ExportTileArguments arguments, CancellationToken cancellationToken)
    {
        if (!TryParseDay(arguments.From, out var from) || !TryParseDay(arguments.To, out var to))
        {
            return ResponseFrom(new ExportTileResult(null, null)).AddErrorMessage(ReportingText.Get("range.invalid"));
        }

        if (await FindDraft(arguments, cancellationToken) is not { } asked)
        {
            return ResponseFrom(new ExportTileResult(null, null)).AddErrorMessage(TileOutcome.NotFound.Message!);
        }

        var export = await exporter.Export(DashboardId, arguments.TileId, from, to, arguments.Filters ?? [], asked.Viewer, cancellationToken, asked.Draft,
            arguments.ViewId, asked.View, arguments.TimeZone, asked.Dashboard);
        var response = ResponseFrom(new ExportTileResult(export.FileName, export.Content));
        return export.Problem is null
            ? response.AddSuccessMessage(export.Rows == 1 ? ReportingText.Get("export.done.one") : ReportingText.Get("export.done", export.Rows.ToString("N0", CultureInfo.CurrentCulture)))
            : response.AddErrorMessage(export.Problem);
    }

    /// <summary>Lists the dashboard's tiles for the user as stored now, so the client can reload the tiles whose settings changed.</summary>
    /// <param name="arguments">The view, and whether the user's unsaved changes count.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The tiles in reading order, and their filters.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<TileListResult>> ListTiles(DraftArguments arguments, CancellationToken cancellationToken) =>
        ResponseFrom(await Read(arguments.Draft, arguments.ViewId, cancellationToken));

    /// <summary>Makes the user's unsaved changes the dashboard everyone sees.</summary>
    /// <param name="arguments">Whether to replace what somebody else saved since.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether they were saved, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<SaveDraftResult>> SaveDraft(SaveDraftArguments arguments, CancellationToken cancellationToken)
    {
        var (problem, isConflict) = await commands.SaveDraft(DashboardId, await CanUpdate(cancellationToken), arguments.ReplaceOthers,
            await Has(ReportingPermissions.ManageAccess), await Viewer(), cancellationToken);
        var response = ResponseFrom(new SaveDraftResult(problem is null, isConflict, problem));
        return problem is null ? response.AddSuccessMessage(ReportingText.Get("settings.saved")) : response;
    }

    /// <summary>Drops the user's unsaved changes; the saved dashboard stays as it is.</summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>That they are gone.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<ChangeResult>> DiscardDraft(CancellationToken cancellationToken)
    {
        await drafts.Discard(DashboardId, cancellationToken);
        return Changed(null);
    }

    /// <summary>Replaces the layout in the user's draft; a layout with any problem, or based on one that is no longer stored, is refused whole.</summary>
    /// <param name="arguments">Every tile's place, before and after the change.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether it was saved, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<ChangeResult>> SaveLayout(SaveLayoutArguments arguments, CancellationToken cancellationToken) =>
        Changed(await commands.SaveLayout(DashboardId, await CanUpdate(cancellationToken),
            Placements(arguments.Previous), Placements(arguments.Tiles), cancellationToken, arguments.ViewId));

    /// <summary>Adds to the user's draft a tile of a data source or widget at the given place, or at the first free spot.</summary>
    /// <param name="arguments">The data source or widget, and the place.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The new tile, or why it wasn't added.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<AddTileResult>> AddTile(AddTileArguments arguments, CancellationToken cancellationToken)
    {
        TilePlacement? place = arguments.Place is { } wanted ? new TilePlacement(0, wanted.X, wanted.Y, wanted.Width, wanted.Height) : null;
        var (tile, problem) = await commands.AddTile(DashboardId, await CanUpdate(cancellationToken), arguments.Identifier, place, Has, cancellationToken, arguments.ReadyMade);
        return ResponseFrom(new AddTileResult(tile is null ? null : await Describe(await drafts.FindDashboard(DashboardId, cancellationToken), tile, tile.Placement, isHidden: false, null, await Editor(cancellationToken), cancellationToken), problem));
    }

    /// <summary>Removes a tile from the user's draft.</summary>
    /// <param name="arguments">The tile.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether it was removed, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<ChangeResult>> RemoveTile(RemoveTileArguments arguments, CancellationToken cancellationToken) =>
        Changed(await commands.RemoveTile(DashboardId, await CanUpdate(cancellationToken), arguments.TileId, cancellationToken));

    /// <summary>Adds a view to the user's draft, or changes one.</summary>
    /// <param name="arguments">The view; what is null in it stays as it is.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The view's ID, or why it was refused.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<SaveViewResult>> SaveView(SaveViewArguments arguments, CancellationToken cancellationToken)
    {
        var (viewId, problem) = await Views.Save(DashboardId, await CanUpdate(cancellationToken), await Has(ReportingPermissions.ManageAccess), arguments,
            (await Editor(cancellationToken)).FilterContext, cancellationToken);
        return ResponseFrom(new SaveViewResult(viewId, problem));
    }

    /// <summary>
    /// Lists the filters a view can have rules for, and its rules, in the user's draft: the filters any tile of the dashboard reads, also ones the dashboard
    /// doesn't have, and those of the rules.
    /// </summary>
    /// <param name="arguments">The view.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The filters with the values the user may choose; none for a view that is gone, or without the permission to edit.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<ViewFilterList>> ListViewFilters(ViewArguments arguments, CancellationToken cancellationToken)
    {
        if (!await CanUpdate(cancellationToken) || (await drafts.ReadViews(DashboardId, cancellationToken)).FirstOrDefault(item => item.Id == arguments.ViewId) is not { } view)
        {
            return ResponseFrom(new ViewFilterList([], [], new Dictionary<string, ViewFilterArguments>()));
        }

        var dashboard = await drafts.FindDashboard(DashboardId, cancellationToken);
        var viewer = await Editor(cancellationToken);
        var listed = await filters.List(dashboard, viewer.EditedTiles ?? [], viewer, cancellationToken, ruled: [view]);

        // Rules by the identifiers listed, because the browser compares letter by letter and a stored one may differ in case.
        return ResponseFrom(new ViewFilterList(listed, [.. listed.Select(filter => filter.Identifier).Where(filter => dashboard?.Has(filter) == true)],
            listed.Where(filter => view.FindFilter(filter.Identifier) is not null).ToDictionary(filter => filter.Identifier, filter => Describe(view.FindFilter(filter.Identifier)!))));
    }

    /// <summary>Describes a view's rule for the client.</summary>
    /// <param name="rule">The rule.</param>
    /// <returns>The rule as the panel changes it.</returns>
    private static ViewFilterArguments Describe(ViewFilterRule rule) => new() { Mode = rule.Mode.ToString(), Values = [.. rule.Values] };

    /// <summary>Lists the filters the dashboard has and those it can have, in the user's draft, with the tiles that use each.</summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The filters; none without the permission to edit.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<ManagedFilterList>> ListFilters(CancellationToken cancellationToken) =>
        ResponseFrom(await filterList.List(DashboardId, await CanUpdate(cancellationToken), Has, cancellationToken));

    /// <summary>Changes in the user's draft which filters the dashboard has, the values it opens with, and whether selecting any chart item filters it.</summary>
    /// <param name="arguments">The filters.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether they were changed, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<ChangeResult>> SaveFilters(SaveFiltersArguments arguments, CancellationToken cancellationToken) =>
        Changed(await filterList.Save(DashboardId, await CanUpdate(cancellationToken), arguments, Has, (await Editor(cancellationToken)).FilterContext, cancellationToken));

    /// <summary>Lists the values of a filter that the dashboard can open with, for the user.</summary>
    /// <param name="arguments">The filter.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The filter with its choices; empty when the dashboard can't have it, or without the permission to edit.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<FilterValueList>> ListFilterValues(FilterArguments arguments, CancellationToken cancellationToken) =>
        ResponseFrom(new FilterValueList(await filterList.FindSelectable(DashboardId, await CanUpdate(cancellationToken), arguments.Filter, Has, cancellationToken) is { } dashboard
            ? await filters.Find(arguments.Filter, dashboard, (await Editor(cancellationToken)).FilterContext, cancellationToken) : null));

    /// <summary>Deletes a view from the user's draft.</summary>
    /// <param name="arguments">The view.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether it was deleted, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<ChangeResult>> RemoveView(ViewArguments arguments, CancellationToken cancellationToken) =>
        Changed(await Views.Remove(DashboardId, await CanUpdate(cancellationToken), await Has(ReportingPermissions.ManageAccess), arguments.ViewId, cancellationToken));

    /// <summary>Lists who can be chosen to see a new view.</summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The roles and users.</returns>
    [PageCommand(Permission = ReportingPermissions.ManageAccess)]
    public async Task<ICommandResponse<ViewPeople>> ListViewPeople(CancellationToken cancellationToken) =>
        ResponseFrom(await Views.ListPeople(DashboardId, await CanUpdate(cancellationToken) && await Has(ReportingPermissions.ManageAccess), cancellationToken));

    /// <summary>Lists what the picker offers this user: ready-made tiles, custom widgets and data sources.</summary>
    /// <returns>The items in the order of the dialog.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<PickerResult>> ListComponents() => ResponseFrom(new PickerResult(await commands.ListAddable(Has)));

    /// <summary>Finds the people who can open this dashboard but can't see some of its tiles, for the editors' warning.</summary>
    /// <param name="arguments">Whether the user's unsaved changes count.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Who is missing what; nobody when it can't be found out, which is logged.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<MissingAccessResult>> ListMissingAccess(DraftArguments arguments, CancellationToken cancellationToken)
    {
        try
        {
            // Created here and not with the page, because it needs Kentico's internal services: without them only the warning is lost.
            var finder = services.GetRequiredService<MissingAccessFinder>();
            (StoredDashboard?, IReadOnlyList<StoredTile>, IReadOnlyList<StoredView>)? draft = arguments.Draft
                ? (await drafts.FindDashboard(DashboardId, cancellationToken), (await drafts.Read(DashboardId, cancellationToken)).Tiles, await drafts.ReadViews(DashboardId, cancellationToken))
                : null;
            return ResponseFrom(await finder.Find(DashboardId, await CanUpdate(cancellationToken), await ReportViewer.SignedInId(users), cancellationToken, draft));
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            MissingAccessFailed(logger, exception, DashboardId);
            return ResponseFrom(MissingAccessResult.None);
        }
    }

    /// <summary>Gets what changes views. Created on use and not with the page, because it needs Kentico's internal services: without them only views can't be changed.</summary>
    private ViewCommands Views => services.GetRequiredService<ViewCommands>();

    /// <summary>Reads the dashboard as the user may see it.</summary>
    /// <param name="draft">Whether the user's unsaved changes count; ignored without the permission to edit.</param>
    /// <param name="viewId">The view the user chose, 0 for the whole dashboard; null for what they start on.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The tiles, their filters, when the user made changes that aren't saved, and the views.</returns>
    private async Task<TileListResult> Read(bool draft, int? viewId, CancellationToken cancellationToken)
    {
        bool canUpdate = await CanUpdate(cancellationToken);
        bool canManageAccess = canUpdate && await Has(ReportingPermissions.ManageAccess);
        var (edited, since) = canUpdate ? await drafts.Read(DashboardId, cancellationToken) : ([], null);
        var viewer = await Viewer();
        var dashboard = await access.Find(DashboardId, cancellationToken);
        IReadOnlyList<StoredTile> tiles;
        IReadOnlyList<StoredView> views;
        StoredView? view;
        if (draft && canUpdate)
        {
            views = await drafts.ReadViews(DashboardId, cancellationToken);
            view = views.FirstOrDefault(item => item.Id == viewId);
            tiles = StoredView.Arrange(edited, view);
            dashboard = await drafts.FindDashboard(DashboardId, cancellationToken);
            viewer = viewer.Editing(edited);
        }
        else
        {
            (tiles, var sheets, int shown) = await visibility.Arrange(DashboardId, viewer, cancellationToken, viewId);
            views = sheets.Views;
            view = views.FirstOrDefault(item => item.Id == shown);
        }

        var audience = (await access.FindWhole(DashboardId, cancellationToken))?.Audience;

        DashboardView Offer(StoredView? item, SheetAudience who) =>
            new(item?.Id ?? 0, item?.Name ?? ReportingText.Get("views.wholedashboard"), canUpdate ? item?.Places.Select(place => place.TileId).ToList() : null,
                canManageAccess ? who.IsRestricted : null, canManageAccess ? who.Roles : null, canManageAccess ? who.Users : null, who.HasPeople,
                canUpdate ? item?.Filters.ToDictionary(rule => rule.Key, rule => Describe(rule.Value)) : null);

        var stored = await visibility.List(tiles, viewer, cancellationToken);
        return new TileListResult(await Describe(dashboard, stored, view, canUpdate, viewer, cancellationToken),
            await filters.List(dashboard, stored.Where(item => item.IsVisible).Select(item => item.Tile), viewer, cancellationToken, view),
            since?.WithOffset(timeProvider.LocalTimeZone)?.ToString("O", CultureInfo.InvariantCulture),
            [.. views.Select(item => Offer(item, item.Audience))],
            view?.Id ?? 0, audience is null ? null : Offer(null, audience), canUpdate ? dashboard?.Filters.Count ?? 0 : 0);
    }

    /// <summary>Finds the tile and view a load or export names among the user's unsaved changes, when it asks for those.</summary>
    /// <param name="arguments">The tile, and whether the unsaved changes count.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>
    /// Null when it asks for a tile or view the user isn't editing. Otherwise the tile, or null when the saved one is meant; the view, or null for the whole
    /// dashboard; the dashboard with the unsaved filters, or null for the saved one; and the user.
    /// </returns>
    private async Task<(StoredTile? Draft, StoredView? View, StoredDashboard? Dashboard, ReportViewer Viewer)?> FindDraft(LoadTileArguments arguments, CancellationToken cancellationToken)
    {
        if (!arguments.Draft || !await CanUpdate(cancellationToken))
        {
            return (null, null, null, await Viewer());
        }

        var draft = await commands.Find(DashboardId, arguments.TileId, cancellationToken);
        var view = arguments.ViewId is null or 0 ? null
            : (await drafts.ReadViews(DashboardId, cancellationToken)).FirstOrDefault(item => item.Id == arguments.ViewId && item.Shows(arguments.TileId));
        return draft is not null && (arguments.ViewId is null or 0 || view is not null)
            ? (draft, view, await drafts.FindDashboard(DashboardId, cancellationToken), await Editor(cancellationToken))
            : null;
    }

    /// <summary>Gives the signed-in user with their access.</summary>
    /// <returns>The user.</returns>
    private Task<ReportViewer> Viewer() => ReportViewer.SignedIn(users, workspacePermissions, Has);

    /// <summary>Gives the signed-in user as the editor of this dashboard, so that filters offer the values in the data of the tiles they are editing.</summary>
    /// <param name="cancellationToken">Cancels reading the tiles.</param>
    /// <returns>The user.</returns>
    private async Task<ReportViewer> Editor(CancellationToken cancellationToken) => (await Viewer()).Editing((await drafts.Read(DashboardId, cancellationToken)).Tiles);

    /// <summary>Logs that missing access couldn't be found out.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">What was thrown.</param>
    /// <param name="dashboardId">The dashboard's ID.</param>
    [LoggerMessage(EventId = 20, EventName = "MISSING_ACCESS_FAILED", Level = LogLevel.Warning, Message = "Finding who can't see tiles of dashboard {DashboardId} failed.")]
    private static partial void MissingAccessFailed(ILogger logger, Exception exception, int dashboardId);

    /// <summary>Tells whether the current user may edit this dashboard, which takes seeing the whole of it.</summary>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>True when they may.</returns>
    private async Task<bool> CanUpdate(CancellationToken cancellationToken) =>
        await Has(SystemPermissions.UPDATE) && await access.FindWhole(DashboardId, cancellationToken) is not null;

    /// <summary>Tells whether the current user has a permission of the Dashboards application.</summary>
    /// <param name="permission">The permission's name.</param>
    /// <returns>True when granted.</returns>
    private async Task<bool> Has(string permission) => (await permissions.Evaluate(permission)).Succeeded;

    /// <summary>
    /// Describes the tiles the client gets. Editors get every tile at its stored place, with the hidden ones marked, because they arrange the
    /// layout for everyone. Others get only the tiles they may see, moved up over the rows the hidden ones leave empty.
    /// </summary>
    /// <param name="dashboard">The dashboard, with the filters it has; null when it is gone.</param>
    /// <param name="stored">Every tile of the dashboard, and whether the user may see it.</param>
    /// <param name="view">The view they are on; null for the whole dashboard.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="viewer">The user.</param>
    /// <param name="cancellationToken">Cancels naming filter values.</param>
    /// <returns>The tiles without their data.</returns>
    private async Task<IReadOnlyList<DashboardTile>> Describe(StoredDashboard? dashboard, IReadOnlyList<(StoredTile Tile, bool IsVisible)> stored, StoredView? view, bool canUpdate,
        ReportViewer viewer, CancellationToken cancellationToken)
    {
        var described = new List<DashboardTile>();
        if (canUpdate)
        {
            foreach (var (tile, isVisible) in stored)
            {
                described.Add(await Describe(dashboard, tile, tile.Placement, !isVisible, view, viewer, cancellationToken));
            }

            return described;
        }

        StoredTile[] shown = [.. stored.Where(item => item.IsVisible).Select(item => item.Tile)];
        var places = TileLayoutRules.CloseRows([.. shown.Select(tile => tile.Placement)], stored.Where(item => !item.IsVisible).Select(item => item.Tile.Placement));
        foreach (var (tile, place) in shown.Zip(places))
        {
            described.Add(await Describe(dashboard, tile, place, isHidden: false, view, viewer, cancellationToken));
        }

        return described;
    }

    /// <summary>Describes a stored tile for the client: its place, sizes, filters and the view parts its footnotes use.</summary>
    /// <param name="dashboard">Its dashboard, which gives its filters their choices; null when it is gone.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="place">Where the client shows it.</param>
    /// <param name="isHidden">Whether the user may not see its data.</param>
    /// <param name="shownOn">The view it is on; null for the whole dashboard.</param>
    /// <param name="viewer">The user.</param>
    /// <param name="cancellationToken">Cancels naming filter values.</param>
    /// <returns>The tile without its data.</returns>
    private async Task<DashboardTile> Describe(StoredDashboard? dashboard, StoredTile tile, TilePlacement place, bool isHidden, StoredView? shownOn, ReportViewer viewer, CancellationToken cancellationToken)
    {
        var component = registry.FindFor(tile);
        var schema = component?.Schema;
        DashboardTileView? view = null;
        if (schema is not null && ReportViews.TryRead(tile.View, out var read) && read!.Kind is { } kind)
        {
            schema = schema.ForDate(read.Date) ?? schema;
            view = new DashboardTileView(kind.ToString(), read.Grain.ToString(), read.TopN, read.Other,
                read.GroupBy.Count > 0 ? schema.Find(read.GroupBy[0])?.DisplayName : null);
        }

        // What the view or dashboard sets and which filters people can use are part of the version, because the client keeps the data of tiles whose version stays the same
        // when it opens another view or the dashboard gets another list of filters.
        var filters = tileFilters.Of(tile, dashboard);
        var rules = filters.Select(filter => new { Rule = FilterRules.Find(filter.Identifier, dashboard, shownOn), Follows = FilterRules.Follows(filter.Identifier, dashboard, shownOn) }).ToList();
        string version = tile.LastModified.ToString("O", CultureInfo.InvariantCulture)
            + (rules.Count == 0 ? string.Empty : $"#{Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(rules)))}");
        return new DashboardTile(place.TileId, tile.Title, tile.Description, place.X, place.Y, place.Width, place.Height, component?.MinWidth ?? 1, component?.MinHeight ?? 1,
            [.. tileFilters.Reaching(tile, dashboard, shownOn).Select(filter => filter.Identifier)],
            isHidden ? [] : [.. (await filterChoices.DescribeFixed(filters, tile, shownOn, viewer.FilterContext, cancellationToken))
                .Select(text => new DashboardFixedFilter(text.Key, text.Value))],
            schema is null || schema.TimeDimension is not null, component?.IsStatic == true,
            component?.DisplayNameFor(customerDataPlatform.IsEnabled), view,
            version, isHidden);
    }

    /// <summary>Reads the places the client sent.</summary>
    /// <param name="places">The places; null when the client sent none.</param>
    /// <returns>The places as the layout rules read them.</returns>
    private static List<TilePlacement> Placements(List<TilePlace>? places) =>
        [.. (places ?? []).Select(place => new TilePlacement(place.TileId, place.X, place.Y, place.Width, place.Height))];

    /// <summary>Turns a command's refusal into its response.</summary>
    /// <param name="problem">Why it was refused; null when saved.</param>
    /// <returns>The response.</returns>
    private ICommandResponse<ChangeResult> Changed(string? problem) => ResponseFrom(new ChangeResult(problem is null, problem));

    /// <summary>Reads a date the client sent as yyyy-MM-dd.</summary>
    /// <param name="value">The text.</param>
    /// <param name="day">The date.</param>
    /// <returns>False when it isn't a date in that form.</returns>
    private static bool TryParseDay(string? value, out DateOnly day) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
}
