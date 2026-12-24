using CMS.ContentEngine;
using CMS.Membership;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The editors' warning about people who can't see some tiles: who it counts, what it says, and who it tells.</summary>
public class MissingAccessTests
{
    private const int Editor = 1;

    /// <summary>A dashboard for everyone with a tile that needs a developer's permission and one with marketing data of workspace 5, and an editor who sees everything.</summary>
    /// <param name="opensUsers">Whether the editor may open the Users application.</param>
    /// <returns>The harness.</returns>
    private static LoaderHarness WithTiles(bool opensUsers = true)
    {
        var harness = new LoaderHarness();
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Shared", "Shared", 30));
        harness.Tiles.Add(1);
        harness.Tiles.Add(2, widget: "Tests.Marketing");
        harness.Probe.Workspaces = _ => [new(typeof(object), 5)];
        harness.Audience.Add(Editor, "Editor", [SystemPermissions.VIEW, SystemPermissions.UPDATE, "Tests.Secret"], [5], opensUsers: opensUsers);
        return harness;
    }

    /// <summary>Finds the missing access on dashboard 1 as the editor.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="canUpdate">Whether the editor may edit the dashboard.</param>
    /// <returns>The answer.</returns>
    private static async Task<MissingAccessResult> Find(LoaderHarness harness, bool canUpdate = true)
    {
        using var scope = harness.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<MissingAccessFinder>().Find(1, canUpdate, Editor, CancellationToken.None);
    }

    // Bug: the warning and the tile load disagree about who gets data.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_tiles_listed_for_a_user_are_those_that_refuse_to_load_for_them(bool permitted)
    {
        using var harness = WithTiles();
        harness.Audience.Add(2, "Reader", permitted ? [SystemPermissions.VIEW, "Tests.Secret"] : [SystemPermissions.VIEW]);
        var refused = new List<string>();
        foreach (var tile in await harness.Tiles.List(1, CancellationToken.None))
        {
            if ((await harness.Load(tile.Placement.TileId, permitted: permitted)).State == TileState.NotFound)
            {
                refused.Add($"{tile.Title}: Tests.Secret");
            }
        }

        var result = await Find(harness);

        Assert.Equal(permitted ? 0 : 1, refused.Count);
        Assert.Equal(refused, result.HiddenTiles.Users!.SelectMany(user => user.Tiles).Select(tile => $"{tile.Title}: {tile.Missing}"));
    }

    // Bug: the warning is always on, so editors stop reading it.
    [Fact]
    public async Task Administrators_and_people_who_cannot_open_dashboards_are_not_counted()
    {
        using var harness = WithTiles();
        harness.Audience.Add(2, "Administrator", [SystemPermissions.VIEW], administrator: true);
        harness.Audience.Add(3, "Works elsewhere", []);

        Assert.Equal(0, (await Find(harness)).HiddenTiles.UserCount);
    }

    // Bug: people a dashboard is hidden from are reported as missing its tiles, although they can't open it.
    [Fact]
    public async Task People_the_dashboard_is_hidden_from_are_not_counted()
    {
        using var harness = WithTiles();
        harness.Tiles.Dashboards[0] = new StoredDashboard(1, "Tests.Team", "Team", 30, 6);
        harness.Audience.Add(2, "In the workspace", [SystemPermissions.VIEW], [6]);
        harness.Audience.Add(3, "Outside it", [SystemPermissions.VIEW]);

        Assert.Equal("In the workspace", Assert.Single((await Find(harness)).HiddenTiles.Users!).Name);
    }

    [Theory]
    [InlineData(false, true, 0, false)]
    [InlineData(true, false, 1, false)]
    [InlineData(true, true, 1, true)]
    public async Task Names_go_only_to_editors_who_may_open_the_users_application(bool canUpdate, bool opensUsers, int count, bool names)
    {
        using var harness = WithTiles(opensUsers);
        harness.Audience.Add(2, "Reader", [SystemPermissions.VIEW]);

        var result = await Find(harness, canUpdate);

        Assert.Equal((count, count), (result.HiddenTiles.UserCount, result.Totals.UserCount));
        Assert.Equal((names, names), (result.HiddenTiles.Users is not null, result.Totals.Users is not null));
    }

    // Bugs: nobody is told that people see totals of data they can't view; or a view locked to what they can view still warns, so editors stop reading it.
    [Theory]
    [InlineData(new[] { 5, 6 }, null, null, null, false)]
    [InlineData(new[] { 5 }, null, null, null, true)]
    [InlineData(new[] { 5 }, "Preset:web", null, null, true)]
    [InlineData(new[] { 5 }, "Locked:web", null, null, false)]
    [InlineData(new[] { 5 }, "Locked:shop", null, null, true)]
    [InlineData(new[] { 5 }, "Locked:secret-channel", null, null, true)]
    [InlineData(new[] { 5 }, null, "web", null, false)]
    [InlineData(new[] { 5 }, "Locked:web", "shop", null, false)]
    [InlineData(new[] { 5 }, null, null, "web", false)]
    [InlineData(new[] { 5 }, "Preset:web", null, "web,shop", true)]
    public async Task People_who_see_totals_of_a_workspace_they_cannot_view_are_counted(int[] workspaces, string? viewRule, string? tileValue, string? limit, bool counted)
    {
        const int Reader = 2;
        const string Channel = "Tests.Channel";
        using var harness = new LoaderHarness();
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.All", "All data", 30) { Audience = new SheetAudience(true, [], [Editor]) });
        harness.Tiles.Add(1);
        if (tileValue is not null)
        {
            var tile = (await harness.Tiles.Find(1, CancellationToken.None))!;
            string? filters = FilterRules.Write(new Dictionary<string, TileFilterRule> { [Channel] = new(TileFilterMode.Fixed, [tileValue]) });
            await harness.Tiles.ReplaceTiles(1, [tile with { Filters = filters }], [], CancellationToken.None);
        }

        var rule = viewRule?.Split(':') is [var mode, var value] ? new ViewFilterRule(Enum.Parse<ViewFilterMode>(mode), [value]) : null;
        harness.Tiles.Views[1] =
            [new(1, "Web", [new(1, 0, 0, 4, 3)], [], [Reader]) { Filters = rule is null ? new Dictionary<string, ViewFilterRule>() : new() { [Channel] = rule } }];
        harness.Probe.Workspaces = _ => [new(typeof(object), 5), new(typeof(object), 6)];
        harness.Limits.Workspaces["web"] = new(typeof(object), 5);
        harness.Limits.Workspaces["shop"] = new(typeof(object), 6);
        harness.Limits.Channels = user => user == Reader ? limit?.Split(',') : null;
        harness.Audience.Add(Editor, "Editor", [SystemPermissions.VIEW, SystemPermissions.UPDATE, "Tests.Secret"], [5, 6], opensUsers: true);
        harness.Audience.Add(Reader, "Reader", [SystemPermissions.VIEW, "Tests.Secret"], workspaces);
        harness.Audience.Add(3, "Not invited", [SystemPermissions.VIEW, "Tests.Secret"]);

        var result = await Find(harness);

        Assert.Equal(0, result.HiddenTiles.UserCount);
        Assert.Equal(counted ? ["Reader"] : [], result.Totals.Users!.Select(user => user.Name));
    }

    // Bugs: nobody is told that people see totals of email channels they can't open, or the warning also counts channels of another type.
    [Theory]
    [InlineData(new[] { 7, 8 }, false)]
    [InlineData(new[] { 7 }, true)]
    public async Task People_who_see_totals_of_an_email_channel_they_cannot_view_are_counted(int[] channels, bool counted)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Mail", "Mail", 30));
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["EmailsSent"]}""", "XperienceReporting.Emails");
        harness.Channels.Channels.AddRange([(7, ChannelType.Email), (8, ChannelType.Email), (9, ChannelType.Website)]);
        harness.Audience.Add(Editor, "Editor", [SystemPermissions.VIEW, SystemPermissions.UPDATE], [7, 8], opensUsers: true);
        harness.Audience.Add(2, "Reader", [SystemPermissions.VIEW], channels);

        Assert.Equal(counted ? ["Reader"] : [], (await Find(harness)).Totals.Users!.Select(user => user.Name));
    }

    // Bug: one tile whose workspaces can't be read costs editors the warnings about all others.
    [Fact]
    public async Task A_tile_that_fails_does_not_stop_the_warning()
    {
        using var harness = WithTiles();
        harness.Probe.Workspaces = _ => throw new InvalidOperationException("The workspaces can't be read.");
        harness.Audience.Add(2, "Reader", [SystemPermissions.VIEW]);

        Assert.Equal("Reader", Assert.Single((await Find(harness)).HiddenTiles.Users!).Name);
    }
}
