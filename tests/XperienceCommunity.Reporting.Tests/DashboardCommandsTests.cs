using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The dashboard page's tile changes refuse direct calls the page wouldn't allow.</summary>
public class DashboardCommandsTests
{
    /// <summary>Runs one change against dashboard 1, whose tiles are 1 and 2.</summary>
    /// <param name="harness">The services and tiles.</param>
    /// <param name="change">The change's name.</param>
    /// <param name="canUpdate">Whether the user may edit the dashboard.</param>
    /// <param name="tileId">The tile the change names.</param>
    /// <returns>The refusal, or null when the change was made.</returns>
    private static async Task<string?> Run(LoaderHarness harness, string change, bool canUpdate, int tileId = 1)
    {
        using var scope = harness.Services.CreateScope();
        var commands = scope.ServiceProvider.GetRequiredService<DashboardCommands>();
        return change switch
        {
            "layout" => await commands.SaveLayout(1, canUpdate, await Stored(harness), [new TilePlacement(1, 4, 0, 4, 3), new TilePlacement(2, 0, 8, 4, 3)], CancellationToken.None),
            "add" => (await commands.AddTile(1, canUpdate, "Tests.Probe", null, _ => Task.FromResult(true), CancellationToken.None)).Problem,
            "remove" => await commands.RemoveTile(1, canUpdate, tileId, CancellationToken.None),
            "properties" => await commands.SaveProperties(1, canUpdate, tileId, LoaderHarness.AllowedAll(), "Renamed", null, null, null, CancellationToken.None),
            _ => throw new ArgumentOutOfRangeException(nameof(change)),
        };
    }

    /// <summary>The tiles of dashboard 1 as the user is editing them, which is what the commands change.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The tiles.</returns>
    private static async Task<IReadOnlyList<StoredTile>> Edited(LoaderHarness harness)
    {
        using var scope = harness.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<DashboardDrafts>().Read(1, CancellationToken.None)).Tiles;
    }

    /// <summary>The stored layout of dashboard 1, which a client that is up to date sends with its change.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>Every tile's place.</returns>
    private static async Task<IReadOnlyList<TilePlacement>> Stored(LoaderHarness harness) =>
        [.. (await Edited(harness)).Select(tile => tile.Placement)];

    /// <summary>A harness with tiles 1 and 2 on dashboard 1 and tile 3 on dashboard 2.</summary>
    /// <returns>The harness.</returns>
    private static LoaderHarness WithTiles()
    {
        var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        harness.Tiles.Add(2);
        harness.Tiles.Add(3, dashboardId: 2);
        return harness;
    }

    // Bug: a viewer without Update changes a dashboard by calling the page command directly.
    [Theory]
    [InlineData("layout")]
    [InlineData("add")]
    [InlineData("remove")]
    [InlineData("properties")]
    public async Task A_change_without_the_update_permission_is_refused_and_changes_nothing(string change)
    {
        using var harness = WithTiles();
        var before = await Edited(harness);

        string? refused = await Run(harness, change, canUpdate: false);

        Assert.Equal(DashboardCommands.NoUpdateMessage, refused);
        Assert.Equal(before, await Edited(harness));
        Assert.Null(await Run(harness, change, canUpdate: true));
    }

    // Bug: an editor of one dashboard removes or renames a tile of another dashboard through the URL of their own.
    [Theory]
    [InlineData("remove")]
    [InlineData("properties")]
    public async Task A_change_to_a_tile_of_another_dashboard_is_refused(string change)
    {
        using var harness = WithTiles();
        var before = await harness.Tiles.Find(3, CancellationToken.None);

        string? refused = await Run(harness, change, canUpdate: true, tileId: 3);

        Assert.Equal(DashboardCommands.NotOnDashboardMessage, refused);
        Assert.Equal(before, await harness.Tiles.Find(3, CancellationToken.None));
    }

    // Bug: a description typed in the properties dialog is lost, or clearing it leaves the old one or an empty line on the tile.
    [Theory]
    [InlineData("  Contacts with an activity.  ", "Contacts with an activity.")]
    [InlineData("   ", null)]
    public async Task A_saved_description_is_stored_trimmed_and_a_blank_one_clears_it(string typed, string? stored)
    {
        using var harness = WithTiles();
        using var scope = harness.Services.CreateScope();
        var commands = scope.ServiceProvider.GetRequiredService<DashboardCommands>();
        Task<string?> Save(string? description) =>
            commands.SaveProperties(1, true, 1, LoaderHarness.AllowedAll(), "Title", description, null, null, CancellationToken.None);
        Assert.Null(await Save("Before"));

        Assert.Null(await Save(typed));

        Assert.Equal(stored, (await Edited(harness)).Single(tile => tile.Placement.TileId == 1).Description);
    }

    // Bug: a page opened before the user moved, added or removed a tile in another tab saves its old layout and undoes that change.
    [Theory]
    [InlineData("moved")]
    [InlineData("added")]
    [InlineData("removed")]
    public async Task A_layout_based_on_one_changed_in_another_tab_is_refused(string change)
    {
        using var harness = WithTiles();
        using var scope = harness.Services.CreateScope();
        var commands = scope.ServiceProvider.GetRequiredService<DashboardCommands>();
        var opened = await Stored(harness);
        Assert.Null(change switch
        {
            "moved" => await commands.SaveLayout(1, true, opened, [new TilePlacement(1, 4, 0, 4, 3), new TilePlacement(2, 0, 8, 4, 3)], CancellationToken.None),
            "added" => await Run(harness, "add", canUpdate: true),
            "removed" => await Run(harness, "remove", canUpdate: true, tileId: 2),
            _ => throw new ArgumentOutOfRangeException(nameof(change)),
        });
        var changed = await Edited(harness);

        string? refused = await commands.SaveLayout(1, true, opened, [new TilePlacement(1, 0, 12, 4, 3), new TilePlacement(2, 4, 12, 4, 3)], CancellationToken.None);

        Assert.Equal(DashboardCommands.StaleLayoutMessage, refused);
        Assert.Equal(changed, await Edited(harness));
    }

    // Bug: a layout save moves a tile of another dashboard.
    [Fact]
    public async Task A_layout_that_places_a_tile_of_another_dashboard_is_refused_whole()
    {
        using var harness = WithTiles();
        using var scope = harness.Services.CreateScope();
        var before = await Edited(harness);
        var other = await harness.Tiles.Find(3, CancellationToken.None);

        string? refused = await scope.ServiceProvider.GetRequiredService<DashboardCommands>().SaveLayout(1, true, await Stored(harness),
            [new TilePlacement(1, 0, 0, 4, 3), new TilePlacement(2, 4, 0, 4, 3), new TilePlacement(3, 8, 0, 4, 3)], CancellationToken.None);

        Assert.NotNull(refused);
        Assert.Equal(before, await Edited(harness));
        Assert.Equal(other, await harness.Tiles.Find(3, CancellationToken.None));
    }

    // Bug: an editor without a data source's permission, or of a source unavailable in this contact model, opens its tile's properties
    // through the URL, reads its options and changes its settings, though the tile hides its data from them.
    [Theory]
    [InlineData("Tests.Source", false, false, false)]
    [InlineData("Tests.Source", true, false, true)]
    [InlineData("Tests.WithCdp", true, false, false)]
    [InlineData("Tests.WithCdp", true, true, true)]
    public async Task Tile_properties_are_editable_only_with_the_sources_permission_in_a_contact_model_it_works_with(string source, bool granted,
        bool customerDataPlatform, bool editable)
    {
        using var harness = new LoaderHarness { CustomerDataPlatform = customerDataPlatform };
        harness.Tiles.AddSource(5, null, source);
        using var scope = harness.Services.CreateScope();
        var commands = scope.ServiceProvider.GetRequiredService<DashboardCommands>();
        Task<bool> Has(string permission) => Task.FromResult(granted);
        var before = await harness.Tiles.Find(5, CancellationToken.None);

        var (tile, _, problem) = await commands.FindEditable(1, true, 5, Has, CancellationToken.None);
        string? refused = await commands.SaveProperties(1, true, 5, new ReportViewer(42, Has, _ => Task.FromResult(true)), "Renamed", null, null, null, CancellationToken.None);

        Assert.Equal(editable, tile is not null);
        Assert.Equal(editable ? null : DashboardCommands.NotEditableMessage, problem);
        Assert.Equal(editable ? null : DashboardCommands.NotEditableMessage, refused);
        Assert.Equal(editable ? "Renamed" : before!.Title, Assert.Single(await Edited(harness)).Title);
    }

    // Bug: a direct call adds a data source or widget the picker hides from this user.
    [Fact]
    public async Task Adding_a_component_without_its_permission_is_refused()
    {
        using var harness = WithTiles();
        using var scope = harness.Services.CreateScope();

        var (tile, problem) = await scope.ServiceProvider.GetRequiredService<DashboardCommands>()
            .AddTile(1, true, "Tests.Probe", null, _ => Task.FromResult(false), CancellationToken.None);

        Assert.Null(tile);
        Assert.Equal(DashboardCommands.NotUsableMessage, problem);
        Assert.Equal(2, (await Edited(harness)).Count);
    }

    // Bug: a tile added from free space goes to the first free spot instead, or is stored outside the grid, over another tile or too small.
    [Theory]
    [InlineData(6, 20, 5, 2, true)]
    [InlineData(10, 20, 4, 3, false)]
    [InlineData(0, -1, 4, 3, false)]
    [InlineData(0, 0, 4, 3, false)]
    [InlineData(6, 20, 1, 1, false)]
    public async Task A_new_tile_goes_exactly_where_it_was_asked_or_nowhere(int x, int y, int width, int height, bool added)
    {
        using var harness = WithTiles();
        await harness.Tiles.SaveLayout([new TilePlacement(1, 0, 0, 4, 3), new TilePlacement(2, 4, 0, 4, 3)]);
        using var scope = harness.Services.CreateScope();
        var before = await Stored(harness);

        var (tile, problem) = await scope.ServiceProvider.GetRequiredService<DashboardCommands>()
            .AddTile(1, true, "Tests.Probe", new TilePlacement(0, x, y, width, height), _ => Task.FromResult(true), CancellationToken.None);

        var after = (await Stored(harness)).Except(before).ToList();
        Assert.Equal(added ? null : DashboardCommands.PlaceNotFreeMessage, problem);
        Assert.Equal(added ? [new TilePlacement(tile!.Placement.TileId, x, y, width, height)] : [], after);
    }
}
