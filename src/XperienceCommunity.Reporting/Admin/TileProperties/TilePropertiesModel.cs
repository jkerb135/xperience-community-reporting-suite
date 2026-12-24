using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Admin.TileProperties;

/// <summary>
/// A tile's title, description, view and filter rules as the properties panel edits them. Each view field is shown only for the views that use it; the choices
/// of the drop-downs and selectors come from the data source's description when the form is built. Names start with "Tile" so they
/// don't meet the settings class's own fields in the same form.
/// </summary>
internal sealed class TilePropertiesModel
{
    /// <summary>Gets or sets the tile's title.</summary>
    [TextInputComponent(Label = "{$xperiencecommunity.reporting.tileproperties.title.label$}", Order = 1)]
    [RequiredValidationRule]
    [MaxLengthValidationRule(TileInfo.TitleMaxLength)]
    public string TileTitle { get; set; } = string.Empty;

    /// <summary>Gets or sets the text shown under the title; empty for none.</summary>
    [TextAreaComponent(Label = "{$xperiencecommunity.reporting.tileproperties.description.label$}", ExplanationText = "{$xperiencecommunity.reporting.tileproperties.description.explanation$}", Order = 2)]
    [MaxLengthValidationRule(TileInfo.DescriptionMaxLength)]
    public string? TileDescription { get; set; }

    /// <summary>Gets or sets the view's kind, by name.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.tileproperties.view.label$}", Order = 3)]
    [RequiredValidationRule]
    public string? TileView { get; set; }

    /// <summary>Gets or sets the identifier of the date the range filters on, or <see cref="AllDates"/>.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.tileproperties.date.label$}", ExplanationText = "{$xperiencecommunity.reporting.tileproperties.date.explanation$}", Order = 3)]
    [RequiredValidationRule]
    public string? TileDate { get; set; }

    /// <summary>Gets or sets the one measure of a Number, Bar, Column, Donut or Map view.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.tileproperties.measure.label$}", Order = 6)]
    [RequiredValidationRule]
    public string? TileMeasure { get; set; }

    /// <summary>Gets or sets the measures of a Line or Table view.</summary>
    [GeneralSelectorComponent(typeof(MeasureOptions<ReportDataSource>), Label = "{$xperiencecommunity.reporting.tileproperties.measures.label$}", MaximumItems = ReportViews.MaxMeasures, Order = 6)]
    [RequiredValidationRule]
    public IEnumerable<string> TileMeasures { get; set; } = [];

    /// <summary>Gets or sets the field a Bar, Column or Donut view groups by.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.tileproperties.groupby.label$}", Order = 4)]
    [RequiredValidationRule]
    public string? TileGroupBy { get; set; }

    /// <summary>Gets or sets the dimension that holds countries a Map view shows.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.tileproperties.mapby.label$}", Order = 4)]
    [RequiredValidationRule]
    public string? TileMapBy { get; set; }

    /// <summary>Gets or sets the fields a Table view groups by.</summary>
    [GeneralSelectorComponent(typeof(GroupingOptions<ReportDataSource>), Label = "{$xperiencecommunity.reporting.tileproperties.groupings.label$}", MaximumItems = ReportViews.MaxGroupings, ExplanationText = "{$xperiencecommunity.reporting.tileproperties.groupings.explanation$}", Order = 4)]
    public IEnumerable<string> TileGroupings { get; set; } = [];

    /// <summary>Gets or sets the dimension a Line, Bar or Column view splits its one measure by; empty for no split.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.tileproperties.splitby.label$}", ExplanationText = "{$xperiencecommunity.reporting.tileproperties.splitby.explanation$}", Placeholder = "{$xperiencecommunity.reporting.tileproperties.splitby.placeholder$}", Order = 7)]
    public string? TileSplitBy { get; set; }

    /// <summary>Gets or sets how the parts of a split Bar or Column view stand together, by name.</summary>
    [RadioGroupComponent(Label = "{$xperiencecommunity.reporting.tileproperties.arrangement.label$}", Options = "Clustered;{$xperiencecommunity.reporting.arrangements.clustered$}\r\nStacked;{$xperiencecommunity.reporting.arrangements.stacked$}\r\nStacked100;{$xperiencecommunity.reporting.arrangements.stacked100$}", Inline = true, Order = 8)]
    public string TileArrangement { get; set; } = nameof(ReportArrangement.Clustered);

    /// <summary>Gets or sets the time grain, by name.</summary>
    [RadioGroupComponent(Label = "{$xperiencecommunity.reporting.tileproperties.grain.label$}", Options = "Day;{$xperiencecommunity.reporting.grains.day$}\r\nWeek;{$xperiencecommunity.reporting.grains.week$}\r\nMonth;{$xperiencecommunity.reporting.grains.month$}", Inline = true, Order = 9)]
    public string TileGrain { get; set; } = nameof(ReportGrain.Day);

    /// <summary>Gets or sets the column a Table view sorts by; empty for its first measure.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.tileproperties.sortby.label$}", Placeholder = "{$xperiencecommunity.reporting.tileproperties.sortby.placeholder$}", Order = 10)]
    public string? TileSortBy { get; set; }

    /// <summary>Gets or sets the column a Rows view sorts by; empty for the data source's order.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.tileproperties.rowssortby.label$}", Placeholder = "{$xperiencecommunity.reporting.tileproperties.rowssortby.placeholder$}", Order = 10)]
    public string? TileRowsSortBy { get; set; }

    /// <summary>Gets or sets whether a Table or Rows view sorts in descending order.</summary>
    [CheckBoxComponent(Label = "{$xperiencecommunity.reporting.tileproperties.sortdescending.label$}", Order = 11)]
    public bool TileSortDescending { get; set; } = true;

    /// <summary>Gets or sets the most groups a Bar, Column or Donut view shows.</summary>
    [NumberInputComponent(Label = "{$xperiencecommunity.reporting.tileproperties.topgroups.label$}", ExplanationText = "{$xperiencecommunity.reporting.tileproperties.topgroups.explanation$}", Order = 12)]
    [MinimumIntegerValueValidationRule(5)]
    [MaximumIntegerValueValidationRule(50)]
    public int TileTopGroups { get; set; } = 10;

    /// <summary>Gets or sets the most rows a Table view shows.</summary>
    [NumberInputComponent(Label = "{$xperiencecommunity.reporting.tileproperties.toprows.label$}", ExplanationText = "{$xperiencecommunity.reporting.tileproperties.toprows.explanation$}", Order = 12)]
    [MinimumIntegerValueValidationRule(1)]
    [MaximumIntegerValueValidationRule(TableResult.MaxRows)]
    public int TileTopRows { get; set; } = 10;

    /// <summary>Gets or sets the most rows a Rows view shows.</summary>
    [NumberInputComponent(Label = "{$xperiencecommunity.reporting.tileproperties.topdetailrows.label$}", ExplanationText = "{$xperiencecommunity.reporting.tileproperties.topdetailrows.explanation$}", Order = 12)]
    [MinimumIntegerValueValidationRule(1)]
    [MaximumIntegerValueValidationRule(TableResult.MaxRows)]
    public int TileTopDetailRows { get; set; } = 50;

    /// <summary>Gets or sets whether a Bar, Column or Donut view folds the rest of the groups into "Other".</summary>
    [CheckBoxComponent(Label = "{$xperiencecommunity.reporting.tileproperties.other.label$}", Order = 13)]
    public bool TileOther { get; set; }

    /// <summary>Gets or sets what a Number view compares with, by name.</summary>
    [DropDownComponent(Label = "{$xperiencecommunity.reporting.tileproperties.compare.label$}", Options = "None;{$xperiencecommunity.reporting.comparisons.none$}\r\nPreviousPeriod;{$xperiencecommunity.reporting.comparisons.previousperiod$}\r\nLastYear;{$xperiencecommunity.reporting.comparisons.lastyear$}\r\nTarget;{$xperiencecommunity.reporting.comparisons.target$}", Order = 13)]
    [RequiredValidationRule]
    public string? TileCompare { get; set; } = nameof(ReportComparison.None);

    /// <summary>Gets or sets the target per month of a measure whose values add up, as the editor types it: 25 for 25%.</summary>
    [DecimalNumberInputComponent(Label = "{$xperiencecommunity.reporting.tileproperties.monthlytarget.label$}", ExplanationText = "{$xperiencecommunity.reporting.tileproperties.monthlytarget.explanation$}", Order = 13)]
    [RequiredValidationRule]
    public decimal? TileMonthlyTarget { get; set; }

    /// <summary>Gets or sets the target of any other measure, as the editor types it: 25 for 25%.</summary>
    [DecimalNumberInputComponent(Label = "{$xperiencecommunity.reporting.tileproperties.target.label$}", ExplanationText = "{$xperiencecommunity.reporting.tileproperties.target.explanation$}", Order = 13)]
    [RequiredValidationRule]
    public decimal? TileTarget { get; set; }

    /// <summary>Gets or sets the identifiers of the dashboard filters the tile ignores.</summary>
    [GeneralSelectorComponent(typeof(TileFilterOptions<ReportDataSource>), Label = "{$xperiencecommunity.reporting.tileproperties.ignoredfilters.label$}",
        ExplanationText = "{$xperiencecommunity.reporting.tileproperties.ignoredfilters.explanation$}", Order = 14)]
    public IEnumerable<string> TileIgnoredFilters { get; set; } = [];

    /// <summary>Gets or sets the values the tile always uses, each as <see cref="FixedValue"/> gives it.</summary>
    [GeneralSelectorComponent(typeof(TileFilterValueOptions<ReportDataSource>), Label = "{$xperiencecommunity.reporting.tileproperties.fixedvalues.label$}",
        ExplanationText = "{$xperiencecommunity.reporting.tileproperties.fixedvalues.explanation$}", Order = 15)]
    public IEnumerable<string> TileFixedValues { get; set; } = [];

    /// <summary>What <see cref="TileDate"/> holds for a tile that ignores the range. A drop-down can't offer an empty value, and no identifier has the bar.</summary>
    public const string AllDates = "|all";

    /// <summary>Gives the text <see cref="TileFixedValues"/> holds for a value.</summary>
    /// <param name="identifier">The filter's identifier.</param>
    /// <param name="value">The filter's value.</param>
    /// <returns>The text.</returns>
    public static string FixedValue(string identifier, string value) => $"{identifier}|{value}";

    /// <summary>Fills the fields from a stored view; fields the view's kind doesn't use keep their defaults or take its values.</summary>
    /// <param name="title">The tile's title.</param>
    /// <param name="description">The tile's description, or null for none.</param>
    /// <param name="view">The stored view, or null for a tile never configured.</param>
    /// <param name="filters">The tile's rules by the identifier of a filter its data source or widget declares.</param>
    /// <param name="schema">The data source's description, for the dates a view can follow and the unit of a target; null for a widget.</param>
    /// <returns>The model.</returns>
    public static TilePropertiesModel From(string title, string? description, TileView? view, IReadOnlyDictionary<string, TileFilterRule> filters,
        ReportSourceSchema? schema = null)
    {
        // A date the data source no longer has stays picked, so saving can't replace it without the editor choosing.
        string? date = view?.Date switch
        {
            null => schema?.TimeDimension?.Identifier,
            ReportContext.AllDates => null,
            var picked => schema?.Dates.FirstOrDefault(offered => string.Equals(offered.Identifier, picked, StringComparison.OrdinalIgnoreCase))?.Identifier ?? picked,
        };
        var model = new TilePropertiesModel
        {
            TileTitle = title,
            TileDescription = description,
            TileDate = date ?? AllDates,
            TileIgnoredFilters = [.. filters.Where(filter => filter.Value.Mode == TileFilterMode.Ignore).Select(filter => filter.Key)],
            TileFixedValues = [.. filters.SelectMany(filter => filter.Value.Values, (filter, value) => FixedValue(filter.Key, value))],
        };
        if (view?.Kind is not { } kind)
        {
            return model;
        }

        model.TileView = kind.ToString();
        model.TileMeasure = view.Measures.FirstOrDefault();
        model.TileMeasures = view.Measures;

        // The form has one choice for grouping by the date, whichever date the tile follows.
        string? Shown(string? field) => field is not null && string.Equals(field, date, StringComparison.OrdinalIgnoreCase) ? schema?.Dates[0].Identifier ?? field : field;
        var groupBy = view.GroupBy.Select(group => Shown(group)!).ToList();
        model.TileGroupBy = model.TileMapBy = groupBy.FirstOrDefault();
        model.TileGroupings = groupBy;
        model.TileSplitBy = view.SplitBy;
        model.TileArrangement = view.Arrangement.ToString();
        model.TileGrain = view.Grain.ToString();
        model.TileSortBy = Shown(view.SortBy);
        model.TileRowsSortBy = view.SortBy;
        model.TileSortDescending = view.SortDescending;
        model.TileOther = view.Other;
        model.TileCompare = view.Compare.ToString();
        decimal? target = view.Target * TargetScale(schema, model.TileMeasure);
        (model.TileMonthlyTarget, model.TileTarget) = AddsUp(schema, model.TileMeasure) ? (target, (decimal?)null) : (null, target);
        switch (kind)
        {
            case ReportViewKind.Bar or ReportViewKind.Column or ReportViewKind.Donut:
                model.TileTopGroups = view.TopN;
                break;
            case ReportViewKind.Table:
                model.TileTopRows = view.TopN;
                break;
            case ReportViewKind.Rows:
                model.TileTopDetailRows = view.TopN;
                break;
            case ReportViewKind.Number:
            case ReportViewKind.Line:
            case ReportViewKind.Map:
            default:
                break;
        }

        return model;
    }

    /// <summary>Builds the tile's filter rules.</summary>
    /// <param name="filters">The filters its data source or widget declares.</param>
    /// <returns>The rules by filter identifier, or why there can't be such rules.</returns>
    public (IReadOnlyDictionary<string, TileFilterRule> Rules, string? Problem) ToFilterRules(IReadOnlyList<ReportFilterRegistration> filters)
    {
        var rules = new Dictionary<string, TileFilterRule>();
        foreach (var filter in filters)
        {
            string start = FixedValue(filter.Identifier, string.Empty);
            var values = FilterChoices.InOrder(TileFixedValues.Where(value => value.StartsWith(start, StringComparison.OrdinalIgnoreCase)).Select(value => value[start.Length..]));
            bool isIgnored = TileIgnoredFilters.Contains(filter.Identifier, StringComparer.OrdinalIgnoreCase);
            if (isIgnored && values.Count > 0)
            {
                return (rules, ReportingText.Get("tileproperties.filterconflict", filter.DisplayName));
            }

            if (isIgnored || values.Count > 0)
            {
                rules[filter.Identifier] = new TileFilterRule(isIgnored ? TileFilterMode.Ignore : TileFilterMode.Fixed, values);
            }
        }

        return (rules, null);
    }

    /// <summary>Builds the view from the fields its kind uses.</summary>
    /// <param name="schema">The data source's description, for the dates a view can follow and the unit of a target.</param>
    /// <returns>The view, or null when the kind isn't a view's name.</returns>
    public TileView? ToView(ReportSourceSchema? schema = null)
    {
        if (!Enum.TryParse<ReportViewKind>(TileView, ignoreCase: false, out var kind) || !Enum.IsDefined(kind))
        {
            return null;
        }

        string? date = TileDate == AllDates ? null : TileDate;
        string Followed(string field) => date is not null && string.Equals(field, schema?.Dates.FirstOrDefault()?.Identifier, StringComparison.OrdinalIgnoreCase) ? date : field;

        // The data source's own date is stored as none, so its tiles follow it even when a developer renames it.
        string? followed = string.IsNullOrEmpty(TileDate) || string.Equals(date, schema?.TimeDimension?.Identifier, StringComparison.OrdinalIgnoreCase) ? null : date ?? ReportContext.AllDates;

        // The field is hidden for all dates but keeps its value.
        var compare = kind == ReportViewKind.Number && followed != ReportContext.AllDates && Enum.TryParse<ReportComparison>(TileCompare, out var comparison)
            ? comparison : ReportComparison.None;
        string? splitBy = Picked(kind, ReportSlotPart.SplitBy).FirstOrDefault();
        return new TileView
        {
            Kind = kind,
            Date = followed,
            Measures = [.. Picked(kind, ReportSlotPart.Measures)],
            GroupBy = [.. Picked(kind, ReportSlotPart.GroupBy).Select(Followed)],
            SplitBy = splitBy,

            // The field is hidden where there is nothing to arrange but keeps its value.
            Arrangement = kind is ReportViewKind.Bar or ReportViewKind.Column && splitBy is not null && AddsUp(schema, TileMeasure)
                && Enum.TryParse<ReportArrangement>(TileArrangement, out var arrangement) ? arrangement : ReportArrangement.Clustered,
            Grain = Enum.TryParse<ReportGrain>(TileGrain, out var grain) ? grain : ReportGrain.Day,
            TopN = kind switch
            {
                ReportViewKind.Bar or ReportViewKind.Column or ReportViewKind.Donut => TileTopGroups,
                ReportViewKind.Table => TileTopRows,
                ReportViewKind.Rows => TileTopDetailRows,
                ReportViewKind.Number or ReportViewKind.Line or ReportViewKind.Map or _ => new TileView().TopN,
            },
            Other = kind is ReportViewKind.Bar or ReportViewKind.Column or ReportViewKind.Donut && TileOther,
            SortBy = kind switch
            {
                ReportViewKind.Table when !string.IsNullOrEmpty(TileSortBy) => Followed(TileSortBy),
                ReportViewKind.Rows when !string.IsNullOrEmpty(TileRowsSortBy) => TileRowsSortBy,
                ReportViewKind.Table or ReportViewKind.Rows or ReportViewKind.Number or ReportViewKind.Line or ReportViewKind.Bar or ReportViewKind.Column or ReportViewKind.Donut or ReportViewKind.Map or _ => null,
            },
            SortDescending = TileSortDescending,
            Compare = compare,
            Target = compare == ReportComparison.Target ? (AddsUp(schema, TileMeasure) ? TileMonthlyTarget : TileTarget) / TargetScale(schema, TileMeasure) : null,
        };
    }

    /// <summary>
    /// Tells whether a measure's values add up. Only then can parts be stacked, and is a target per month, because only such values have a share for a
    /// part of a month.
    /// </summary>
    /// <param name="schema">The data source's description.</param>
    /// <param name="measure">The measure's identifier.</param>
    /// <returns>True for a measure that adds up; false also for an unknown one.</returns>
    public static bool AddsUp(ReportSourceSchema? schema, string? measure) => schema?.Find(measure) is { Additive: true };

    /// <summary>Gives what a stored target is multiplied by in the form: a percentage is stored as a fraction and typed as people say it.</summary>
    /// <param name="schema">The data source's description.</param>
    /// <param name="measure">The measure's identifier.</param>
    /// <returns>100 for a percentage, otherwise 1.</returns>
    private static decimal TargetScale(ReportSourceSchema? schema, string? measure) => schema?.Find(measure)?.Format?.Kind == ReportFormatKind.Percent ? 100 : 1;

    /// <summary>Gives the form field a marketer fills a slot with.</summary>
    /// <param name="slot">A slot of a view.</param>
    /// <returns>The name of a property of this model.</returns>
    public static string FieldFor(ReportViewSlot slot) => slot switch
    {
        { Part: ReportSlotPart.SplitBy } => nameof(TileSplitBy),
        { Part: ReportSlotPart.Measures, Max: 1 } => nameof(TileMeasure),
        { Part: ReportSlotPart.Measures } => nameof(TileMeasures),
        { Field: ReportSlotField.Country } => nameof(TileMapBy),
        { Max: 1 } => nameof(TileGroupBy),
        _ => nameof(TileGroupings),
    };

    /// <summary>Reads what was picked for a part of a view, from the form fields that view uses.</summary>
    /// <param name="kind">The view.</param>
    /// <param name="part">The part.</param>
    /// <returns>The identifiers; none when the view doesn't have that part or nothing was picked.</returns>
    private IEnumerable<string> Picked(ReportViewKind kind, ReportSlotPart part)
    {
        // A drop-down without a choice holds null or an empty text.
        static IEnumerable<string> One(string? choice) => string.IsNullOrEmpty(choice) ? [] : [choice];

        return ReportViewSlot.Of(kind).Where(slot => slot.Part == part).SelectMany(slot => FieldFor(slot) switch
        {
            nameof(TileMeasure) => One(TileMeasure),
            nameof(TileMeasures) => TileMeasures,
            nameof(TileGroupBy) => One(TileGroupBy),
            nameof(TileMapBy) => One(TileMapBy),
            nameof(TileGroupings) => TileGroupings,
            _ => One(TileSplitBy),
        });
    }
}
