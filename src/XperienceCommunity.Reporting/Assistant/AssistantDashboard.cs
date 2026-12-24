using System.ComponentModel;
using System.Text.Json;

namespace XperienceCommunity.Reporting.Assistant;

/// <summary>A dashboard as an assistant reads and saves it.</summary>
/// <param name="CodeName">The code name.</param>
/// <param name="DisplayName">The name shown to admin users.</param>
/// <param name="DefaultRangeDays">The date range, in days, the dashboard opens with.</param>
/// <param name="Workspace">
/// The code name of the workspace it belongs to. When read, null means shared. When saved, null keeps the workspace of a replaced dashboard and an
/// empty text shares the dashboard.
/// </param>
/// <param name="Tiles">The tiles.</param>
internal sealed record AssistantDashboard(string CodeName, string DisplayName, int DefaultRangeDays, string? Workspace, IReadOnlyList<AssistantTile> Tiles)
{
    /// <summary>Gets the identifiers of the filters people can choose on it. When saved, a replaced dashboard keeps its filters besides these; null adds none.</summary>
    public IReadOnlyList<string>? Filters { get; init; }

    /// <summary>
    /// Gets the values the dashboard opens with, by the identifier of one of its filters. When saved, a replaced dashboard keeps the values of the filters that
    /// aren't here; null changes none.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>>? FilterValues { get; init; }
}

/// <summary>One tile as an assistant reads and saves it.</summary>
internal sealed record AssistantTile
{
    /// <summary>Gets the identifier of the data source or widget.</summary>
    [Description("Required. Identifier of the data source or widget, exactly as list_components gives it.")]
    public string? Component { get; init; }

    /// <summary>Gets the title.</summary>
    [Description("Required. The title shown on the tile.")]
    public string? Title { get; init; }

    /// <summary>Gets the text shown under the title.</summary>
    [Description("Plain text shown under the title, at most 200 characters, such as what the numbers count. Leave out for none.")]
    public string? Description { get; init; }

    /// <summary>Gets the column of the left edge.</summary>
    [Description("Column of the left edge, 0 to 11. Give both x and y, or neither to have the tile placed at the first free spot.")]
    public int? X { get; init; }

    /// <summary>Gets the row of the top edge.</summary>
    [Description("Row of the top edge, from 0. Give both x and y, or neither.")]
    public int? Y { get; init; }

    /// <summary>Gets the width in columns.</summary>
    [Description("Width in columns of the 12-column grid. Left out: the component's default width.")]
    public int? Width { get; init; }

    /// <summary>Gets the height in rows.</summary>
    [Description("Height in rows, at most 24. Left out: the component's default height.")]
    public int? Height { get; init; }

    /// <summary>Gets how a data source tile shows its data.</summary>
    [Description("How a data source tile shows its data; a data source tile without it only says \"Configure this tile\". Leave out for a widget.")]
    public AssistantView? View { get; init; }

    /// <summary>Gets the settings as a JSON object.</summary>
    [Description("Settings as a JSON object keyed by the names get_component_settings gives. Settings left out keep their defaults. Leave out when the component has none.")]
    public JsonElement? Settings { get; init; }

    /// <summary>Gets what the tile does with dashboard filters instead of following them.</summary>
    [Description("Only for filters the tile must not follow: a JSON object keyed by filter identifier, one of the filters list_components gives for the component. Leave out to follow the dashboard's filters.")]
    public IReadOnlyDictionary<string, AssistantTileFilter>? Filters { get; init; }
}

/// <summary>What a tile does with one dashboard filter, as an assistant reads and saves it.</summary>
internal sealed record AssistantTileFilter
{
    /// <summary>Gets the name of the rule's mode.</summary>
    [Description("Required. ignore: the tile shows all data, whatever people choose. fixed: the tile always uses the values.")]
    public string? Mode { get; init; }

    /// <summary>Gets the values a fixed filter uses.</summary>
    [Description("For fixed: at least one value of the filter, as its options have them, often IDs. Leave out for ignore.")]
    public IReadOnlyList<string>? Values { get; init; }
}

/// <summary>A data source tile's view as an assistant reads and saves it.</summary>
internal sealed record AssistantView
{
    /// <summary>Gets the name of the view.</summary>
    [Description("Required. One of the views list_components gives for the data source. number: 1 measure as a big number. "
        + "line: 1 to 6 measures over time, or 1 measure with splitBy. bar (horizontal), column (vertical), donut: 1 measure by 1 groupBy field; bar and column by the time field show every period in date order, at most 50. Both can have splitBy. "
        + "table: 1 to 6 measures by 0 to 2 groupBy fields. rows: detail rows, without measures or groupBy.")]
    public string? Kind { get; init; }

    /// <summary>What <see cref="Date"/> holds for a tile that ignores the range.</summary>
    public const string AllDates = "all";

    /// <summary>Gets the date the range filters on.</summary>
    [Description("The date the dashboard's range filters on. Leave out for the data source's time field. A field of type additionalTime: that date instead, "
        + "which is then also the one to group by. all: ignore the range, for SQL data sources; not with line, compare or grouping by a date.")]
    public string? Date { get; init; }

    /// <summary>Gets the identifiers of the measures.</summary>
    [Description("Measure identifiers from list_components.")]
    public IReadOnlyList<string>? Measures { get; init; }

    /// <summary>Gets the identifiers of the fields grouped by.</summary>
    [Description("Field identifiers from list_components to group by, for bar, column, donut and table.")]
    public IReadOnlyList<string>? GroupBy { get; init; }

    /// <summary>Gets the dimension a line, bar or column view is split by.</summary>
    [Description("For bar, column, and line with exactly 1 measure: a field other than the time field and the groupBy field. Draws one line, or one part of every bar, "
        + "for each of its 5 largest values and one for the rest.")]
    public string? SplitBy { get; init; }

    /// <summary>Gets the name of how the parts of a split bar stand together.</summary>
    [Description("For bar and column with splitBy. clustered (default): the parts side by side. stacked: on top of each other, only for additive measures. "
        + "stacked100: the same, with each part as its share of the bar's total.")]
    public string? Arrangement { get; init; }

    /// <summary>Gets the name of the time buckets.</summary>
    [Description("Time buckets when the view shows the time field: day (default), week or month.")]
    public string? Grain { get; init; }

    /// <summary>Gets the most groups or rows shown.</summary>
    [Description("Most groups or rows shown. bar, column and donut: 5 to 50, default 10; not used by bar and column grouped by a time field. table: 1 to 500, default 10. rows: 1 to 500, default 50.")]
    public int? TopN { get; init; }

    /// <summary>Gets whether the remaining groups are added up.</summary>
    [Description("For bar, column and donut: whether to add up the remaining groups as \"Other\", which counts as one of the 50 groups.")]
    public bool? Other { get; init; }

    /// <summary>Gets the identifier of the column sorted by.</summary>
    [Description("For table: one of its groupBy fields or measures, default the first measure. For rows: a column of the detail rows; an unknown one is ignored.")]
    public string? SortBy { get; init; }

    /// <summary>Gets whether the largest comes first.</summary>
    [Description("For table and rows: whether the largest comes first. Default true.")]
    public bool? SortDescending { get; init; }

    /// <summary>Gets the name of what the number is compared with.</summary>
    [Description("For number: what to compare it with. none (default). previousPeriod: the period of the same length just before. "
        + "lastYear: the same dates one year earlier. target: the number in target.")]
    public string? Compare { get; init; }

    /// <summary>Gets the number to reach.</summary>
    [Description("For number with compare target: the number to reach, greater than 0, in the measure's unit: 0.25 for 25 %, seconds for a duration. "
        + "For an additive measure it is per month, and the dashboard's range takes its share by days; otherwise it holds for any range.")]
    public decimal? Target { get; init; }
}
