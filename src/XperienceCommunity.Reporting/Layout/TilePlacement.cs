namespace XperienceCommunity.Reporting.Layout;

/// <summary>Where one tile sits on a dashboard's grid, in grid cells.</summary>
/// <param name="TileId">The tile's ID.</param>
/// <param name="X">Column of the left edge, from 0.</param>
/// <param name="Y">Row of the top edge, from 0.</param>
/// <param name="Width">Width in columns.</param>
/// <param name="Height">Height in rows.</param>
internal readonly record struct TilePlacement(int TileId, int X, int Y, int Width, int Height);
