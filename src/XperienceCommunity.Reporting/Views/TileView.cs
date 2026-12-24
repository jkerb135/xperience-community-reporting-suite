using System.Text.Json.Serialization;

namespace XperienceCommunity.Reporting.Views;

/// <summary>What a marketer picked for a data source tile; stored as the tile's view JSON and checked against the source on every save and load.</summary>
internal sealed class TileView
{
    /// <summary>Gets or sets how the tile shows its data; null in a view that was never configured.</summary>
    public ReportViewKind? Kind { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the date the range filters on; null for the data source's time dimension, <see cref="ReportContext.AllDates"/>
    /// to ignore the range.
    /// </summary>
    public string? Date { get; set; }

    /// <summary>Gets or sets the identifiers of the measures shown.</summary>
    public List<string> Measures { get; set; } = [];

    /// <summary>Gets or sets the identifiers of the fields grouped by (Bar, Column, Donut and Table).</summary>
    public List<string> GroupBy { get; set; } = [];

    /// <summary>Gets or sets the dimension a Line, Bar or Column view splits its one measure by; null for no split.</summary>
    public string? SplitBy { get; set; }

    /// <summary>Gets or sets how the parts of a split Bar or Column stand together.</summary>
    public ReportArrangement Arrangement { get; set; }

    /// <summary>Gets or sets the time buckets of the time dimension.</summary>
    public ReportGrain Grain { get; set; } = ReportGrain.Day;

    /// <summary>Gets or sets how many groups or rows are kept (Bar, Column, Donut, Table, Rows); a Bar or Column by a date shows every period.</summary>
    public int TopN { get; set; } = 10;

    /// <summary>Gets or sets whether Bar, Column and Donut fold the groups past <see cref="TopN"/> into "Other".</summary>
    public bool Other { get; set; }

    /// <summary>Gets or sets the field or column a Table or Rows view sorts by; null for the first measure, or no order for Rows.</summary>
    public string? SortBy { get; set; }

    /// <summary>Gets or sets whether the sort puts the largest first.</summary>
    public bool SortDescending { get; set; } = true;

    /// <summary>Gets or sets what a Number view compares its figure with.</summary>
    [JsonConverter(typeof(ReportComparisonConverter))]
    public ReportComparison Compare { get; set; }

    /// <summary>
    /// Gets or sets the number to reach when <see cref="Compare"/> is <see cref="ReportComparison.Target"/>, in the measure's own unit: per month for
    /// a measure whose values add up, for any range otherwise.
    /// </summary>
    public decimal? Target { get; set; }
}
