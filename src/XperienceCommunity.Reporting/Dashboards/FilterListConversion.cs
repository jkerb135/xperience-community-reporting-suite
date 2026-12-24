using Microsoft.Extensions.Logging;

using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Gives dashboards saved before a dashboard had one list of filters that list, so that they offer the same filters as before: those their tiles read,
/// less the hidden ones, and those editors added.
/// </summary>
/// <param name="store">Reads the dashboards and their tiles, and writes the lists.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="logger">Receives failures.</param>
internal sealed partial class FilterListConversion(ITileStore store, TileFilters tileFilters, ILogger<FilterListConversion> logger)
{
    /// <summary>Converts the dashboards without a list. Writes to the database. One that fails is logged, doesn't stop the others, and is tried again at the next start.</summary>
    /// <param name="cancellationToken">Cancels the reads and writes.</param>
    /// <returns>A task that completes when every dashboard was handled.</returns>
    public async Task Run(CancellationToken cancellationToken)
    {
        foreach (var (dashboardId, hidden, added) in await store.ListWithoutFilterList(cancellationToken))
        {
            try
            {
                // Without a dashboard a tile gives only the filters its data source or widget declares.
                var read = (await store.List(dashboardId, cancellationToken)).SelectMany(tile => tileFilters.Of(tile, null)).Select(filter => filter.Identifier);
                await store.WriteFilterList(dashboardId,
                    [.. read.Concat(added).Distinct(StringComparer.OrdinalIgnoreCase).Except(hidden, StringComparer.OrdinalIgnoreCase)], cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                ConversionFailed(logger, exception, dashboardId);
            }
        }
    }

    /// <summary>Logs a dashboard whose list of filters couldn't be written.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">What was thrown.</param>
    /// <param name="dashboardId">The dashboard's ID.</param>
    [LoggerMessage(EventId = 34, EventName = "FILTER_CONVERSION_FAILED", Level = LogLevel.Error, Message = "The filters of dashboard {DashboardId} couldn't be converted, so it offers none until the next start of the site.")]
    private static partial void ConversionFailed(ILogger logger, Exception exception, int dashboardId);
}
