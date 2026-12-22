using System.ComponentModel;

using XperienceCommunity.Reporting.Assistant;

namespace XperienceCommunity.Reporting.Aira;

/// <summary>The dashboards the user can open, as the analyst reads them.</summary>
/// <param name="Dashboards">The dashboards by name.</param>
/// <param name="Note">Says that some were left out; null when all are listed.</param>
internal sealed record AnalystDashboards(IReadOnlyList<AnalystDashboard> Dashboards, string? Note);

/// <summary>A dashboard and the tiles the user may see.</summary>
/// <param name="Name">The dashboard's name.</param>
/// <param name="Path">Its address in the administration.</param>
/// <param name="Tiles">The tiles in reading order.</param>
internal sealed record AnalystDashboard(string Name, string Path, IReadOnlyList<AnalystTile> Tiles);

/// <summary>A tile on a dashboard.</summary>
/// <param name="TileId">The ID to read or copy it by.</param>
/// <param name="Title">The title shown on it.</param>
/// <param name="Source">The name of its data source or widget.</param>
/// <param name="View">How it shows its data; null for a widget or a tile without a view.</param>
/// <param name="Readable">Whether the analyst may read its numbers.</param>
internal sealed record AnalystTile(int TileId, string Title, string Source, string? View, bool Readable);

/// <summary>What a tile shows for a range, or why there is nothing.</summary>
/// <param name="Problem">Why there are no numbers; null when there are.</param>
internal sealed record AnalystReading(string? Problem = null)
{
    /// <summary>Gets the tile's title.</summary>
    public string? Tile { get; init; }

    /// <summary>Gets the first day of the range.</summary>
    public DateOnly? From { get; init; }

    /// <summary>Gets the last day of the range.</summary>
    public DateOnly? To { get; init; }

    /// <summary>Gets the filters the numbers are narrowed by, such as "Country: Germany"; null when they are of all data.</summary>
    public IReadOnlyList<string>? Filters { get; init; }

    /// <summary>Gets the columns, each with the unit of its numbers.</summary>
    public IReadOnlyList<string>? Columns { get; init; }

    /// <summary>Gets the rows, one value for each column.</summary>
    public IReadOnlyList<IReadOnlyList<object?>>? Rows { get; init; }

    /// <summary>Gets each line's total over all days by its column; only for lines whose numbers add up.</summary>
    public IReadOnlyDictionary<string, decimal>? Totals { get; init; }

    /// <summary>Gets the note that rows were left out, with their number; null when all are here.</summary>
    public string? Cut { get; init; }
}

/// <summary>A tile the analyst wants on a new dashboard.</summary>
internal sealed record AnalystNewTile
{
    /// <summary>Gets the title.</summary>
    [Description("Required. The title shown on the tile.")]
    public string? Title { get; init; }

    /// <summary>Gets the tile whose data source and settings are copied.</summary>
    [Description("ID of a tile from list_dashboards to copy with its settings, such as its form. Give this or component, not both. Prefer it when a tile with the right data exists.")]
    public int? CopyOfTileId { get; init; }

    /// <summary>Gets the data source or widget of a tile that isn't a copy.</summary>
    [Description("Identifier from list_components, for a tile that isn't a copy. Its settings keep their defaults.")]
    public string? Component { get; init; }

    /// <summary>Gets how the tile shows its data.</summary>
    [Description("How the tile shows its data. Required with the component of a data source. For a copy: leave out to keep the copied tile's view.")]
    public AssistantView? View { get; init; }
}

/// <summary>What became of a new dashboard.</summary>
/// <param name="Created">Whether it was created.</param>
/// <param name="Path">Its address in the administration; null when it wasn't created.</param>
/// <param name="Problems">Why nothing was created; null when it was.</param>
internal sealed record AnalystCreation(bool Created, string? Path, IReadOnlyList<string>? Problems);
