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
/// <param name="logger">Receives every export and refusal, without cell values or names.</param>
internal sealed partial class TileExporter(
    ITileStore tiles,
    TileLoader loader,
    ReportRegistry registry,
    IOptions<ReportingOptions> options,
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
    /// <param name="userId">The signed-in user, for the check and the log.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <param name="canView">Tells whether the user may view the data of a workspace.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <param name="draft">The tile with the current user's unsaved changes, already checked to be on the dashboard; null for the saved tile.</param>
    /// <param name="viewId">The saved view the user opened, 0 for the whole dashboard; null to find where they see the tile. Ignored with <paramref name="draft"/>.</param>
    /// <param name="draftView">With <paramref name="draft"/>, the view the current user is editing; null for the whole dashboard.</param>
    /// <returns>The file, or why there is none.</returns>
    /// <exception cref="OperationCanceledException">When <paramref name="cancellationToken"/> is canceled.</exception>
    public async Task<ExportResult> Export(int dashboardId, int tileId, DateOnly from, DateOnly to, IReadOnlyDictionary<string, IReadOnlyList<string>> filters, int userId,
        Func<string, Task<bool>> hasPermission, Func<ReportWorkspace, Task<bool>> canView, CancellationToken cancellationToken, StoredTile? draft = null,
        int? viewId = null, StoredView? draftView = null)
    {
        ExportResult Refuse(string message)
        {
            Refused(logger, userId, dashboardId, tileId, message);
            return new ExportResult(null, null, 0, message);
        }

        if (!await hasPermission(ReportingPermissions.Export))
        {
            return Refuse("You don't have permission to export.");
        }

        int maxRows = options.Value.MaxExportRows;
        var outcome = await loader.Load(dashboardId, tileId, userId, from, to, filters, hasPermission, canView, canUpdate: false, cancellationToken, exportRows: maxRows, draft: draft,
            viewId: viewId, draftView: draftView);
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
            return Refuse("There is nothing to export for this range.");
        }

        if (table.Rows.Count > maxRows)
        {
            return Refuse($"This tile has more than {maxRows.ToString("N0", CultureInfo.CurrentCulture)} rows for this range, the most one export can hold. Choose a shorter range or a filter and try again.");
        }

        Exported(logger, userId, dashboardId, tileId, tile.ComponentIdentifier, from, to, table.Rows.Count);
        return new ExportResult(CsvFile.Name(dashboard.DisplayName, tile.Title, from, to), CsvFile.Write(table), table.Rows.Count, null);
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
    private static partial void Exported(ILogger logger, int userId, int dashboardId, int tileId, string identifier, DateOnly from, DateOnly to, int rows);

    /// <summary>Logs a refused export.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="userId">Who asked for it.</param>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="tileId">The tile's ID, which may not exist.</param>
    /// <param name="reason">What the user was told.</param>
    [LoggerMessage(EventId = 41, EventName = "TILE_EXPORT_REFUSED", Level = LogLevel.Information,
        Message = "User {UserId} couldn't export tile {TileId} of dashboard {DashboardId}: {Reason}")]
    private static partial void Refused(ILogger logger, int userId, int dashboardId, int tileId, string reason);
}

/// <summary>An exported file, or why there is none.</summary>
/// <param name="FileName">The file's name; null when refused.</param>
/// <param name="Content">The file's text; null when refused.</param>
/// <param name="Rows">How many rows it has, without the header.</param>
/// <param name="Problem">Why it was refused; null when exported.</param>
internal sealed record ExportResult(string? FileName, string? Content, int Rows, string? Problem);
