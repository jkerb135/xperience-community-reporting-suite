using System.Globalization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Export;

/// <summary>Turns a tile into a CSV file for a user who may see it and may export, and logs who exported what.</summary>
/// <param name="tiles">Reads the dashboard and the tile.</param>
/// <param name="loader">Loads the tile with the user's access.</param>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="options">The most rows an export holds.</param>
/// <param name="timeProvider">Gives the server's time zone.</param>
/// <param name="logger">Receives every export and refusal, without cell values or names.</param>
internal sealed partial class TileExporter(
    ITileStore tiles,
    TileLoader loader,
    ReportRegistry registry,
    IOptions<ReportingOptions> options,
    TimeProvider timeProvider,
    ILogger<TileExporter> logger)
{
    /// <summary>
    /// Exports a tile: a number as the tile shows it, a chart's values as a table, and every row of a Table or Rows view. Reads the
    /// data again instead of taking it from the cache. Data with more rows than an export may hold is refused, never cut.
    /// </summary>
    /// <param name="dashboardId">The dashboard of the URL, which the user can open.</param>
    /// <param name="tileId">The tile's ID, from the client.</param>
    /// <param name="from">First day of the range, from the client.</param>
    /// <param name="to">Last day of the range, from the client.</param>
    /// <param name="filters">The filter values by filter identifier, from the client.</param>
    /// <param name="viewer">The signed-in user, for the checks and the log.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <param name="draft">The tile with the current user's unsaved changes, already checked to be on the dashboard; null for the saved tile.</param>
    /// <param name="viewId">The saved view the user opened, 0 for the whole dashboard; null to find where they see the tile. Ignored with <paramref name="draft"/>.</param>
    /// <param name="draftView">With <paramref name="draft"/>, the view the current user is editing; null for the whole dashboard.</param>
    /// <param name="timeZone">The identifier of the user's time zone, from the client; an unknown one or null gives times in the server's.</param>
    /// <param name="draftDashboard">With <paramref name="draft"/>, the dashboard with the current user's unsaved filters; null for the saved one.</param>
    /// <returns>The file, or why there is none.</returns>
    /// <exception cref="OperationCanceledException">When <paramref name="cancellationToken"/> is canceled.</exception>
    public async Task<ExportResult> Export(int dashboardId, int tileId, DateOnly from, DateOnly to, IReadOnlyDictionary<string, IReadOnlyList<string>> filters, ReportViewer viewer,
        CancellationToken cancellationToken, StoredTile? draft = null,
        int? viewId = null, StoredView? draftView = null, string? timeZone = null, StoredDashboard? draftDashboard = null)
    {
        ExportResult Refuse(string message)
        {
            Refused(logger, viewer.UserId, dashboardId, tileId, message);
            return new ExportResult(null, null, 0, message);
        }

        if (!await viewer.HasPermission(ReportingPermissions.Export))
        {
            return Refuse(ReportingText.Get("export.denied"));
        }

        int maxRows = options.Value.MaxExportRows;
        var outcome = await loader.Load(dashboardId, tileId, viewer, from, to, filters, canUpdate: false, cancellationToken, exportRows: maxRows, draft: draft,
            viewId: viewId, draftView: draftView, draftDashboard: draftDashboard);
        if (outcome.Result is null)
        {
            return Refuse(outcome.Message ?? TileOutcome.Error.Message!);
        }

        // Loaded, so the tile and its data source or widget exist; the dashboard could have been deleted since.
        if ((draft ?? await tiles.Find(tileId, cancellationToken)) is not { } tile
            || await tiles.FindDashboard(dashboardId, cancellationToken) is not { } dashboard
            || registry.FindComponent(tile.ComponentIdentifier) is not { } component)
        {
            return Refuse(TileOutcome.NotFound.Message!);
        }

        if (ResultTables.From(tile, outcome.Result, component) is not { } table)
        {
            // A tile that shows only a message, such as a missing permission, gives that as the reason.
            return Refuse(outcome.Result is EmptyReportResult { DependsOnRange: false } empty ? empty.Message : ReportingText.Get("export.empty"));
        }

        if (table.Rows.Count > maxRows)
        {
            return Refuse(ReportingText.Get("export.toomany", maxRows.ToString("N0", CultureInfo.CurrentCulture)));
        }

        var serverZone = timeProvider.LocalTimeZone;
        var zone = timeZone is not null && TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var found) ? found : serverZone;
        Exported(logger, viewer.UserId, dashboardId, tileId, tile.ComponentIdentifier, from, to, table.Rows.Count);
        return new ExportResult(CsvFile.Name(dashboard.DisplayName, tile.Title, from, to, outcome.LeavesOutTestTraffic ? ReportingText.Get("export.testtraffic") : null), CsvFile.Write(table.WithOffsets(serverZone), zone), table.Rows.Count, null);
    }

    /// <summary>Logs an export.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="userId">Who exported.</param>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="identifier">The data source's or widget's identifier.</param>
    /// <param name="from">First day of the range.</param>
    /// <param name="to">Last day of the range.</param>
    /// <param name="rows">How many rows the file has.</param>
    [LoggerMessage(EventId = 40, EventName = "TILE_EXPORTED", Level = LogLevel.Information,
        Message = "User {UserId} exported tile {TileId} of dashboard {DashboardId} ({Identifier}, {From:yyyy-MM-dd} to {To:yyyy-MM-dd}): {Rows} rows.")]
    private static partial void Exported(ILogger logger, int? userId, int dashboardId, int tileId, string identifier, DateOnly from, DateOnly to, int rows);

    /// <summary>Logs a refused export.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="userId">Who asked for it.</param>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="tileId">The tile's ID, which may not exist.</param>
    /// <param name="reason">What the user was told.</param>
    [LoggerMessage(EventId = 41, EventName = "TILE_EXPORT_REFUSED", Level = LogLevel.Information,
        Message = "User {UserId} couldn't export tile {TileId} of dashboard {DashboardId}: {Reason}")]
    private static partial void Refused(ILogger logger, int? userId, int dashboardId, int tileId, string reason);
}

/// <summary>An exported file, or why there is none.</summary>
/// <param name="FileName">The file's name; null when refused.</param>
/// <param name="Content">The file's text; null when refused.</param>
/// <param name="Rows">How many rows it has, without the header.</param>
/// <param name="Problem">Why it was refused; null when exported.</param>
internal sealed record ExportResult(string? FileName, string? Content, int Rows, string? Problem);
