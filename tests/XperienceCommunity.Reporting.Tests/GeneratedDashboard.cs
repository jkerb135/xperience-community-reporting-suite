using System;
using System.Collections.Generic;
using System.Text.Json;

using CMS.Websites;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.Tests;

/// <summary>Defines the dashboard <c>Tests.EveryView</c>.</summary>
public static class TestsEveryViewDashboard
{
    /// <summary>Gives the definition, to create the dashboard with <see cref="DashboardProvisioner.Ensure"/>.</summary>
    /// <returns>The definition.</returns>
    public static DashboardDefinition Create() =>
        new("Tests.EveryView", "Every \"view\" \\ {0} é 😀 \u202E",
        [
            new("Tests.Source", "Not configured", 0, 0, 4, 3)
            {
                Description = "Two\u000Alines */ // and no more",
            },
            new("Tests.Probe", "Defaults", 4, 0, 4, 3)
            {
                Properties = new ProbeProperties(),
            },
            new("Tests.Probe", "No settings", 8, 0, 4, 3),
            new("Tests.Source", "Number", 0, 3, 4, 3)
            {
                View = ReportView.Number("Count", compare: true),
            },
            new("Tests.Source", "Line", 4, 3, 4, 3)
            {
                View = ReportView.Line(["Count"], grain: ReportGrain.Month),
            },
            new("Tests.Source", "Split line", 8, 3, 4, 3)
            {
                View = ReportView.Line("Count", splitBy: "Country", grain: ReportGrain.Week),
            },
            new("Tests.Source", "Bar", 0, 6, 4, 4)
            {
                View = ReportView.Bar("Day", "Count", topN: 12, other: true, grain: ReportGrain.Week, splitBy: "Country", arrangement: ReportArrangement.Stacked100),
            },
            new("Tests.Source", "Donut", 4, 6, 4, 4)
            {
                View = ReportView.Donut("Country", "Count", topN: 5),
            },
            new("Tests.Source", "Table", 8, 6, 4, 4)
            {
                View = ReportView.Table(["Day", "Country"], ["Count"], sortBy: "Country", sortDescending: false, topN: 100, grain: ReportGrain.Month),
            },
            new("Tests.Source", "Rows", 0, 10, 4, 4)
            {
                View = ReportView.Rows(sortBy: "Name", sortDescending: false, topN: 20),
                Filters = new Dictionary<string, TileFilter>
                {
                    ["Tests.Channel"] = TileFilter.Ignored,
                },
            },
            new("Tests.EverySetting", "Every setting", 4, 10, 8, 4)
            {
                Properties = new EverySettingProperties
                {
                    // ID in the database this code came from (3, 4). Look it up on the site instead.
                    Channels = [3, 4],
                    Minimum = 2,
                    Pages = [new WebPageRelatedItem { WebPageGuid = Guid.Parse("11111111-2222-3333-4444-555555555555") }],
                    Text = "a\"b\\c\u000A{x}",
                    Cleared = null,
                    Amount = 1.10M,
                    Ratio = 0.1D,
                    Shade = Shade.Dark,
                    Thresholds = [new Threshold { Limit = 2, Label = "two" }, new Threshold()],
                    Since = JsonSerializer.Deserialize<DateTime>("\"2026-02-03T04:05:06Z\"", JsonSerializerOptions.Web),
                    Weights = JsonSerializer.Deserialize<Dictionary<string, int>>("{\"a\":1}", JsonSerializerOptions.Web),
                    Fixed = JsonSerializer.Deserialize<Fixed>("{\"name\":\"n\"}", JsonSerializerOptions.Web),
                },
            },
            new("Tests.Source", "Map", 0, 14, 6, 4)
            {
                View = ReportView.Map("Country", "Count"),
                Filters = new Dictionary<string, TileFilter>
                {
                    // The values may be IDs in the database this code came from. Look them up on the site instead.
                    ["Tests.Channel"] = TileFilter.Fixed("5", "web"),
                },
            },
            new("Tests.Source", "Column", 6, 14, 6, 4)
            {
                View = ReportView.Column("Country", "Count", topN: 8, other: true, splitBy: "Channel", arrangement: ReportArrangement.Stacked),
            },
        ])
        {
            DefaultRangeDays = 90,
            Workspace = "Tests.Team",
        };
}
