using System.Globalization;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Layout;

/// <summary>Decides which dashboard layouts the server stores, and where a new tile goes. Pure: reads only the widget registrations.</summary>
/// <param name="registry">Supplies each data source's and widget's minimum tile size.</param>
internal sealed class TileLayoutRules(ReportRegistry registry)
{
    /// <summary>Columns of the dashboard grid.</summary>
    internal const int Columns = 12;

    /// <summary>Most rows one tile may span.</summary>
    internal const int MaxHeight = 24;

    /// <summary>Checks a complete layout for one dashboard. Any problem refuses the whole layout.</summary>
    /// <param name="layout">A placement for every tile of the dashboard, as the client sent it.</param>
    /// <param name="dashboardTiles">The dashboard's stored tiles: tile ID to data source or widget identifier.</param>
    /// <param name="nameTile">Gives the name of a tile in the description, by tile ID; null names it by its ID.</param>
    /// <returns>A description of the first problem; null when the layout can be stored.</returns>
    public string? FindProblem(IReadOnlyList<TilePlacement> layout, IReadOnlyDictionary<int, string> dashboardTiles, Func<int, string>? nameTile = null) =>
        FindProblems(layout, dashboardTiles, nameTile).FirstOrDefault();

    /// <summary>Checks a complete layout for one dashboard, one problem at a time as the result is read.</summary>
    /// <param name="layout">A placement for every tile of the dashboard.</param>
    /// <param name="dashboardTiles">The dashboard's tiles: tile ID to data source or widget identifier.</param>
    /// <param name="nameTile">Gives the name of a tile in a description, by tile ID; null names it by its ID.</param>
    /// <returns>A description of each problem; none when the layout can be stored.</returns>
    public IEnumerable<string> FindProblems(IReadOnlyList<TilePlacement> layout, IReadOnlyDictionary<int, string> dashboardTiles, Func<int, string>? nameTile = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(dashboardTiles);
        nameTile ??= tileId => tileId.ToString(CultureInfo.InvariantCulture);

        // A save replaces the whole layout, so it must place every tile of this dashboard exactly once and nothing else.
        if (layout.Count != dashboardTiles.Count
            || layout.Select(tile => tile.TileId).Distinct().Count() != layout.Count
            || layout.Any(tile => !dashboardTiles.ContainsKey(tile.TileId)))
        {
            yield return "The layout must place every tile of this dashboard exactly once, and no other tile.";
            yield break;
        }

        foreach (var tile in layout)
        {
            if (!IsInGrid(tile))
            {
                yield return $"Tile {nameTile(tile.TileId)} is outside the {Columns}-column grid or taller than {MaxHeight} rows.";
                continue;
            }

            // A tile whose data source or widget is no longer registered keeps the size it has; only the grid and overlaps apply to it.
            if (registry.FindComponent(dashboardTiles[tile.TileId]) is { } component && IsTooSmall(tile, component))
            {
                yield return $"Tile {nameTile(tile.TileId)} is smaller than the minimum of {component.MinWidth} × {component.MinHeight}.";
            }
        }

        for (int first = 0; first < layout.Count; first++)
        {
            for (int second = first + 1; second < layout.Count; second++)
            {
                if (Overlaps(layout[first], layout[second]))
                {
                    yield return $"Tiles {nameTile(layout[first].TileId)} and {nameTile(layout[second].TileId)} overlap.";
                }
            }
        }
    }

    /// <summary>Tells whether a new tile can go where the user asked: inside the grid, at least its minimum size, and covering no other tile.</summary>
    /// <param name="existing">The dashboard's current tiles.</param>
    /// <param name="place">The new tile's place, from the client.</param>
    /// <param name="component">The new tile's data source or widget.</param>
    /// <returns>True when the tile can be stored there.</returns>
    public static bool Fits(IEnumerable<TilePlacement> existing, TilePlacement place, ReportComponentRegistration component)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(component);
        return IsInGrid(place) && !IsTooSmall(place, component) && !existing.Any(tile => Overlaps(tile, place));
    }

    /// <summary>Finds where a new tile goes: the first free spot that fits it, scanning rows top-down, then columns left to right, gaps included.</summary>
    /// <param name="existing">The dashboard's current tiles.</param>
    /// <param name="width">The new tile's width in columns, 1 to 12.</param>
    /// <param name="height">The new tile's height in rows, at least 1.</param>
    /// <returns>The column and row of the new tile's top-left corner.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When the size can't fit the grid.</exception>
    public static (int X, int Y) Place(IReadOnlyCollection<TilePlacement> existing, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(width, Columns);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

        // Ends at the latest on the row below the lowest tile, which is free across the whole grid.
        for (int y = 0; ; y++)
        {
            for (int x = 0; x + width <= Columns; x++)
            {
                var candidate = new TilePlacement(0, x, y, width, height);
                if (!existing.Any(tile => Overlaps(tile, candidate)))
                {
                    return (x, y);
                }
            }
        }
    }

    /// <summary>Moves tiles up over the rows that hidden tiles leave empty. Rows without any tile, and the space beside a shown tile, stay.</summary>
    /// <param name="shown">The places of the tiles to show.</param>
    /// <param name="hidden">The places of the hidden tiles.</param>
    /// <returns>The places of the shown tiles, in the same order.</returns>
    public static IReadOnlyList<TilePlacement> CloseRows(IReadOnlyList<TilePlacement> shown, IEnumerable<TilePlacement> hidden)
    {
        static IEnumerable<int> Rows(IEnumerable<TilePlacement> places) => places.SelectMany(place => Enumerable.Range(place.Y, place.Height));

        int[] empty = Rows(hidden).Except(Rows(shown)).ToArray();
        return [.. shown.Select(place => place with { Y = place.Y - empty.Count(row => row < place.Y) })];
    }

    /// <summary>
    /// Arranges tiles without gaps: they fill rows in the given order, and the tiles of a row are widened to fill the grid and made as tall as
    /// its tallest.
    /// </summary>
    /// <param name="tiles">The tiles with their sizes; their places don't matter.</param>
    /// <returns>The tiles with their new places, in the same order.</returns>
    public static IReadOnlyList<TilePlacement> Pack(IEnumerable<TilePlacement> tiles)
    {
        var packed = new List<TilePlacement>();
        var row = new List<TilePlacement>();
        int top = 0;
        void Close()
        {
            int used = row.Sum(tile => tile.Width);
            int height = row.Max(tile => tile.Height);
            var (x, before) = (0, 0);
            foreach (var tile in row)
            {
                // Each edge moves in proportion, so the last one is always the edge of the grid.
                before += tile.Width;
                int end = before * Columns / used;
                packed.Add(tile with { X = x, Y = top, Width = end - x, Height = height });
                x = end;
            }

            top += height;
            row.Clear();
        }

        foreach (var tile in tiles)
        {
            if (row.Sum(other => other.Width) + tile.Width > Columns)
            {
                Close();
            }

            row.Add(tile);
        }

        if (row.Count > 0)
        {
            Close();
        }

        return packed;
    }

    /// <summary>Tells whether a tile lies inside the grid's columns and isn't too tall.</summary>
    /// <param name="tile">The tile's place.</param>
    /// <returns>True when it does.</returns>
    private static bool IsInGrid(TilePlacement tile) =>
        tile.X >= 0 && tile.Y >= 0 && tile.Width >= 1 && tile.Height >= 1 && tile.X + (long)tile.Width <= Columns && tile.Height <= MaxHeight;

    /// <summary>Tells whether a tile is smaller than its data source or widget allows.</summary>
    /// <param name="tile">The tile's place.</param>
    /// <param name="component">The data source or widget.</param>
    /// <returns>True when it is too narrow or too low.</returns>
    private static bool IsTooSmall(TilePlacement tile, ReportComponentRegistration component) =>
        tile.Width < component.MinWidth || tile.Height < component.MinHeight;

    /// <summary>Tells whether two tiles share at least one grid cell; touching edges don't.</summary>
    /// <param name="a">One tile.</param>
    /// <param name="b">The other tile.</param>
    /// <returns>True when they overlap.</returns>
    private static bool Overlaps(TilePlacement a, TilePlacement b) =>
        a.X < (long)b.X + b.Width && b.X < (long)a.X + a.Width && a.Y < (long)b.Y + b.Height && b.Y < (long)a.Y + a.Height;
}
