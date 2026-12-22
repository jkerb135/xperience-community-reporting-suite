using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting;

/// <summary>One tile of a <see cref="DashboardDefinition"/>, placed on the dashboard's grid of 12 columns.</summary>
/// <param name="ComponentIdentifier">The identifier the data source or custom widget is registered under.</param>
/// <param name="Title">The tile's title; required, at most <see cref="TileInfo.TitleMaxLength"/> characters.</param>
/// <param name="X">Column of the left edge, from 0.</param>
/// <param name="Y">Row of the top edge, from 0.</param>
/// <param name="Width">Width in columns, at least the component's <c>MinWidth</c>.</param>
/// <param name="Height">Height in rows, at least the component's <c>MinHeight</c>.</param>
public sealed record TileDefinition(string ComponentIdentifier, string Title, int X, int Y, int Width, int Height)
{
    /// <summary>
    /// Gets the plain text shown under the title, such as what the numbers count; null for none, at most
    /// <see cref="TileInfo.DescriptionMaxLength"/> characters.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Gets how a data source tile shows its data; null for a custom widget, or for a tile that asks to be configured.</summary>
    public ReportView? View { get; init; }

    /// <summary>
    /// Gets what the tile does with dashboard filters instead of following them, by the identifier of a filter its data source or widget
    /// declares; empty when it follows all of them.
    /// </summary>
    public IReadOnlyDictionary<string, TileFilter> Filters { get; init; } = new Dictionary<string, TileFilter>();

    /// <summary>
    /// Gets the data source's settings or the widget's properties, an instance of the component's own settings or properties class;
    /// null for its defaults.
    /// </summary>
    public object? Properties { get; init; }

    /// <summary>
    /// Gets the settings of the data source's extenders: at most one instance of each settings class of an
    /// <see cref="SqlReportDataSourceExtender{TSettings}"/>. Extenders without one here use their defaults.
    /// </summary>
    public IReadOnlyList<object> ExtenderProperties { get; init; } = [];
}
