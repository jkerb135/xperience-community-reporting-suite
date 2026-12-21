using CMS.Membership;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The editors' warning about people who can't see some tiles: who it counts, what it says, and who it tells.</summary>
public class MissingAccessTests
{
    private const int Editor = 1;

    /// <summary>A dashboard with two widget tiles, the first reading from workspace 5, and an editor who sees everything.</summary>
    /// <param name="opensUsers">Whether the editor may open the Users application.</param>
    /// <returns>The harness.</returns>
    private static LoaderHarness WithTiles(bool opensUsers = true)
    {
        var harness = new LoaderHarness();
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Shared", "Shared", 30));
        harness.Tiles.Add(1, properties: """{"count":5}""");
        harness.Tiles.Add(2, properties: """{"count":0}""");
        harness.Probe.Workspaces = properties => properties.Count == 0 ? [] : [new(typeof(object), properties.Count)];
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
    [InlineData(true, new[] { 5 })]
    [InlineData(true, new[] { 6 })]
    [InlineData(false, new[] { 5 })]
    [InlineData(false, new int[0])]
    public async Task The_tiles_listed_for_a_user_are_those_that_refuse_to_load_for_them(bool permitted, int[] workspaces)
    {
        using var harness = WithTiles();
        harness.Audience.Add(2, "Reader", permitted ? [SystemPermissions.VIEW, "Tests.Secret"] : [SystemPermissions.VIEW], workspaces);
        var titles = (await harness.Tiles.List(1, CancellationToken.None)).ToDictionary(tile => tile.Placement.TileId, tile => tile.Title);
        var refused = new List<string>();
        foreach (var (tileId, title) in titles)
        {
            if ((await harness.Load(tileId, permitted: permitted, viewable: workspaces)).State == TileState.NotFound)
            {
                refused.Add(title);
            }
        }

        var result = await Find(harness);

        Assert.Equal(refused, result.Users!.SelectMany(user => user.Tiles).Select(tile => tile.Title));
    }

    [Fact]
    public async Task Each_tile_names_everything_the_user_is_missing()
    {
        using var harness = WithTiles();
        harness.Audience.Add(2, "Reader", [SystemPermissions.VIEW]);

        var user = Assert.Single((await Find(harness)).Users!);

        Assert.Equal("Reader", user.Name);
        Assert.Equal([["Tests.Secret", "workspace 5"], ["Tests.Secret"]], user.Tiles.Select(tile => tile.Missing.ToArray()));
    }

    // Bug: the warning is always on, so editors stop reading it.
    [Fact]
    public async Task Administrators_and_people_who_cannot_open_dashboards_are_not_counted()
    {
        using var harness = WithTiles();
        harness.Audience.Add(2, "Administrator", [SystemPermissions.VIEW], administrator: true);
        harness.Audience.Add(3, "Works elsewhere", []);

        Assert.Equal(0, (await Find(harness)).UserCount);
    }

    // Bug: people a dashboard is hidden from are reported as missing its tiles, although they can't open it.
    [Fact]
    public async Task People_the_dashboard_is_hidden_from_are_not_counted()
    {
        using var harness = WithTiles();
        harness.Tiles.Dashboards[0] = new StoredDashboard(1, "Tests.Team", "Team", 30, 6);
        harness.Audience.Add(2, "In the workspace", [SystemPermissions.VIEW], [6]);
        harness.Audience.Add(3, "Outside it", [SystemPermissions.VIEW]);

        Assert.Equal("In the workspace", Assert.Single((await Find(harness)).Users!).Name);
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

        Assert.Equal(count, result.UserCount);
        Assert.Equal(names, result.Users is not null);
    }

    [Fact]
    public async Task A_tile_whose_workspaces_cannot_be_read_is_named_and_the_others_are_still_checked()
    {
        using var harness = WithTiles();
        harness.Audience.Add(2, "Reader", [SystemPermissions.VIEW]);
        harness.Probe.Workspaces = properties => properties.Count == 5 ? throw new InvalidOperationException("boom") : [];

        var result = await Find(harness);

        Assert.Single(result.UncheckedTiles);
        Assert.Equal(2, Assert.Single(result.Users!).Tiles.Count);
    }
}
