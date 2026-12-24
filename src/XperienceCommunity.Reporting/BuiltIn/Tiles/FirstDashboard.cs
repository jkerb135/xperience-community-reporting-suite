using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterSystemDashboard<FirstDashboard>(FirstDashboard.CodeName)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The dashboard that comes with the library, made of ready-made tiles. Only administrators see it until someone shares it.</summary>
/// <param name="customerDataPlatform">Tells whether the site's people are profiles instead of contacts.</param>
internal sealed class FirstDashboard(CustomerDataPlatformDetector customerDataPlatform) : SystemDashboard
{
    /// <summary>The dashboard's code name.</summary>
    internal const string CodeName = "XperienceReporting.MarketingOverview";

    /// <inheritdoc />
    public override DashboardDefinition Define() => Define(customerDataPlatform.IsEnabled);

    /// <summary>Defines the dashboard: new contacts, activities by type, submissions by form and the most visited pages.</summary>
    /// <param name="customerDataPlatform">Whether the site's people are profiles instead of contacts.</param>
    /// <returns>The dashboard.</returns>
    public static DashboardDefinition Define(bool customerDataPlatform)
    {
        TileDefinition Place(ReadyMadeTile tile, int x, int y, int width, int height) =>
            new(tile.ComponentIdentifier, tile.TitleFor(customerDataPlatform), x, y, width, height) { View = tile.View, Properties = tile.Properties, ExtenderProperties = tile.ExtenderProperties };

        return new(CodeName, ReportingText.Get("dashboards.first"),
        [
            Place(BuiltInTiles.NewContacts, 0, 0, 4, 4),
            Place(BuiltInTiles.ActivitiesByType, 4, 0, 8, 4),
            Place(BuiltInTiles.SubmissionsByForm, 0, 4, 6, 5),
            Place(BuiltInTiles.TopPages, 6, 4, 6, 5),
        ])
        {
            Filters = [ReportingFilters.Country, ReportingFilters.State, ReportingFilters.Channel, ReportingFilters.Form],
            IsRestricted = true,
        };
    }
}
