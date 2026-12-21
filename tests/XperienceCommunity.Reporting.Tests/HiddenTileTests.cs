using System.Text.Json;

using CMS.Membership;

using Kentico.Xperience.Admin.Base.Authentication;
using Kentico.Membership;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Tiles a person may not see: what still tells them that such a tile exists, and what the editors of the dashboard get.</summary>
public class HiddenTileTests
{
    private const string Secret = "Salaries by person";

    /// <summary>
    /// Dashboard 1 with an open tile in rows 0 to 2, a tile in rows 4 to 6 that needs a permission and reads from workspace 5, and an open tile in
    /// rows 8 to 10.
    /// </summary>
    /// <returns>The harness, with a user who may do everything but edit and can view no workspace.</returns>
    private static async Task<LoaderHarness> WithHiddenTile()
    {
        var harness = new LoaderHarness(options => options.EmailReports = true);
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Shared", "Shared", 30));
        harness.Tiles.Add(10, widget: "Tests.Open");
        harness.Tiles.Add(20);
        harness.Tiles.Add(30, widget: "Tests.Open");
        await harness.Tiles.SaveLayout(1, [new(10, 0, 0, 4, 3), new(20, 0, 4, 4, 3), new(30, 0, 8, 4, 3)], CancellationToken.None);
        await harness.Tiles.SaveProperties(20, Secret, null, null, null, CancellationToken.None);
        harness.Probe.Workspaces = _ => [new(typeof(object), 5)];
        harness.Permissions.Denied.Add(SystemPermissions.UPDATE);
        return harness;
    }

    /// <summary>Reads what the dashboard page sends when it opens and when it reads its tiles again.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The properties of the page and the later tiles.</returns>
    private static async Task<(DashboardClientProperties Opened, IReadOnlyList<DashboardTile> Later)> Open(LoaderHarness harness)
    {
        using var scope = harness.Services.CreateScope();
        var page = ActivatorUtilities.CreateInstance<DashboardPage>(new WithoutUser(scope.ServiceProvider));
        page.DashboardId = 1;
        return (await page.ConfigureTemplateProperties(new DashboardClientProperties()), (await page.ListTiles(CancellationToken.None)).Result.Tiles);
    }

    // Bug: the tile is hidden only in the browser, or something else on the page gives it away.
    [Theory]
    [InlineData("permission")]
    [InlineData("workspace")]
    public async Task The_page_tells_a_viewer_nothing_about_a_hidden_tile(string missing)
    {
        using var harness = await WithHiddenTile();
        harness.Permissions.Viewable.Add((typeof(object), 5));
        var (opened, _) = await Open(harness);
        Assert.Contains(opened.Tiles, tile => tile.Title == Secret);
        Assert.Single(opened.Filters);
        if (missing == "permission")
        {
            harness.Permissions.Denied.Add("Tests.Secret");
        }
        else
        {
            harness.Permissions.Viewable.Clear();
        }

        var (hidden, later) = await Open(harness);

        Assert.All([hidden.Tiles, later], tiles =>
        {
            Assert.Equal([10, 30], tiles.Select(tile => tile.Id));
            Assert.DoesNotContain(Secret, JsonSerializer.Serialize(tiles), StringComparison.Ordinal);
        });
        Assert.Empty(hidden.Filters);
    }

    // Bug: hidden tiles leave a gap that shows where they are, or opening the page moves tiles for everyone.
    [Fact]
    public async Task A_viewer_gets_no_gap_and_the_stored_layout_stays()
    {
        using var harness = await WithHiddenTile();

        var (opened, later) = await Open(harness);

        Assert.Equal([0, 5], opened.Tiles.Select(tile => tile.Y));
        Assert.Equal([0, 5], later.Select(tile => tile.Y));
        Assert.Equal([0, 4, 8], (await harness.Tiles.List(1, CancellationToken.None)).Select(tile => tile.Placement.Y));
    }

    // Bug: an editor doesn't know about a hidden tile, so every change of the layout is refused as incomplete.
    [Fact]
    public async Task An_editor_gets_hidden_tiles_marked_and_every_tile_at_its_stored_place()
    {
        using var harness = await WithHiddenTile();
        harness.Permissions.Denied.Clear();

        var (opened, _) = await Open(harness);

        Assert.Equal([(10, 0, false), (20, 4, true), (30, 8, false)], opened.Tiles.Select(tile => (tile.Id, tile.Y, tile.IsHidden)));
    }

    // Bug: a tile ID from the client is answered differently when the tile exists, by a check that runs before the user's access.
    [Theory]
    [InlineData("Tests.Probe", false)]
    [InlineData("Tests.Probe", true)]
    [InlineData("Tests.WithCdp", false)]
    public async Task Loading_a_hidden_tile_by_its_ID_is_answered_like_one_that_does_not_exist(string component, bool badRange)
    {
        using var harness = await WithHiddenTile();
        harness.CustomerDataPlatform = false;
        if (component == "Tests.Probe")
        {
            harness.Tiles.Add(1);
        }
        else
        {
            harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Count"]}""", component);
            harness.Source.Workspaces = [new(typeof(object), 5)];
        }

        DateOnly? from = badRange ? LoaderHarness.Today.AddYears(-50) : null;

        Assert.Equal(await harness.Load(tileId: 1000, from: from), await harness.Load(tileId: 1, from: from));
        Assert.NotEqual(await harness.Load(tileId: 1000, from: from), await harness.Load(tileId: 1, from: from, viewable: [5]));
    }

    [Fact]
    public async Task Exporting_a_hidden_tile_is_answered_like_one_that_does_not_exist()
    {
        using var harness = await WithHiddenTile();
        var missing = await harness.Export(ReportingPermissions.Export, "Tests.Secret");
        harness.Tiles.Add(1);

        Assert.Equal(missing, await harness.Export(ReportingPermissions.Export, "Tests.Secret"));
    }

    // Bug: the form for an email offers, or takes, a filter that only a hidden tile reads.
    [Fact]
    public async Task A_subscription_offers_and_takes_only_filters_of_tiles_the_user_sees()
    {
        using var harness = await WithHiddenTile();
        harness.Audience.Add(1, "Reader", [SystemPermissions.VIEW], email: "reader@example.com");
        harness.Audience.Add(2, "Analyst", [SystemPermissions.VIEW, "Tests.Secret"], [5], email: "analyst@example.com");
        using var scope = harness.Services.CreateScope();
        var subscriptions = scope.ServiceProvider.GetRequiredService<EmailSubscriptions>();
        SubscriptionRequest Request(int id) => new() { Recipients = [id], IsNew = true, Frequency = "Daily", Hour = 8, Filters = { ["Tests.Channel"] = "web" } };

        Assert.Empty((await subscriptions.List(1, 1, canManage: false, CancellationToken.None)).Filters);
        Assert.Single((await subscriptions.List(1, 2, canManage: false, CancellationToken.None)).Filters);
        Assert.NotNull(await subscriptions.Save(1, 1, canManage: false, Request(1), CancellationToken.None));
        Assert.Null(await subscriptions.Save(1, 2, canManage: false, Request(2), CancellationToken.None));
    }

    // Bug: one tile whose workspaces can't be read stops the whole dashboard, or quietly disappears for everyone.
    [Fact]
    public async Task A_tile_that_cannot_be_checked_stays_and_gives_no_data()
    {
        using var harness = await WithHiddenTile();
        harness.Probe.Workspaces = _ => throw new InvalidOperationException("boom");

        var (opened, _) = await Open(harness);

        Assert.Equal([10, 20, 30], opened.Tiles.Select(tile => tile.Id));
        Assert.Equal(TileState.Error, (await harness.Load(tileId: 20)).State);
    }

    // Bugs: a gap an editor left on purpose closes too, or a tile moves into one beside it.
    [Theory]
    [InlineData("0,0,4,2 0,4,4,2", "4,0,4,2", "0,0 0,4")]
    [InlineData("0,3,4,2", "0,0,12,2", "0,1")]
    [InlineData("0,0,4,2 0,5,4,2", "4,0,4,5", "0,0 0,2")]
    [InlineData("0,6,4,2 6,7,4,2", "0,0,4,2 6,1,4,3", "0,2 6,3")]
    public void Only_rows_that_hidden_tiles_leave_empty_close(string shown, string hidden, string expected)
    {
        static TilePlacement[] Places(string text) =>
            [.. text.Split(' ').Select(place => place.Split(',').Select(int.Parse).ToArray()).Select((place, index) => new TilePlacement(index, place[0], place[1], place[2], place[3]))];

        var places = TileLayoutRules.CloseRows(Places(shown), Places(hidden));

        Assert.Equal(expected, string.Join(' ', places.Select(place => $"{place.X},{place.Y}")));
    }

    /// <summary>The services with an accessor for the signed-in user, which only Kentico's host registers.</summary>
    /// <param name="services">The other services.</param>
    private sealed class WithoutUser(IServiceProvider services) : IServiceProvider, IAuthenticatedUserAccessor
    {
        /// <inheritdoc />
        public object? GetService(Type serviceType) => serviceType == typeof(IAuthenticatedUserAccessor) ? this : services.GetService(serviceType);

        /// <inheritdoc />
        public Task<AdminApplicationUser?> Get() => Task.FromResult<AdminApplicationUser?>(null);
    }
}
