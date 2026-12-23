using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting.Views;

/// <summary>The part of a <see cref="TileView"/> a slot's fields are stored in.</summary>
internal enum ReportSlotPart
{
    /// <summary><see cref="TileView.Measures"/>.</summary>
    Measures,

    /// <summary><see cref="TileView.GroupBy"/>.</summary>
    GroupBy,

    /// <summary><see cref="TileView.SplitBy"/>.</summary>
    SplitBy,
}

/// <summary>Which fields of a data source fit a slot.</summary>
internal enum ReportSlotField
{
    /// <summary>A measure.</summary>
    Measure,

    /// <summary>A dimension or the time dimension.</summary>
    Grouping,

    /// <summary>A dimension, not the time dimension.</summary>
    Dimension,

    /// <summary>A dimension that holds countries.</summary>
    Country,
}

/// <summary>One input of a view that a marketer fills with fields of the data source, such as the measure of a Bar view.</summary>
/// <param name="Part">Where the picked fields are stored.</param>
/// <param name="Field">The fields that fit.</param>
/// <param name="Min">The fewest fields it needs; 0 when it may stay empty.</param>
/// <param name="Max">The most fields it takes.</param>
internal sealed record ReportViewSlot(ReportSlotPart Part, ReportSlotField Field, int Min, int Max)
{
    private static readonly ReportViewSlot oneMeasure = new(ReportSlotPart.Measures, ReportSlotField.Measure, 1, 1);
    private static readonly ReportViewSlot measures = new(ReportSlotPart.Measures, ReportSlotField.Measure, 1, ReportViews.MaxMeasures);
    private static readonly ReportViewSlot split = new(ReportSlotPart.SplitBy, ReportSlotField.Dimension, 0, 1);
    private static readonly ReportViewSlot oneGrouping = new(ReportSlotPart.GroupBy, ReportSlotField.Grouping, 1, 1);

    /// <summary>Gives the slots of a view.</summary>
    /// <param name="kind">The view.</param>
    /// <returns>The slots; none for Rows, whose columns the data source gives.</returns>
    public static IReadOnlyList<ReportViewSlot> Of(ReportViewKind kind) => kind switch
    {
        ReportViewKind.Number => [oneMeasure],
        ReportViewKind.Line => [measures, split],
        ReportViewKind.Bar or ReportViewKind.Column => [oneGrouping, oneMeasure, split],
        ReportViewKind.Donut => [oneGrouping, oneMeasure],
        ReportViewKind.Map => [new(ReportSlotPart.GroupBy, ReportSlotField.Country, 1, 1), oneMeasure],
        ReportViewKind.Table => [new(ReportSlotPart.GroupBy, ReportSlotField.Grouping, 0, ReportViews.MaxGroupings), measures],
        ReportViewKind.Rows or _ => [],
    };

    /// <summary>Tells whether a field can fill the slot.</summary>
    /// <param name="field">A field of the data source.</param>
    /// <returns>True when it fits.</returns>
    public bool Accepts(ReportField field) => Field switch
    {
        ReportSlotField.Measure => field.Kind == ReportFieldKind.Measure,
        ReportSlotField.Grouping => field.Kind != ReportFieldKind.Measure,
        ReportSlotField.Dimension => field.Kind == ReportFieldKind.Dimension,
        ReportSlotField.Country => field.HasCountries,
        _ => false,
    };

    /// <summary>Tells whether a data source has enough fields for the slot.</summary>
    /// <param name="schema">The data source's description.</param>
    /// <returns>True when it can be filled.</returns>
    public bool CanBeFilled(ReportSourceSchema schema) => schema.Fields.Count(Accepts) >= Min;

    /// <summary>Tells whether a view fills the slot with the right number of fields that fit.</summary>
    /// <param name="view">The view.</param>
    /// <param name="schema">The data source's description.</param>
    /// <returns>True when it does.</returns>
    public bool IsFilled(TileView view, ReportSourceSchema schema)
    {
        IReadOnlyList<string> picked = Part switch
        {
            ReportSlotPart.Measures => view.Measures ?? [],
            ReportSlotPart.GroupBy => view.GroupBy ?? [],
            ReportSlotPart.SplitBy or _ => view.SplitBy is null ? [] : [view.SplitBy],
        };
        return picked.Count >= Min && picked.Count <= Max && picked.All(identifier => schema.Find(identifier) is { } field && Accepts(field));
    }
}
