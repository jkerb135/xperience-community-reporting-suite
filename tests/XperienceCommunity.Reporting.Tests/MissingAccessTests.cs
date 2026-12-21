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
        harness.Audience.Add(Editor, "Editor", [SystemPermissions.VIEW, SystemPermissions.UPDATE, "Tests.Secret"], opensUsers: opensUsers);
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
        Assert.Equal(refused, result.Users!.SelectMany(user => user.Tiles).Select(tile => $"{tile.Title}: {tile.Missing}"));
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
}
