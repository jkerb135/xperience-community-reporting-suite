#nullable enable

using System.Threading;
using System.Threading.Tasks;

using DancingGoat.Reporting.Examples;

using Kentico.Xperience.Admin.Base;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting;

[assembly: RegisterReportWidget<SlowSampleWidget>(
    "DancingGoat.SlowSample",
    "Slow sample",
    Description = "This tile never finishes in time. It shows how a tile that times out looks while the others load.",
    IconName = Icons.Clock)]

namespace DancingGoat.Reporting.Examples;

/// <summary>A widget that waits past the tile timeout, so the dashboard shows its error state while every other tile loads.</summary>
/// <param name="options">The reporting limits, read for the tile timeout.</param>
public sealed class SlowSampleWidget(IOptions<ReportingOptions> options) : ReportWidget
{
    /// <summary>Waits one second longer than the tile timeout; the library cancels it first.</summary>
    /// <param name="context">Not used.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>Never returns before cancellation in practice; a number if it ever does.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken)
    {
        await Task.Delay(options.Value.TileTimeout + System.TimeSpan.FromSeconds(1), cancellationToken);
        return new KpiResult(0, null, ReportFormat.Number);
    }
}
