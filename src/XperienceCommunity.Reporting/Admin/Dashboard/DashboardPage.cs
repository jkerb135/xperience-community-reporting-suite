using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

using CMS.EmailEngine;
using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Export;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Views;

[assembly: UIPage(
    parentType: typeof(DashboardSectionPage),
    slug: "dashboard",
    uiPageType: typeof(DashboardPage),
    name: "Dashboard",
    templateName: "@xperience-community/reporting/Dashboard",
    order: 100,
    Icon = Icons.Graph)]

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>
/// One dashboard: its range bar, Filters panel and tile grid, and in edit mode the layout, picker and tile commands. Every command reads the
/// dashboard from the URL and checks its permission on the server.
/// </summary>
/// <param name="access">Reads the dashboard when the user can open it.</param>
/// <param name="tiles">Reads the dashboard's tiles.</param>
/// <param name="loader">Loads one tile's data.</param>
/// <param name="exporter">Exports one tile.</param>
/// <param name="commands">Changes tiles.</param>
/// <param name="registry">The registered data sources, widgets and filters.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="permissions">Evaluates the user's permissions in the Dashboards application.</param>
/// <param name="workspacePermissions">Evaluates the user's access to the workspaces tiles read from.</param>
/// <param name="users">Gives the signed-in user.</param>
/// <param name="services">Creates the filters, to read their options, what finds missing access, and what changes the user's subscription.</param>
/// <param name="emails">Tells whether the site can send email.</param>
/// <param name="timeProvider">Gives today's date in the server's time zone.</param>
/// <param name="options">The longest range, and whether dashboards are sent by email.</param>
/// <param name="logger">Receives a failed look for missing access.</param>
[UIEvaluatePermission(SystemPermissions.VIEW)]
internal sealed partial class DashboardPage(
    DashboardAccess access,
    ITileStore tiles,
    TileLoader loader,
    TileExporter exporter,
    DashboardCommands commands,
    ReportRegistry registry,
    CustomerDataPlatformDetector customerDataPlatform,
    IUIPermissionEvaluator permissions,
    IWorkspacePermissionEvaluator workspacePermissions,
    IAuthenticatedUserAccessor users,
    IServiceProvider services,
    IEmailService emails,
    TimeProvider timeProvider,
    IOptions<ReportingOptions> options,
    ILogger<DashboardPage> logger) : Page<DashboardClientProperties>
{
    /// <summary>Writes results for the client: camel case, enums as names, the result's shape as "shape".</summary>
    private static readonly JsonSerializerOptions ResultJson = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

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
        var stored = await tiles.List(DashboardId, CancellationToken.None);
        properties.DashboardId = DashboardId;
        properties.Name = dashboard.DisplayName;
        properties.DefaultRangeDays = dashboard.DefaultRangeDays;
        properties.MaxRangeDays = options.Value.MaxRangeDays;
        properties.Today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        properties.CanUpdate = await Has(SystemPermissions.UPDATE);
        properties.CanExport = await Has(ReportingPermissions.Export);
        properties.CanEmail = EmailSubscriptions.IsOn(options.Value, emails);
        properties.Tiles = [.. stored.Select(Describe)];

        // The bar shows each filter a tile on this dashboard reads, once, in the order the tiles declare them.
        var filters = new List<DashboardFilter>();
        foreach (var filter in stored.SelectMany(tile => registry.FindComponent(tile.ComponentIdentifier)?.Filters ?? []).DistinctBy(filter => filter.Identifier))
        {
            var choices = await ((ReportFilter)services.GetRequiredService(filter.FilterType)).GetOptions(CancellationToken.None);
            filters.Add(new DashboardFilter(filter.Identifier, filter.DisplayName, choices));
        }

        properties.Filters = filters;
        return properties;
    }

    /// <summary>Loads one tile for the range and filter values; the client gets the outcome's state and data, nothing more.</summary>
    /// <param name="arguments">The tile, range and filter values.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The tile's state, message and result.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<LoadTileResult>> LoadTile(LoadTileArguments arguments, CancellationToken cancellationToken)
    {
        if (!TryParseDay(arguments.From, out var from) || !TryParseDay(arguments.To, out var to))
        {
            return ResponseFrom(new LoadTileResult(nameof(TileState.InvalidRequest), "The range isn't a valid pair of dates.", null, null));
        }

        var outcome = await loader.Load(DashboardId, arguments.TileId, from, to, arguments.Filters ?? [], Has, workspacePermissions.CanView,
            await Has(SystemPermissions.UPDATE), cancellationToken);
        return ResponseFrom(new LoadTileResult(outcome.State.ToString(), outcome.Message, outcome.ComponentIdentifier,
            outcome.Result is null ? null : JsonSerializer.Serialize(outcome.Result, ResultJson)));
    }

    /// <summary>Exports one tile as a CSV file for the range and filter values, and logs who did.</summary>
    /// <param name="arguments">The tile, range and filter values.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The file, or no file and a message that says why.</returns>
    [PageCommand(Permission = ReportingPermissions.Export)]
    public async Task<ICommandResponse<ExportTileResult>> ExportTile(LoadTileArguments arguments, CancellationToken cancellationToken)
    {
        if (!TryParseDay(arguments.From, out var from) || !TryParseDay(arguments.To, out var to))
        {
            return ResponseFrom(new ExportTileResult(null, null)).AddErrorMessage("The range isn't a valid pair of dates.");
        }

        var export = await exporter.Export(DashboardId, arguments.TileId, from, to, arguments.Filters ?? [], await UserId(), Has, workspacePermissions.CanView, cancellationToken);
        var response = ResponseFrom(new ExportTileResult(export.FileName, export.Content));
        return export.Problem is null
            ? response.AddSuccessMessage(export.Rows == 1 ? "Exported 1 row." : $"Exported {export.Rows.ToString("N0", CultureInfo.CurrentCulture)} rows.")
            : response.AddErrorMessage(export.Problem);
    }

    /// <summary>Lists the dashboard's tiles as stored now, so the client can reload the tiles whose settings changed.</summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The tiles in reading order.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<TileListResult>> ListTiles(CancellationToken cancellationToken) =>
        ResponseFrom(new TileListResult([.. (await tiles.List(DashboardId, cancellationToken)).Select(Describe)]));

    /// <summary>Replaces the layout; a layout with any problem, or based on one that is no longer stored, is refused whole.</summary>
    /// <param name="arguments">Every tile's place, before and after the change.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether it was saved, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<ChangeResult>> SaveLayout(SaveLayoutArguments arguments, CancellationToken cancellationToken) =>
        Changed(await commands.SaveLayout(DashboardId, await Has(SystemPermissions.UPDATE),
            Placements(arguments.Previous), Placements(arguments.Tiles), cancellationToken));

    /// <summary>Adds a tile of a data source or widget at the given place, or at the first free spot.</summary>
    /// <param name="arguments">The data source or widget, and the place.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The new tile, or why it wasn't added.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<AddTileResult>> AddTile(AddTileArguments arguments, CancellationToken cancellationToken)
    {
        TilePlacement? place = arguments.Place is { } wanted ? new TilePlacement(0, wanted.X, wanted.Y, wanted.Width, wanted.Height) : null;
        var (tile, problem) = await commands.AddTile(DashboardId, await Has(SystemPermissions.UPDATE), arguments.ComponentIdentifier, place, Has, cancellationToken);
        return ResponseFrom(new AddTileResult(tile is null ? null : Describe(tile), problem));
    }

    /// <summary>Removes a tile of the dashboard.</summary>
    /// <param name="arguments">The tile.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether it was removed, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<ChangeResult>> RemoveTile(RemoveTileArguments arguments, CancellationToken cancellationToken) =>
        Changed(await commands.RemoveTile(DashboardId, await Has(SystemPermissions.UPDATE), arguments.TileId, cancellationToken));

    /// <summary>Lists what the picker offers: the data sources and widgets this user may use with the site's contact model.</summary>
    /// <returns>The items, data sources first, each group by name.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<PickerResult>> ListComponents()
    {
        var withCustomerDataPlatform = customerDataPlatform.IsEnabled;
        var usable = await registry.ListUsable(withCustomerDataPlatform, Has);
        return ResponseFrom(new PickerResult([.. usable
            .Select(component => new PickerItem(component.Identifier, component.DisplayNameFor(withCustomerDataPlatform), component.Description,
                component.IconName, component.Kind == ReportComponentKind.Widget,
                component.DefaultWidth, component.DefaultHeight, component.MinWidth, component.MinHeight))
            .OrderBy(item => item.IsWidget)
            .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)]));
    }

    /// <summary>Finds the people who can open this dashboard but can't see some of its tiles, for the editors' warning.</summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Who is missing what; nobody when it can't be found out, which is logged.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<MissingAccessResult>> ListMissingAccess(CancellationToken cancellationToken)
    {
        try
        {
            // Created here and not with the page, because it needs Kentico's internal services: without them only the warning is lost.
            var finder = services.GetRequiredService<MissingAccessFinder>();
            return ResponseFrom(await finder.Find(DashboardId, await Has(SystemPermissions.UPDATE), await UserId(), cancellationToken));
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            MissingAccessFailed(logger, exception, DashboardId);
            return ResponseFrom(MissingAccessResult.None);
        }
    }

    /// <summary>Reads the signed-in user's own subscription to this dashboard by email.</summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The user's address and subscription.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<SubscriptionResult>> GetSubscription(CancellationToken cancellationToken) =>
        ResponseFrom(await Subscriptions.Get(DashboardId, await UserId(), cancellationToken));

    /// <summary>Subscribes the signed-in user to this dashboard, or changes their subscription.</summary>
    /// <param name="arguments">When to send it, and the filters.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether it was saved, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<ChangeResult>> SaveSubscription(SubscriptionChoice arguments, CancellationToken cancellationToken) =>
        Told(await Subscriptions.Save(DashboardId, await UserId(), arguments, cancellationToken), "You will get this dashboard by email.");

    /// <summary>Ends the signed-in user's subscription to this dashboard.</summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>That it was ended.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<ChangeResult>> StopSubscription(CancellationToken cancellationToken)
    {
        await Subscriptions.Stop(DashboardId, await UserId(), cancellationToken);
        return Told(null, "You no longer get this dashboard by email.");
    }

    /// <summary>Sends the signed-in user one report with the given choices, without saving them.</summary>
    /// <param name="arguments">Which days it covers, and the filters.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether it was sent, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<ChangeResult>> SendReportNow(SubscriptionChoice arguments, CancellationToken cancellationToken) =>
        Told(await Subscriptions.SendNow(DashboardId, await UserId(), arguments, cancellationToken), "The email is on its way.");

    /// <summary>Gets what changes the user's subscription. Created when needed, because it needs Kentico's internal services.</summary>
    private EmailSubscriptions Subscriptions => services.GetRequiredService<EmailSubscriptions>();

    /// <summary>Gives the signed-in user's ID.</summary>
    /// <returns>The ID; 0, which is nobody's, without a user.</returns>
    private async Task<int> UserId() => (await users.Get())?.UserID ?? 0;

    /// <summary>Logs that missing access couldn't be found out.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">What was thrown.</param>
    /// <param name="dashboardId">The dashboard's ID.</param>
    [LoggerMessage(EventId = 20, EventName = "MISSING_ACCESS_FAILED", Level = LogLevel.Warning, Message = "Finding who can't see tiles of dashboard {DashboardId} failed.")]
    private static partial void MissingAccessFailed(ILogger logger, Exception exception, int dashboardId);

    /// <summary>Tells whether the current user has a permission of the Dashboards application.</summary>
    /// <param name="permission">The permission's name.</param>
    /// <returns>True when granted.</returns>
    private async Task<bool> Has(string permission) => (await permissions.Evaluate(permission)).Succeeded;

    /// <summary>Describes a stored tile for the client: its place, sizes, filters and the view parts its footnotes use.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The tile without its data.</returns>
    private DashboardTile Describe(StoredTile tile)
    {
        var component = registry.FindComponent(tile.ComponentIdentifier) is { } found && found.Kind == tile.Kind ? found : null;
        var schema = component?.Schema;
        DashboardTileView? view = null;
        if (schema is not null && ReportViews.TryRead(tile.View, out var read) && read!.Kind is { } kind)
        {
            view = new DashboardTileView(kind.ToString(), read.Grain.ToString(), read.TopN, read.Other,
                read.GroupBy.Count > 0 ? schema.Find(read.GroupBy[0])?.DisplayName : null);
        }

        var place = tile.Placement;
        return new DashboardTile(place.TileId, tile.Title, tile.Description, place.X, place.Y, place.Width, place.Height, component?.MinWidth ?? 1, component?.MinHeight ?? 1,
            [.. component?.Filters.Select(filter => filter.Identifier) ?? []], schema is null || schema.TimeDimension is not null,
            component?.DisplayNameFor(customerDataPlatform.IsEnabled), view,
            tile.LastModified.ToString("O", CultureInfo.InvariantCulture));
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

    /// <summary>Turns a command's refusal into its response, and shows a message when there is none.</summary>
    /// <param name="problem">Why it was refused; null when done.</param>
    /// <param name="done">The message.</param>
    /// <returns>The response.</returns>
    private ICommandResponse<ChangeResult> Told(string? problem, string done) => problem is null ? Changed(null).AddSuccessMessage(done) : Changed(problem);

    /// <summary>Reads a date the client sent as yyyy-MM-dd.</summary>
    /// <param name="value">The text.</param>
    /// <param name="day">The date.</param>
    /// <returns>False when it isn't a date in that form.</returns>
    private static bool TryParseDay(string? value, out DateOnly day) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
}
