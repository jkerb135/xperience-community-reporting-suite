using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Which layouts the server stores, and where a new tile goes.</summary>
public class LayoutTests
{
    // Tiles 1 and 2 show the probe widget (at least 3 × 2); tile 3's widget is no longer registered.
    private static readonly Dictionary<int, string> dashboardTiles = new() { [1] = "Tests.Probe", [2] = "Tests.Probe", [3] = "Gone.Widget" };

    [Theory]
    [InlineData("touching edges", true)]
    [InlineData("gaps", true)]
    [InlineData("unregistered widget below any minimum", true)]
    [InlineData("overlap", false)]
    [InlineData("past column 12", false)]
    [InlineData("taller than 24 rows", false)]
    [InlineData("below the widget minimum", false)]
    [InlineData("tile of another dashboard", false)]
    [InlineData("tile left out", false)]
    public void Only_layouts_the_canvas_can_draw_are_stored(string layout, bool stored)
    {
        TilePlacement[] placements = layout switch
        {
            "touching edges" => [new(1, 0, 0, 6, 2), new(2, 6, 0, 6, 2), new(3, 0, 2, 12, 2)],
            "gaps" => [new(1, 0, 0, 3, 2), new(2, 6, 5, 3, 2), new(3, 11, 9, 1, 1)],
            "unregistered widget below any minimum" => [new(1, 0, 0, 3, 2), new(2, 3, 0, 3, 2), new(3, 6, 0, 1, 1)],
            "overlap" => [new(1, 0, 0, 4, 3), new(2, 3, 2, 4, 3), new(3, 0, 10, 1, 1)],
            "past column 12" => [new(1, 9, 0, 4, 2), new(2, 0, 0, 3, 2), new(3, 0, 10, 1, 1)],
            "taller than 24 rows" => [new(1, 0, 0, 3, 25), new(2, 3, 0, 3, 2), new(3, 6, 0, 1, 1)],
            "below the widget minimum" => [new(1, 0, 0, 2, 2), new(2, 3, 0, 3, 2), new(3, 6, 0, 1, 1)],
            "tile of another dashboard" => [new(1, 0, 0, 3, 2), new(2, 3, 0, 3, 2), new(3, 6, 0, 1, 1), new(99, 7, 0, 3, 2)],
            "tile left out" => [new(1, 0, 0, 3, 2), new(2, 3, 0, 3, 2)],
            _ => throw new ArgumentOutOfRangeException(nameof(layout)),
        };
        var rules = new TileLayoutRules(new ReportRegistry([typeof(ReportRegistry).Assembly, typeof(ProbeWidget).Assembly]));

        Assert.Equal(stored, rules.FindProblem(placements, dashboardTiles) is null);
    }

    [Theory]
    [InlineData(new int[0], 4, 3, 0, 0)]
    [InlineData(new[] { 0, 0, 4, 3 }, 4, 3, 4, 0)]
    [InlineData(new[] { 0, 0, 3, 2, 7, 0, 5, 2 }, 4, 2, 3, 0)]
    [InlineData(new[] { 0, 0, 3, 2, 5, 0, 7, 2 }, 4, 2, 0, 2)]
    [InlineData(new[] { 0, 0, 12, 1, 0, 3, 12, 1 }, 12, 2, 0, 1)]
    public void A_new_tile_goes_to_the_first_free_spot_that_fits(int[] existing, int width, int height, int x, int y)
    {
        var tiles = existing.Chunk(4).Select((tile, index) => new TilePlacement(index + 1, tile[0], tile[1], tile[2], tile[3])).ToList();

        Assert.Equal((x, y), TileLayoutRules.Place(tiles, width, height));
    }
}
