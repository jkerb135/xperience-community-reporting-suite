namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The dashboard a new installation starts with, made of ready-made tiles. Only administrators see it until someone shares it.</summary>
internal static class FirstDashboard
{
    /// <summary>Defines the dashboard: new contacts, activities by type, submissions by form and the most visited pages.</summary>
    /// <param name="customerDataPlatform">Whether the site's people are profiles instead of contacts.</param>
    /// <returns>The dashboard.</returns>
    public static DashboardDefinition Define(bool customerDataPlatform)
    {
        TileDefinition Place(ReadyMadeTile tile, int x, int y, int width, int height) =>
            new(tile.ComponentIdentifier, tile.TitleFor(customerDataPlatform), x, y, width, height) { View = tile.View, Properties = tile.Properties, ExtenderProperties = tile.ExtenderProperties };

        return new("XperienceReporting.MarketingOverview", ReportingText.Get("dashboards.first"),
        [
            Place(BuiltInTiles.NewContacts, 0, 0, 4, 4),
            Place(BuiltInTiles.ActivitiesByType, 4, 0, 8, 4),
            Place(BuiltInTiles.SubmissionsByForm, 0, 4, 6, 5),
            Place(BuiltInTiles.TopPages, 6, 4, 6, 5),
        ])
        {
            IsRestricted = true,
        };
    }
}
