using System.ComponentModel;

using Microsoft.Extensions.Logging;

using ModelContextProtocol;
using ModelContextProtocol.Server;

using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.Mcp;

/// <summary>The MCP tools, created for each call.</summary>
/// <param name="functions">Does the work.</param>
/// <param name="logger">Receives the tool, the code name or identifier and the result of each call; never settings values or the secret.</param>
internal sealed partial class ReportingTools(ReportingAssistantFunctions functions, ILogger<ReportingTools> logger)
{
    /// <summary>Lists the data sources and widgets.</summary>
    /// <returns>The components.</returns>
    [McpServerTool(Name = "list_components", ReadOnly = true, OpenWorld = false)]
    [Description("""
        Lists what this Xperience by Kentico site can show on report dashboards. Call this first, before building or changing a dashboard.
        A dashboard is a 12-column grid of tiles; each tile shows one component:
        - A "dataSource" is queried through a view you choose. Use its "measures" identifiers as the view's measures and its "fields" identifiers as groupBy or splitBy. Only the kinds in "views" work.
        - A "widget" draws itself and takes no view.
        "identifier" goes into a tile's "component". Widths are in columns, heights in rows. Skip components whose "availableOnThisSite" is false: their tiles don't load here.
        "filters" are lists of choices the dashboard's viewer sets; you can't set them.
        Next: for each component you want whose "hasSettings" is true, call get_component_settings. Then call save_dashboard.
        """)]
    public IReadOnlyList<AssistantComponent> ListComponents()
    {
        var components = functions.ListComponents();
        Called(logger, "list_components", null, $"{components.Count} components");
        return components;
    }

    /// <summary>Describes a component's settings.</summary>
    /// <param name="component">The component's identifier.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="McpException">When no component has the identifier.</exception>
    [McpServerTool(Name = "get_component_settings", ReadOnly = true, OpenWorld = false)]
    [Description("""
        Describes the settings of one data source or widget from list_components. Call it before saving a tile of a component whose "hasSettings" is true.
        Put values in the tile's "settings" object under each setting's "name". "schema" is the JSON schema of the value, "defaultValue" applies when you leave the setting out, and a "required" setting without a usable default needs a value.
        When "choices" is given, use the "value" of one of them, not its "text". When "choicesNote" says the choices can't be listed, don't guess a value: ask the developer for it, or read it from an existing dashboard with get_dashboard.
        Next: save_dashboard.
        """)]
    public async Task<IReadOnlyList<AssistantSetting>> GetComponentSettings(
        [Description("The \"identifier\" from list_components.")] string component, CancellationToken cancellationToken)
    {
        var settings = await functions.GetSettings(component, cancellationToken);
        Called(logger, "get_component_settings", component, settings is null ? "not found" : $"{settings.Count} settings");
        return settings ?? throw new McpException($"No data source or widget is registered as '{component}'. Call list_components for the identifiers.");
    }

    /// <summary>Lists the dashboards.</summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The dashboards.</returns>
    [McpServerTool(Name = "list_dashboards", ReadOnly = true, OpenWorld = false)]
    [Description("""
        Lists the report dashboards of this site: code name, display name and number of tiles. Call it to find the code name of a dashboard the developer mentions, or to see which code names are taken.
        Next: get_dashboard to read one, or check_dashboard to see whether its tiles load.
        """)]
    public async Task<IReadOnlyList<AssistantDashboardSummary>> ListDashboards(CancellationToken cancellationToken)
    {
        var dashboards = await functions.ListDashboards(cancellationToken);
        Called(logger, "list_dashboards", null, $"{dashboards.Count} dashboards");
        return dashboards;
    }

    /// <summary>Reads a dashboard.</summary>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The dashboard.</returns>
    /// <exception cref="McpException">When no dashboard has the code name.</exception>
    [McpServerTool(Name = "get_dashboard", ReadOnly = true, OpenWorld = false)]
    [Description("""
        Reads one dashboard with all its tiles, in exactly the shape save_dashboard takes. Call it right before changing a dashboard, every time: people also edit dashboards in the admin.
        To change it, edit the result and pass all of it, including the tiles you didn't touch, to save_dashboard with replace set to true. Tiles you leave out are deleted.
        "workspace" is the code name of the workspace whose people can open the dashboard; without it, everyone who can open Dashboards can.
        A data source tile without a "view" isn't configured yet. It returns no report data.
        """)]
    public async Task<AssistantDashboard> GetDashboard(
        [Description("The dashboard's code name, from list_dashboards.")] string codeName, CancellationToken cancellationToken)
    {
        var dashboard = await functions.GetDashboard(codeName, cancellationToken);
        Called(logger, "get_dashboard", codeName, dashboard is null ? "not found" : $"{dashboard.Tiles.Count} tiles");
        return dashboard ?? throw NotFound(codeName);
    }

    /// <summary>Creates or replaces a dashboard.</summary>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <param name="displayName">The name shown to admin users.</param>
    /// <param name="tiles">All tiles.</param>
    /// <param name="defaultRangeDays">The date range, in days, the dashboard opens with.</param>
    /// <param name="replace">Whether an existing dashboard is replaced.</param>
    /// <param name="workspace">The code name of the workspace the dashboard belongs to.</param>
    /// <param name="filters">The identifiers of the filters people can choose on it.</param>
    /// <param name="filterValues">The values it opens with by filter identifier.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>What was done, or every problem.</returns>
    [McpServerTool(Name = "save_dashboard", ReadOnly = false, Destructive = true, OpenWorld = false)]
    [Description("""
        Creates a report dashboard on the developer's local site, or replaces one. Call list_components, and get_component_settings where needed, first.
        "status" tells what happened. "created" or "replaced": saved. "refused": nothing was written; "problems" lists everything wrong, each naming its tile by number and title. Fix all of them and call this again.
        An existing code name is refused unless replace is true. Replacing overwrites the display name, range, every tile and, when given, the workspace, including changes made in the admin, so read the dashboard with get_dashboard first and send all its tiles back. Only replace a dashboard the developer asked you to change.
        A tile sent without "settings" is saved even when its component has required settings; check_dashboard then reports it as "needsConfiguration".
        Only administrators can see a new dashboard until someone chooses roles and users on its General page in the admin; tell the developer so. Replacing keeps who can see it.
        Tiles are on a 12-column grid and can't overlap. Leave out x and y to have a tile placed at the first free spot, and width and height for the component's default size.
        Next: call check_dashboard to see whether every tile loads.
        """)]
    public async Task<AssistantSaveResult> SaveDashboard(
        [Description("Code name that identifies the dashboard, for example \"Acme.StorePerformance\": letters, digits, dots, underscores and hyphens, no spaces.")] string codeName,
        [Description("The name shown to admin users.")] string displayName,
        [Description("All tiles of the dashboard.")] IReadOnlyList<AssistantTile> tiles,
        [Description("The date range, in days, the dashboard opens with: 7, 30 or 90.")] int defaultRangeDays = DashboardInfo.DefaultRangeDays,
        [Description("True to replace the dashboard that already has this code name.")] bool replace = false,
        [Description("Code name of a workspace, to let only people who can view it in Content hub or Forms open the dashboard. Left out: a replaced dashboard keeps its workspace, and a new one belongs to none. An empty text takes a replaced dashboard out of its workspace; do that only when the developer asks, because it opens the dashboard to more people.")] string? workspace = null,
        [Description("Identifiers of the filters people can choose on the dashboard, of those list_components gives for its tiles' components. Left out: a new dashboard has none, though selecting a chart item still filters the other tiles. A replaced dashboard keeps its filters besides these.")] IReadOnlyList<string>? filters = null,
        [Description("The values the dashboard opens with, by the identifier of one of its filters, for example {\"XperienceReporting.Country\": [\"US\"]}; people can choose others. Every filter here must be in filters too. Left out: every filter opens at All. A replaced dashboard keeps the values of the filters you leave out.")] IReadOnlyDictionary<string, IReadOnlyList<string>>? filterValues = null,
        CancellationToken cancellationToken = default)
    {
        var result = await functions.Save(new AssistantDashboard(codeName, displayName, defaultRangeDays, workspace, tiles) { Filters = filters, FilterValues = filterValues }, replace, cancellationToken);
        Called(logger, "save_dashboard", codeName, result.Problems is null ? result.Status : $"{result.Status}, {result.Problems.Count} problems");
        return result;
    }

    /// <summary>Loads every tile of a dashboard and reports how each went.</summary>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <param name="days">The days loaded.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The tiles' states.</returns>
    /// <exception cref="McpException">When no dashboard has the code name, or the range isn't allowed.</exception>
    [McpServerTool(Name = "check_dashboard", ReadOnly = true, OpenWorld = false)]
    [Description("""
        Loads every tile of a dashboard and tells how each went. Call it after every save_dashboard. It never returns report data, only states and counts, so you can't tell whether a number is right: ask the developer to look.
        "state" per tile:
        - "loaded": it works. "shape" is number, series, breakdown, table or empty; "count" is the number of points or rows. A count of 0 means there is no data in the range: try more days, and check the tile's settings, before calling it done. A number always counts 1, even when its value is 0.
        - "needsConfiguration": a data source tile has no usable view, or its settings are missing or fail a rule. Call get_component_settings and save again.
        - "error": the component failed or timed out. The reason is in the site's event log, which only the developer can see.
        - "notAvailable": the component doesn't work with this site's contact model. "unregistered": its code is gone. Use another component.
        Tiles load one after the other, so a dashboard of slow tiles takes a while.
        Next: when the developer is happy with the dashboard, get_dashboard_code turns it into C# for the repository.
        """)]
    public async Task<AssistantCheckResult> CheckDashboard(
        [Description("The dashboard's code name, from list_dashboards.")] string codeName,
        [Description("How many days to load, ending today. Left out: the dashboard's own default range.")] int? days = null,
        CancellationToken cancellationToken = default)
    {
        if (days < 1 || days > functions.MaxRangeDays)
        {
            throw new McpException($"The days must be from 1 to {functions.MaxRangeDays}.");
        }

        var result = await functions.Check(codeName, days, cancellationToken);
        Called(logger, "check_dashboard", codeName,
            result is null ? "not found" : string.Join(", ", result.Tiles.CountBy(tile => tile.State).Select(state => $"{state.Value} {state.Key}")));
        return result ?? throw NotFound(codeName);
    }

    /// <summary>Writes a dashboard as C#.</summary>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The code.</returns>
    /// <exception cref="McpException">When no dashboard has the code name.</exception>
    [McpServerTool(Name = "get_dashboard_code", ReadOnly = true, OpenWorld = false)]
    [Description("""
        Turns a finished dashboard into C# for the repository. A dashboard saved with save_dashboard exists only in the developer's local database; this code is how it reaches other sites. Call it when the developer is happy with the dashboard, and again after later changes.
        "code" is a whole C# file with one static class. Save it unchanged in the project that holds the data sources, adding only that project's namespace. Then create the dashboard with DashboardProvisioner.Ensure(TheClass.Create(), cancellationToken), after the application has started; look for existing calls to Ensure in the project first.
        A comment marks each value that is an ID in this database. Other databases have other IDs, so replace it with a lookup, for example by code name, passed to Create as a parameter.
        "problems" lists what stops the code from repeating the dashboard, such as a component that is no longer registered. Tell the developer about them.
        Ensure never changes a dashboard that already exists, so new code reaches only sites that don't have the dashboard yet.
        """)]
    public async Task<AssistantCode> GetDashboardCode(
        [Description("The dashboard's code name, from list_dashboards.")] string codeName, CancellationToken cancellationToken)
    {
        var code = await functions.GetCode(codeName, cancellationToken);
        Called(logger, "get_dashboard_code", codeName, code is null ? "not found" : $"code, {code.Problems?.Count ?? 0} problems");
        return code ?? throw NotFound(codeName);
    }

    /// <summary>Gives the error of an unknown code name.</summary>
    /// <param name="codeName">The code name.</param>
    /// <returns>The error, whose text the agent gets.</returns>
    private static McpException NotFound(string codeName) => new($"No dashboard has the code name '{codeName}'. Call list_dashboards for the code names.");

    /// <summary>Logs a call that ended.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="tool">The tool's name.</param>
    /// <param name="subject">The dashboard's code name or the component's identifier; null when the tool takes none.</param>
    /// <param name="result">The result, without settings values.</param>
    [LoggerMessage(EventId = 30, EventName = "MCP_TOOL_CALLED", Level = LogLevel.Information, Message = "Reporting MCP tool {Tool} ({Subject}): {Result}.")]
    private static partial void Called(ILogger logger, string tool, string? subject, string result);
}
