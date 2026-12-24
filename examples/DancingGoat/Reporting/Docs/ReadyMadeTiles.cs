#nullable enable

using System.Linq;

using XperienceCommunity.Reporting;

namespace DancingGoat.Reporting.Docs;

/// <summary>The ready-made tiles of the example site, and the samples of the Ready-made tiles guide.</summary>
public static class ReadyMadeTiles
{
    // docs:start store-tiles
    /// <summary>Offers a tile with the revenue of each month in the Add tile dialog, under the heading Store.</summary>
    /// <param name="options">The reporting options.</param>
    public static void AddStoreTiles(this ReportingOptions options) =>
        options.ReadyMadeTiles.Add(new ReadyMadeTile("DancingGoat.MonthlyRevenue", "Store", "Monthly revenue", "DancingGoat.Orders")
        {
            Description = "This tile shows the total of all orders, by month.",
            View = ReportView.Line(["Revenue"], ReportGrain.Month),
            Width = 8,
            Height = 4,
        });
    // docs:end store-tiles

    /// <summary>Takes a tile of the library out of the dialog. The example site doesn't call it.</summary>
    /// <param name="options">The reporting options.</param>
    public static void RemoveLandingPages(ReportingOptions options) =>
        // docs:start remove-tile
        options.ReadyMadeTiles.Remove(options.ReadyMadeTiles.Single(tile => tile.Identifier == "XperienceReporting.TopLandingPages"));
    // docs:end remove-tile
}
