using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting.Views;

/// <summary>Reads and checks a data source tile's view, turns it into queries, and maps the source's answers to a result shape.</summary>
internal static class ReportViews
{
    /// <summary>Most measures one view shows.</summary>
    internal const int MaxMeasures = 6;

    /// <summary>Most fields a Table view groups by.</summary>
    internal const int MaxGroupings = 2;

    /// <summary>Groups a split view keeps as their own line or part; the rest become "Other".</summary>
    internal const int SplitSeries = 5;

    /// <summary>Most groups an answer may hold when the library folds groups into "Other"; more refuses the tile.</summary>
    internal const int FoldRowLimit = 50_000;

    /// <summary>The label of the folded groups.</summary>
    internal static string OtherLabel => ReportingText.Get("results.other");

    /// <summary>The message of a view whose source found nothing to show.</summary>
    internal static string NoDataMessage => ReportingText.Get("results.nodata");

    /// <summary>The label of a group whose value is null.</summary>
    internal static string NoneLabel => ReportingText.Get("results.none");

    /// <summary>The label of a map's groups without a country, added up when the measure allows.</summary>
    internal static string NoCountryLabel => ReportingText.Get("results.nocountry");

    /// <summary>Reads and writes views: field names in any case, enums as names, unknown fields ignored, missing fields at their defaults.</summary>
    private static readonly JsonSerializerOptions serializerOptions = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    /// <summary>Reads a stored view.</summary>
    /// <param name="json">The view JSON; null or blank for a tile never configured.</param>
    /// <param name="view">The view, when read.</param>
    /// <returns>False when the JSON is missing or can't be read.</returns>
    public static bool TryRead(string? json, out TileView? view)
    {
        view = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            view = JsonSerializer.Deserialize<TileView>(json, serializerOptions);
            return view is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Writes a view as the JSON a tile stores, with enums as names.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The JSON.</returns>
    public static string Write(TileView view) => JsonSerializer.Serialize(view, serializerOptions);

    /// <summary>
    /// Gives the views a data source offers: those it has the fields for. Line also needs a date, and Rows needs detail rows.
    /// </summary>
    /// <param name="schema">The data source's description.</param>
    /// <returns>The views in the order they are declared.</returns>
    public static IReadOnlyList<ReportViewKind> Offered(ReportSourceSchema schema) =>
        [.. Enum.GetValues<ReportViewKind>().Where(kind => ReportViewSlot.Of(kind).All(slot => slot.CanBeFilled(schema))
            && (kind != ReportViewKind.Line || schema.Dates.Count > 0)
            && (kind != ReportViewKind.Rows || schema.HasRows))];

    /// <summary>Gives the name of a view, in the user's language.</summary>
    /// <param name="kind">The view.</param>
    /// <returns>For example "Donut".</returns>
    public static string NameOf(ReportViewKind kind) => ReportingText.Get(kind switch
    {
        ReportViewKind.Number => "views.number",
        ReportViewKind.Line => "views.line",
        ReportViewKind.Bar => "views.bar",
        ReportViewKind.Column => "views.column",
        ReportViewKind.Donut => "views.donut",
        ReportViewKind.Map => "views.map",
        ReportViewKind.Table => "views.table",
        ReportViewKind.Rows => "views.rows",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    });

    /// <summary>Checks a view against the description of its source.</summary>
    /// <param name="view">The view.</param>
    /// <param name="schema">The source's description.</param>
    /// <returns>A description of the first problem; null when the view can be queried.</returns>
    public static string? FindProblem(TileView view, ReportSourceSchema schema)
    {
        if (schema.ForDate(view.Date) is not { } dated)
        {
            return ReportingText.Get("viewproblems.date");
        }

        schema = dated;
        var measures = view.Measures ?? [];
        var groupBy = view.GroupBy ?? [];
        if (measures.Any(measure => schema.Find(measure) is not { Kind: ReportFieldKind.Measure }))
        {
            return ReportingText.Get("viewproblems.measure");
        }

        if (groupBy.Any(group => schema.Find(group) is null or { Kind: ReportFieldKind.Measure })
            || groupBy.Distinct(StringComparer.OrdinalIgnoreCase).Count() != groupBy.Count)
        {
            return ReportingText.Get("viewproblems.grouping");
        }

        if (!Enum.IsDefined(view.Grain))
        {
            return ReportingText.Get("viewproblems.grain");
        }

        bool filled = view.Kind is not { } kind || ReportViewSlot.Of(kind).All(slot => slot.IsFilled(view, schema));
        return view.Kind switch
        {
            ReportViewKind.Number when !filled => ReportingText.Get("viewproblems.number"),
            ReportViewKind.Number when view.Compare != ReportComparison.None && view.Date == ReportContext.AllDates => ReportingText.Get("viewproblems.comparedate"),
            ReportViewKind.Number when view.Compare == ReportComparison.Target && view.Target is not > 0 => ReportingText.Get("viewproblems.target"),
            ReportViewKind.Line when schema.TimeDimension is null => ReportingText.Get("viewproblems.linetime"),

            // A split line has one measure; without a split, each measure is a line.
            ReportViewKind.Line when view.SplitBy is not null && (measures.Count != 1 || !filled) => ReportingText.Get("viewproblems.split"),
            ReportViewKind.Line when !filled => ReportingText.Get("viewproblems.linemeasures", MaxMeasures),

            // The lines share one axis, which shows every value in one format.
            ReportViewKind.Line when measures.Select(measure => schema.Find(measure)!.Format).Distinct().Count() > 1 => ReportingText.Get("viewproblems.lineformats"),

            // The parts of a bar are groups of another field than the bars.
            ReportViewKind.Bar or ReportViewKind.Column when view.SplitBy is { } split
                && (schema.Find(split) is not { Kind: ReportFieldKind.Dimension } || groupBy.Contains(split, StringComparer.OrdinalIgnoreCase)) => ReportingText.Get("viewproblems.barsplit"),
            ReportViewKind.Bar or ReportViewKind.Column when !Enum.IsDefined(view.Arrangement) => ReportingText.Get("viewproblems.arrangement"),
            ReportViewKind.Bar or ReportViewKind.Column when view.SplitBy is not null && view.Arrangement != ReportArrangement.Clustered
                && measures.Any(measure => !schema.Find(measure)!.Additive) => ReportingText.Get("viewproblems.stacked"),
            ReportViewKind.Bar or ReportViewKind.Column or ReportViewKind.Donut when !filled => ReportingText.Get("viewproblems.bar"),

            // "Other" takes a row of its own, and a breakdown holds at most 50. Bars and columns by a date have no top N.
            ReportViewKind.Bar or ReportViewKind.Column or ReportViewKind.Donut when ShowsPeriods(view, schema) => null,
            ReportViewKind.Bar or ReportViewKind.Column or ReportViewKind.Donut when view.TopN < 5 || view.TopN + (view.Other ? 1 : 0) > BreakdownResult.MaxRows =>
                ReportingText.Get("viewproblems.bargroups", BreakdownResult.MaxRows),
            ReportViewKind.Map when !filled => ReportingText.Get("viewproblems.map"),
            ReportViewKind.Table when !filled => ReportingText.Get("viewproblems.table", MaxMeasures),
            ReportViewKind.Table when view.SortBy is not null && !groupBy.Concat(measures).Contains(view.SortBy, StringComparer.OrdinalIgnoreCase) =>
                ReportingText.Get("viewproblems.tablesort"),
            ReportViewKind.Table or ReportViewKind.Rows when view.TopN is < 1 or > TableResult.MaxRows => ReportingText.Get("viewproblems.tablerows", TableResult.MaxRows),
            ReportViewKind.Rows when !schema.HasRows => ReportingText.Get("viewproblems.rows"),
            null => ReportingText.Get("viewproblems.kind"),
            _ => null,
        };
    }

    /// <summary>Tells whether a view shows a bar or column for every period of the range in date order, which leaves out top N and "Other".</summary>
    /// <param name="view">The view.</param>
    /// <param name="schema">The source's description, for the date the view follows.</param>
    /// <returns>True for a Bar or Column view grouped by the date.</returns>
    private static bool ShowsPeriods(TileView view, ReportSourceSchema schema) =>
        view.Kind is ReportViewKind.Bar or ReportViewKind.Column && schema.Find(view.GroupBy[0]) is { Kind: ReportFieldKind.Time };

    /// <summary>Runs a checked view: queries the source (twice for a Number compared with another period), checks each answer, and maps it to the view's result shape.</summary>
    /// <param name="source">The data source.</param>
    /// <param name="schema">Its description.</param>
    /// <param name="view">A view <see cref="FindProblem"/> accepted.</param>
    /// <param name="settings">The tile's settings, or null for the defaults.</param>
    /// <param name="context">The range, filters and contact model.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <param name="maxRows">The most rows of a Table or Rows view; null for as many as the view shows.</param>
    /// <returns>The result, not yet checked against its shape's limits.</returns>
    /// <exception cref="InvalidOperationException">When the source answers other than asked, or with too many groups to fold.</exception>
    public static async Task<ReportResult> Run(ReportDataSource source, ReportSourceSchema schema, TileView view, object? settings, ReportContext context,
        CancellationToken cancellationToken, int? maxRows = null)
    {
        schema = schema.ForDate(view.Date)!;
        context = context.For(view.Date);
        var measures = view.Measures.Select(measure => schema.Find(measure)!).ToList();
        var groups = view.GroupBy.Select(group => schema.Find(group)!).ToList();

        // Every identifier sent to the source is its own, in the case it declared.
        Task<ReportRows> Ask(ReportQuery query) => AskChecked(source, settings, query, cancellationToken);
        ReportQuery Aggregate(ReportContext at, IEnumerable<ReportField> by, IEnumerable<ReportField> values, ReportSort? sort, int limit) => new(
            at, ReportQueryKind.Aggregate, [.. by.Select(field => new ReportGrouping(field.Identifier, field.Kind == ReportFieldKind.Time ? view.Grain : null))],
            [.. values.Select(field => field.Identifier)], [], sort, limit);

        // At most a row per day, also from a source that answers by day whatever the grain.
        Task<ReportRows> AskByPeriod() => Ask(Aggregate(context, [schema.TimeDimension!], measures, new ReportSort(schema.TimeDimension!.Identifier, false),
            context.To.DayNumber - context.From.DayNumber + 1));

        switch (view.Kind)
        {
            case ReportViewKind.Number:
                if (Single(await Ask(Aggregate(context, [], measures, null, 1)), measures[0]) is not { } value)
                {
                    return NoData(schema);
                }

                async Task<decimal?> Over(ReportContext period) => Single(await Ask(Aggregate(period, [], measures, null, 1)), measures[0]);
                decimal? comparedWith = view.Compare switch
                {
                    ReportComparison.PreviousPeriod => await Over(context.ForPreviousPeriod()),
                    ReportComparison.LastYear => await Over(context.ForLastYear()),

                    // A target is per month only for what adds up over time: half a month has half the orders, not half the average order.
                    ReportComparison.Target => measures[0].Additive ? context.ShareOfMonthly(view.Target!.Value) : view.Target,
                    ReportComparison.None or _ => null,
                };
                return new KpiResult(value, comparedWith, measures[0].Format!)
                {
                    Comparison = view.Compare,
                    LowerIsBetter = measures[0].LowerIsBetter,
                    RecordsKey = RecordsKeys.Everything,
                };

            case ReportViewKind.Line when view.SplitBy is not null:
                // A linked dimension also returns its filter value, right after it.
                var splitBy = schema.Find(view.SplitBy)!;
                var split = await Ask(Aggregate(context, [schema.TimeDimension!, .. WithLink(splitBy)], measures, null, FoldRowLimit + 1));
                if (split.Rows.Count == 0)
                {
                    return NoData(schema);
                }

                // Averages and unique counts of single days don't add up to the range's, so the source gives the range's value per group.
                var ranking = measures[0].Additive ? null
                    : await Ask(Aggregate(context, WithLink(splitBy), measures, new ReportSort(measures[0].Identifier, true), SplitSeries));
                return SplitLine(split, ranking, splitBy, measures[0], view.Grain, context);

            case ReportViewKind.Line:
                var lines = await AskByPeriod();
                var perMeasure = measures.Select((measure, index) =>
                    new ReportSeries(measure.DisplayName, Points(lines.Rows.Select(row => (row[0], row[index + 1])), measure, view.Grain, context)) { RecordsKey = RecordsKeys.Everything });
                return lines.Rows.Count == 0 ? NoData(schema) : new SeriesResult([.. perMeasure], measures[0].Format!) { Grain = view.Grain };

            case ReportViewKind.Bar or ReportViewKind.Column when ShowsPeriods(view, schema) && ReportGrains.Count(context.From, context.To, view.Grain) is > BreakdownResult.MaxRows and var periods:
                return new EmptyReportResult(ReportingText.Get("results.toolong", periods, BreakdownResult.MaxRows), hint: ReportingText.Get("results.toolong.hint"))
                {
                    HasData = true,
                };

            case ReportViewKind.Bar or ReportViewKind.Column when view.SplitBy is not null:
                var part = schema.Find(view.SplitBy)!;
                var cells = await Ask(Aggregate(context, [.. WithLink(groups[0]), .. WithLink(part)], measures, null, FoldRowLimit + 1));

                // Averages and unique counts of the cells don't add up, so the source gives the value over the range for each part and each bar.
                Task<ReportRows> Largest(ReportField field, int most) => Ask(Aggregate(context, WithLink(field), measures, new ReportSort(measures[0].Identifier, true), most));
                bool ranks = !measures[0].Additive && cells.Rows.Count > 0;
                var grouped = Grouped(cells, ranks ? await Largest(part, SplitSeries) : null, ranks && !ShowsPeriods(view, schema) ? await Largest(groups[0], view.TopN) : null,
                    groups[0], part, measures[0], view, context);
                return grouped.Parts.Count == 0 ? NoData(schema)
                    : grouped.LacksShares ? new EmptyReportResult(ReportingText.Get("results.noshares"), hint: ReportingText.Get("results.noshares.hint")) { HasData = true }
                    : grouped;

            case ReportViewKind.Bar or ReportViewKind.Column when ShowsPeriods(view, schema):
                var byPeriod = await AskByPeriod();
                var bucketed = byPeriod.Rows.Count == 0 ? [] : Points(byPeriod.Rows.Select(row => (row[0], row[1])), measures[0], view.Grain, context);
                var perPeriod = bucketed.Select(point => new ReportBreakdownRow(Label(groups[0], point.Day, view.Grain), point.Value)
                {
                    Day = point.Day,
                    RecordsKey = RecordsKeys.Of(groups, [point.Day]),
                });
                return bucketed.Count == 0 ? NoData(schema) : new BreakdownResult([.. perPeriod], measures[0].Format!, DisplayOf(view)) { Grain = view.Grain };

            case ReportViewKind.Bar or ReportViewKind.Column or ReportViewKind.Donut:
                // Folding needs every group; without it the source cuts at top N itself.
                bool fold = view.Other && measures[0].Additive;
                var bars = await Ask(Aggregate(context, WithLink(groups[0]), measures, new ReportSort(measures[0].Identifier, true), fold ? FoldRowLimit + 1 : view.TopN));
                var breakdown = Breakdown(bars, groups[0], measures[0], view, fold);
                if (breakdown.Count == 0)
                {
                    return NoData(schema);
                }

                if (view.Kind != ReportViewKind.Donut)
                {
                    return new BreakdownResult(breakdown, measures[0].Format!, DisplayOf(view)) { Filter = groups[0].Filter };
                }

                // Averages and unique counts of groups don't add up to a whole. A full top N may have cut groups, which the total still counts.
                decimal? total = !measures[0].Additive ? null
                    : fold || bars.Rows.Count < view.TopN ? breakdown.Sum(row => row.Value)
                    : Single(await Ask(Aggregate(context, [], measures, null, 1)), measures[0]);
                return new BreakdownResult(breakdown, measures[0].Format!, BreakdownDisplay.Donut) { Filter = groups[0].Filter, Total = total, Grain = view.Grain };

            case ReportViewKind.Map:
                // Every country, so no top N; the country code comes after the group and its filter value.
                var countries = await Ask(Aggregate(context, MapFields(groups[0]), measures,
                    new ReportSort(measures[0].Identifier, true), BreakdownResult.MaxMapRows + 1));
                if (countries.Rows.Count > BreakdownResult.MaxMapRows)
                {
                    throw new InvalidOperationException($"The data source has more than {BreakdownResult.MaxMapRows} groups to show on a map.");
                }

                var map = MapRows(countries, groups[0], measures[0], view.Grain);
                return map.Count == 0 ? NoData(schema) : new BreakdownResult(map, measures[0].Format!, BreakdownDisplay.Map) { Filter = groups[0].Filter };

            case ReportViewKind.Table:
                var sortBy = view.SortBy is null ? measures[0] : schema.Find(view.SortBy)!;
                var table = await Ask(Aggregate(context, groups, measures, new ReportSort(sortBy.Identifier, view.SortDescending), maxRows ?? view.TopN));
                return table.Rows.Count == 0 ? NoData(schema) : new TableResult(
                    [.. groups.Select(group => new ReportTableColumn(group.DisplayName, ReportFormat.Text)),
                        .. measures.Select(measure => new ReportTableColumn(measure.DisplayName, measure.Format!))],
                    [.. table.Rows.Select(row => (IReadOnlyList<object?>)[.. groups.Select((group, index) => group.Kind == ReportFieldKind.Time && row[index] is { } date ? ReportGrains.BucketStart(Day(date), view.Grain) : (object?)Label(group, row[index], view.Grain)),
                        .. measures.Select((measure, index) => (object?)Measured(row[groups.Count + index], measure))])]);

            case ReportViewKind.Rows:
            default:
                var columns = await schema.ReadRowColumns(source, settings, cancellationToken);

                // Row columns can change with the settings (a form's fields); a sort column that no longer exists leaves the rows unsorted.
                var sortColumn = columns.FirstOrDefault(column => string.Equals(column.Identifier, view.SortBy, StringComparison.OrdinalIgnoreCase));
                return RowsTable(schema, columns, await Ask(new ReportQuery(context, ReportQueryKind.Rows, [], [], [.. columns.Select(column => column.Identifier)],
                    sortColumn is null ? null : new ReportSort(sortColumn.Identifier, view.SortDescending), maxRows ?? view.TopN)));
        }
    }

    /// <summary>Reads the records behind a number, bar, slice, country or line of a checked view, newest first.</summary>
    /// <param name="source">The data source, which has detail rows.</param>
    /// <param name="schema">Its description.</param>
    /// <param name="view">A view <see cref="FindProblem"/> accepted.</param>
    /// <param name="recordsKey">The key of what the user selected, from the client.</param>
    /// <param name="settings">The tile's settings, or null for the defaults.</param>
    /// <param name="context">The filters, contact model and range; for a point of a line, only the point's period.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>
    /// Up to one row more than a table shows, to tell that there are others, and what counts how many there are; null when the view has nothing with this key.
    /// </returns>
    /// <exception cref="InvalidOperationException">When the source answers other than asked.</exception>
    public static async Task<ListedRecords?> Records(ReportDataSource source, ReportSourceSchema schema, TileView view, string recordsKey, object? settings,
        ReportContext context, CancellationToken cancellationToken)
    {
        schema = schema.ForDate(view.Date)!;
        context = context.For(view.Date);
        var fields = view.Kind switch
        {
            ReportViewKind.Number => [],
            ReportViewKind.Line => view.SplitBy is null ? [] : WithLink(schema.Find(view.SplitBy)!),
            ReportViewKind.Bar or ReportViewKind.Column when view.SplitBy is not null => [.. WithLink(schema.Find(view.GroupBy[0])!), .. WithLink(schema.Find(view.SplitBy)!)],
            ReportViewKind.Bar or ReportViewKind.Column or ReportViewKind.Donut => WithLink(schema.Find(view.GroupBy[0])!),
            ReportViewKind.Map => MapFields(schema.Find(view.GroupBy[0])!),
            ReportViewKind.Table or ReportViewKind.Rows or null or _ => null,
        };
        if (fields is null || RecordsKeys.Read(recordsKey) is not { } selected)
        {
            return null;
        }

        var known = fields.ToDictionary(field => field.Identifier, StringComparer.Ordinal);
        var selection = new List<ReportSelectedValue>();
        foreach (var (identifier, value) in selected)
        {
            if (!known.TryGetValue(identifier, out var field))
            {
                return null;
            }

            if (field.Kind != ReportFieldKind.Time)
            {
                selection.Add(new(identifier, value));
                continue;
            }

            // A bar can stand for a day, week or month, which can start before the range.
            if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start)
                || start > context.To || ReportGrains.BucketEnd(start, view.Grain) < context.From)
            {
                return null;
            }

            context = context.ForPart(start, ReportGrains.BucketEnd(start, view.Grain));
        }

        var columns = await schema.ReadRowColumns(source, settings, cancellationToken);
        var query = new ReportQuery(context, ReportQueryKind.Rows, [], [], [.. columns.Select(column => column.Identifier)], null, TableResult.MaxRows + 1)
        {
            Selection = selection,
            IsForRecords = true,
        };
        var rows = await AskChecked(source, settings, query, cancellationToken);
        return new ListedRecords(RowsTable(schema, columns, rows), async () =>
        {
            // The list is cut off after its last row, so only a shorter one tells how many the person may see.
            int visible = rows.Rows.Count <= TableResult.MaxRows ? rows.Rows.Count : await Count(isForEveryone: false);
            return new RecordsCount(visible, Math.Max(0, await Count(isForEveryone: true) - visible));
        });

        async Task<int> Count(bool isForEveryone) => Convert.ToInt32((await AskChecked(source, settings,
            new ReportQuery(context, ReportQueryKind.Rows, [], [], [], null, 1) { Selection = selection, IsForRecords = true, IsCount = true, IsForEveryone = isForEveryone },
            cancellationToken)).Rows[0][0], CultureInfo.InvariantCulture);
    }

    /// <summary>Gives the chart of a Bar or Column view.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The chart.</returns>
    private static BreakdownDisplay DisplayOf(TileView view) => view.Kind == ReportViewKind.Column ? BreakdownDisplay.Column : BreakdownDisplay.Bar;

    /// <summary>Gives a grouping and, for a dimension linked to a filter, the hidden grouping of its filter values right after it.</summary>
    /// <param name="field">The field grouped by.</param>
    /// <returns>One or two fields.</returns>
    private static IEnumerable<ReportField> WithLink(ReportField field) => field.Link() is { } link ? [field, link] : [field];

    /// <summary>Gives what a map groups by: the dimension, its filter value when it is linked to a filter, and the country code.</summary>
    /// <param name="field">The dimension that holds countries.</param>
    /// <returns>The fields, the country code last.</returns>
    private static IEnumerable<ReportField> MapFields(ReportField field) => [.. WithLink(field), field.Country()!];

    /// <summary>The filter value that stands for rows without a value, in a filter that a dimension offers.</summary>
    internal const string NoValue = "";

    /// <summary>Lists the values of a dimension that offers a filter, as the filter's choices.</summary>
    /// <param name="source">The data source.</param>
    /// <param name="schema">Its description.</param>
    /// <param name="field">The dimension.</param>
    /// <param name="settings">The settings of the tile whose data counts; null for the defaults.</param>
    /// <param name="context">The dates and the values the person is limited to.</param>
    /// <param name="limit">The most values.</param>
    /// <param name="cancellationToken">Canceled when the request ends or takes too long.</param>
    /// <returns>The choices, by the first measure from the largest down; a value can come more than once, with other labels.</returns>
    /// <exception cref="InvalidOperationException">When the source answers other than asked.</exception>
    public static async Task<IReadOnlyList<ReportFilterOption>> FilterOptions(ReportDataSource source, ReportSourceSchema schema, ReportField field, object? settings,
        ReportContext context, int limit, CancellationToken cancellationToken)
    {
        string measure = schema.Fields.First(candidate => candidate.Kind == ReportFieldKind.Measure).Identifier;
        var answer = await AskChecked(source, settings, new ReportQuery(context, ReportQueryKind.Aggregate, [.. WithLink(field).Select(group => new ReportGrouping(group.Identifier, null))],
            [measure], [], new ReportSort(measure, true), limit), cancellationToken);
        return [.. answer.Rows.Select(row => FilterValue(row[1]) is { Length: > 0 } value
            ? new ReportFilterOption(value, Label(field, row[0], ReportGrain.Day))
            : new ReportFilterOption(NoValue, NoneLabel))];
    }

    /// <summary>Reads a group's filter value as the filter takes it.</summary>
    /// <param name="value">The raw value; null for none.</param>
    /// <returns>The value as invariant text, or null.</returns>
    internal static string? FilterValue(object? value) => value is null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);

    /// <summary>Shows detail rows as a table.</summary>
    /// <param name="schema">The source's description.</param>
    /// <param name="columns">The columns.</param>
    /// <param name="rows">The answer, in the same columns.</param>
    /// <returns>The table; an empty result when there are no rows.</returns>
    private static ReportResult RowsTable(ReportSourceSchema schema, IReadOnlyList<ReportColumn> columns, ReportRows rows)
    {
        if (rows.Rows.Count == 0)
        {
            return NoData(schema);
        }

        // SQL Server gives a date without a time as midnight. Such a day must not move with the user's time zone.
        bool[] onlyDays = [.. columns.Select((_, index) => rows.Rows.All(row => row[index] is not DateTime time || time.TimeOfDay == TimeSpan.Zero))];
        static object? Cell(ReportColumn column, object? value, bool onlyDay) => value switch
        {
            null => null,
            _ when column.Format.Kind != ReportFormatKind.Text => Number(value),
            _ when column.Labels is { } labels => labels(value),

            // Xperience uses the year 1 for a date that was never set.
            DateTime { Year: 1 } => null,
            DateTime time when onlyDay => DateOnly.FromDateTime(time),
            DateTime or DateTimeOffset or DateOnly => value,
            _ => Text(value),
        };

        return new TableResult(
            [.. columns.Select(column => new ReportTableColumn(ReportingText.Resolve(column.DisplayName), column.Format))],
            [.. rows.Rows.Select(row => (IReadOnlyList<object?>)[.. columns.Select((column, index) => Cell(column, row[index], onlyDays[index]))])])
        {
            AddedColumns = schema.RowColumns.Count,
        };
    }

    /// <summary>The result of a view whose source found no rows in the range and filters; a Number view of a count or a sum shows 0 instead.</summary>
    /// <param name="schema">The source's description.</param>
    /// <returns>An empty result; its message names the range only when the source follows it.</returns>
    private static ReportResult NoData(ReportSourceSchema schema) =>
        schema.TimeDimension is null
            ? new EmptyReportResult(ReportingText.Get("results.nodata.always"), hint: schema.EmptyHint)
            : new EmptyReportResult(NoDataMessage, dependsOnRange: true, schema.EmptyHint);

    /// <summary>Runs a query and refuses an answer other than the one asked for.</summary>
    /// <param name="source">The data source.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="query">The query.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The answer: the query's result columns in order, one value per column, at most the query's limit of rows.</returns>
    /// <exception cref="InvalidOperationException">When the answer differs from the request.</exception>
    private static async Task<ReportRows> AskChecked(ReportDataSource source, object? settings, ReportQuery query, CancellationToken cancellationToken)
    {
        var answer = await source.QueryWithSettings(query, settings, cancellationToken);
        var expected = query.ResultColumns;
        if (answer?.Columns is null || answer.Rows is null || !answer.Columns.SequenceEqual(expected, StringComparer.Ordinal)
            || answer.Rows.Count > query.Limit || answer.Rows.Any(row => row is null || row.Count != expected.Count))
        {
            throw new InvalidOperationException("The data source answered with columns or rows other than those requested.");
        }

        return answer;
    }

    /// <summary>Reads the one value of an ungrouped, single-measure answer.</summary>
    /// <param name="answer">The answer.</param>
    /// <param name="measure">The measure.</param>
    /// <returns>The value; 0 when the source found nothing, null for an average of nothing.</returns>
    private static decimal? Single(ReportRows answer, ReportField measure) => answer.Rows.Count == 0 ? 0 : Measured(answer.Rows[0][0], measure);

    /// <summary>Folds a Line view split by a dimension: the 5 groups with the largest values over the range get a series each, the rest one "Other" series.</summary>
    /// <param name="answer">Rows of time bucket, group value and measure value.</param>
    /// <param name="ranking">The largest groups with their value over the whole range; null for an additive measure, whose values are added up.</param>
    /// <param name="split">The dimension split by.</param>
    /// <param name="measure">The measure; non-additive measures get no "Other".</param>
    /// <param name="grain">The time buckets.</param>
    /// <param name="context">The range.</param>
    /// <returns>Up to 6 series.</returns>
    /// <exception cref="InvalidOperationException">When the answer has more rows than can be folded.</exception>
    private static SeriesResult SplitLine(ReportRows answer, ReportRows? ranking, ReportField split, ReportField measure, ReportGrain grain, ReportContext context)
    {
        RefuseOverFoldLimit(answer);

        // A linked split has its filter value after the group, so the measure moves one column right.
        bool linked = split.Link() is not null;
        var (labels, top) = Largest(answer, ranking, split, measure, grain, column: 1, SplitSeries);
        var fields = WithLink(split).ToList();
        var rows = answer.Rows.Select(row => (Day: row[0], Group: labels(row), Link: linked ? FilterValue(row[2]) : null, Records: RecordsKeys.Of(fields, row.Skip(1)),
            Value: row[linked ? 3 : 2])).ToList();

        var series = top.Select(group =>
        {
            var own = rows.Where(row => row.Group == group).ToList();
            return new ReportSeries(group, Points(own.Select(row => (row.Day, row.Value)), measure, grain, context), Shared(own.Select(row => row.Link)))
            {
                RecordsKey = Shared(own.Select(row => row.Records)),
            };
        }).ToList();

        var rest = rows.Where(row => !top.Contains(row.Group)).ToList();
        if (measure.Additive && rest.Count > 0)
        {
            series.Add(new ReportSeries(OtherLabel, Points(rest.Select(row => (row.Day, row.Value)), measure, grain, context)) { IsOther = true });
        }

        return new SeriesResult(series, measure.Format!) { Filter = split.Filter, Grain = grain };
    }

    /// <summary>Finds the largest groups of a field that isn't the only one an answer is grouped by.</summary>
    /// <param name="answer">The rows, with the measure in the last column.</param>
    /// <param name="ranking">The largest groups with their value over the whole range; null for an additive measure, whose values are added up.</param>
    /// <param name="field">The field.</param>
    /// <param name="measure">The measure.</param>
    /// <param name="grain">The time grain, for time labels.</param>
    /// <param name="column">The column of the field's value; the filter value of a linked field is in the next one.</param>
    /// <param name="most">The most groups to give.</param>
    /// <returns>What gives a row's label, and the labels of the largest groups, largest first.</returns>
    private static (Func<IReadOnlyList<object?>, string> Labels, List<string> Top) Largest(ReportRows answer, ReportRows? ranking, ReportField field, ReportField measure,
        ReportGrain grain, int column, int most)
    {
        bool linked = field.Link() is not null;
        var labels = LinkedLabels(answer, field, grain, column, linked);

        // Ranked by the value over the whole range, not by any single day or bar; a group missing from the ranking comes last.
        (string Label, string? Link) Key(IReadOnlyList<object?> row, int at) => (Label(field, row[at], grain), linked ? FilterValue(row[at + 1]) : null);
        var ranked = ranking?.Rows.GroupBy(row => Key(row, 0)).ToDictionary(group => group.Key, group => group.Max(row => Measured(row[^1], measure)));
        var top = answer.Rows.GroupBy(labels).Select(group => (Group: group.Key,
                Total: ranked is null ? group.Sum(row => Number(row[^1])) : ranked.GetValueOrDefault(Key(group.First(), column))))
            .OrderByDescending(group => group.Total).ThenBy(group => group.Group, StringComparer.Ordinal)
            .Take(most).Select(group => group.Group).ToList();
        return (labels, top);
    }

    /// <summary>
    /// Maps a split Bar or Column view: every period in date order, or the top N groups by their total with an optional "Other"; and in each the 5 largest
    /// parts over the range with the rest as "Other", for a measure that adds up.
    /// </summary>
    /// <param name="answer">Rows of group, its filter value when linked, part, its filter value when linked, and measure value.</param>
    /// <param name="partRanking">The largest parts over the whole range; null for an additive measure.</param>
    /// <param name="groupRanking">The largest groups over the whole range; null for an additive measure and for periods.</param>
    /// <param name="group">The field the bars stand for.</param>
    /// <param name="split">The dimension split by.</param>
    /// <param name="measure">The measure.</param>
    /// <param name="view">The view, for top N, "Other", the grain and the arrangement.</param>
    /// <param name="context">The range.</param>
    /// <returns>The result; without categories when no group has a value.</returns>
    /// <exception cref="InvalidOperationException">When the answer has more rows than can be folded.</exception>
    private static GroupedResult Grouped(ReportRows answer, ReportRows? partRanking, ReportRows? groupRanking, ReportField group, ReportField split, ReportField measure,
        TileView view, ReportContext context)
    {
        RefuseOverFoldLimit(answer);
        bool byDate = group.Kind == ReportFieldKind.Time;
        bool groupLinked = group.Link() is not null;
        int splitColumn = groupLinked ? 2 : 1;
        var fields = WithLink(group).Concat(WithLink(split)).ToList();
        var (partOf, topParts) = Largest(answer, partRanking, split, measure, view.Grain, splitColumn, SplitSeries);
        var (groupOf, topGroups) = Largest(answer, groupRanking, group, measure, view.Grain, 0, byDate ? int.MaxValue : view.TopN);

        // The key of a cell's group or part is its label; null for those that become "Other".
        var rows = answer.Rows.Where(row => Measured(row[^1], measure) is not null).Select(row =>
        {
            DateOnly? day = byDate ? ReportGrains.BucketStart(Day(row[0]), view.Grain) : null;
            var (groupLabel, partLabel) = (groupOf(row), partOf(row));
            return (Day: day, Group: topGroups.Contains(groupLabel) ? groupLabel : null, Part: topParts.Contains(partLabel) ? partLabel : null, Value: Number(row[^1]),
                GroupLink: groupLinked ? FilterValue(row[1]) : null, PartLink: split.Link() is null ? null : FilterValue(row[splitColumn + 1]),
                Records: RecordsKeys.Of(fields, day is { } start ? [start, .. row.Skip(1)] : row));
        }).Where(row => measure.Additive || row.Part is not null).ToList();

        // Every period of the range for what is 0 when empty; otherwise those with a value.
        var categories = byDate
            ? Points(rows.Select(row => ((object?)row.Day, (object?)row.Value)), measure, view.Grain, context)
                .Select(point => (Key: (string?)Label(group, point.Day, view.Grain), Category: new ReportCategory(Label(group, point.Day, view.Grain)) { Day = point.Day })).ToList()
            : topGroups.Select(label => (Key: (string?)label, Own: rows.Where(row => row.Group == label).ToList())).Where(item => item.Own.Count > 0)
                .Select(item => (item.Key, Category: new ReportCategory(item.Key!, Shared(item.Own.Select(row => row.GroupLink))))).ToList();
        if (!byDate && view.Other && measure.Additive && rows.Any(row => row.Group is null))
        {
            categories.Add((null, new ReportCategory(OtherLabel) { IsOther = true }));
        }

        var cells = rows.ToLookup(row => (row.Group, row.Part));
        ReportPart PartOf(string? key)
        {
            var own = categories.Select(category => cells[(category.Key, key)].ToList()).ToList();
            return new ReportPart(key ?? OtherLabel, [.. own.Select(cell => cell.Count > 0 ? cell.Sum(row => row.Value) : byDate && measure.ZeroWhenEmpty ? 0 : (decimal?)null)],
                key is null ? null : Shared(rows.Where(row => row.Part == key).Select(row => row.PartLink)))
            {
                IsOther = key is null,
                RecordsKeys = [.. own.Select((cell, index) => key is null || categories[index].Key is null ? null : Shared(cell.Select(row => row.Records)))],
            };
        }

        // A part that only stands in groups past top N would be a color in the legend that the chart doesn't have.
        var parts = topParts.Append(null).Where(key => categories.Any(category => cells[(category.Key, key)].Any())).Select(PartOf);
        return new GroupedResult([.. categories.Select(category => category.Category)], [.. parts], measure.Format!, view.Arrangement, DisplayOf(view))
        {
            Grain = view.Grain,
            Filter = group.Filter,
            PartFilter = split.Filter,
        };
    }

    /// <summary>
    /// Labels the groups of an answer. A linked dimension is grouped by its label and its filter value, so two groups can share a label, such as
    /// two forms with the same name; those get their filter value added, as in "Contact Us (ContactUs2)", to stay apart on the chart.
    /// </summary>
    /// <param name="answer">The answer; for a linked dimension the filter value is the column after the label.</param>
    /// <param name="field">The dimension.</param>
    /// <param name="grain">The time grain, for time labels.</param>
    /// <param name="labelColumn">The column of the label.</param>
    /// <param name="linked">Whether the answer has the filter values.</param>
    /// <returns>Gives a row's label.</returns>
    private static Func<IReadOnlyList<object?>, string> LinkedLabels(ReportRows answer, ReportField field, ReportGrain grain, int labelColumn, bool linked)
    {
        if (!linked)
        {
            return row => Label(field, row[labelColumn], grain);
        }

        var shared = answer.Rows.GroupBy(row => Label(field, row[labelColumn], grain))
            .Where(group => group.Select(row => FilterValue(row[labelColumn + 1])).Distinct(StringComparer.Ordinal).Skip(1).Any())
            .Select(group => group.Key).ToHashSet(StringComparer.Ordinal);
        return row =>
        {
            string label = Label(field, row[labelColumn], grain);
            return shared.Contains(label) && FilterValue(row[labelColumn + 1]) is { } value ? $"{label} ({value})" : label;
        };
    }

    /// <summary>Gives the filter value or records key of a series or row, which has one only when everything it adds up shares it.</summary>
    /// <param name="values">The values of what it adds up.</param>
    /// <returns>The one value, or null when there is none or more than one.</returns>
    private static string? Shared(IEnumerable<string?> values)
    {
        var distinct = values.Distinct(StringComparer.Ordinal).Take(2).ToList();
        return distinct is [{ } only] ? only : null;
    }

    /// <summary>Keeps the top N groups by value, largest first, and folds the rest into "Other" when asked and something was cut.</summary>
    /// <param name="answer">Rows of group value and measure value.</param>
    /// <param name="group">The field grouped by.</param>
    /// <param name="measure">The measure; a group without a value of it is left out.</param>
    /// <param name="view">The view, for top N and the grain.</param>
    /// <param name="fold">Whether groups past top N become "Other".</param>
    /// <returns>The breakdown rows.</returns>
    /// <exception cref="InvalidOperationException">When a folding answer has more rows than can be folded.</exception>
    private static List<ReportBreakdownRow> Breakdown(ReportRows answer, ReportField group, ReportField measure, TileView view, bool fold)
    {
        if (fold)
        {
            RefuseOverFoldLimit(answer);
        }

        // A linked group has its filter value after it, so the measure moves one column right.
        bool linked = group.Link() is not null;
        int value = linked ? 2 : 1;
        var labels = LinkedLabels(answer, group, view.Grain, labelColumn: 0, linked);
        var fields = WithLink(group).ToList();
        DateOnly? Period(IReadOnlyList<object?> row) => group.Kind == ReportFieldKind.Time && row[0] is { } date ? ReportGrains.BucketStart(Day(date), view.Grain) : null;
        var ranked = answer.Rows.Where(row => Measured(row[value], measure) is not null)
            .Select(row => new ReportBreakdownRow(labels(row), Number(row[value]), linked ? FilterValue(row[1]) : null)
            {
                Day = Period(row),
                RecordsKey = RecordsKeys.Of(fields, Period(row) is { } start ? [start] : row),
            })
            .OrderByDescending(row => row.Value).ToList();
        var kept = ranked.Take(view.TopN).ToList();
        if (fold && ranked.Count > view.TopN)
        {
            kept.Add(new ReportBreakdownRow(OtherLabel, ranked.Skip(view.TopN).Sum(row => row.Value)) { IsOther = true });
        }

        return kept;
    }

    /// <summary>
    /// Maps the groups of a Map view: those with a country code, largest first, then those without one. A measure that adds up turns the
    /// groups without a country into one "No country" row; any other keeps them apart, because adding unique counts counts people twice.
    /// </summary>
    /// <param name="answer">Rows of group, filter value when linked, country code and measure value.</param>
    /// <param name="group">The dimension that holds countries.</param>
    /// <param name="measure">The measure; a group without a value of it is left out.</param>
    /// <param name="grain">The time grain, for labels.</param>
    /// <returns>The map's rows.</returns>
    private static List<ReportBreakdownRow> MapRows(ReportRows answer, ReportField group, ReportField measure, ReportGrain grain)
    {
        bool linked = group.Link() is not null;
        int code = linked ? 2 : 1;
        var labels = LinkedLabels(answer, group, grain, labelColumn: 0, linked);
        var fields = MapFields(group).ToList();
        var counted = answer.Rows.Where(row => Measured(row[^1], measure) is not null).ToList();
        var rows = counted
            .Select(row => new ReportBreakdownRow(labels(row), Number(row[^1]), linked ? FilterValue(row[1]) : null, CountryCode(row[code])) { RecordsKey = RecordsKeys.Of(fields, row) })
            .OrderByDescending(row => row.Value).ToList();
        var unplaced = rows.Where(row => row.CountryCode is null).ToList();
        if (measure.Additive && unplaced.Count > 0)
        {
            // Groups without any code are found together by the missing code. A code that isn't one can't be told apart in a query from the codes that are.
            string? records = counted.Where(row => CountryCode(row[code]) is null).All(row => row[code] is null) ? RecordsKeys.Of([group.Country()!], [null])
                : Shared(unplaced.Select(row => row.RecordsKey));
            unplaced = [new ReportBreakdownRow(NoCountryLabel, unplaced.Sum(row => row.Value)) { RecordsKey = records }];
        }

        return [.. rows.Where(row => row.CountryCode is not null), .. unplaced];
    }

    /// <summary>Reads a group's country code as maps name countries.</summary>
    /// <param name="value">The raw value.</param>
    /// <returns>The code in capitals; null when it isn't two letters A to Z.</returns>
    private static string? CountryCode(object? value) =>
        Text(value)?.Trim().ToUpperInvariant() is { } code && BreakdownResult.IsCountryCode(code) ? code : null;

    /// <summary>Refuses an answer cut at the fold limit, whose "Other" would be wrong.</summary>
    /// <param name="answer">The answer of a query limited to one row past <see cref="FoldRowLimit"/>.</param>
    /// <exception cref="InvalidOperationException">When the answer has more than <see cref="FoldRowLimit"/> rows.</exception>
    private static void RefuseOverFoldLimit(ReportRows answer)
    {
        if (answer.Rows.Count > FoldRowLimit)
        {
            throw new InvalidOperationException($"The data source has more than {FoldRowLimit} groups to fold into \"Other\"; narrow the range, turn \"Other\" off or remove the split.");
        }
    }

    /// <summary>
    /// Turns (time value, measure value) pairs into points at the bucket start, summing values that land in the same bucket. A measure
    /// that is 0 when empty, such as a sum or a count, gets a 0 for each bucket of the range without a value; an average or a rate keeps the gap.
    /// </summary>
    /// <param name="values">The pairs.</param>
    /// <param name="measure">The measure.</param>
    /// <param name="grain">The time buckets.</param>
    /// <param name="context">The range.</param>
    /// <returns>The points in day order.</returns>
    private static List<ReportPoint> Points(IEnumerable<(object? Day, object? Value)> values, ReportField measure, ReportGrain grain, ReportContext context)
    {
        var found = values.Where(value => Measured(value.Value, measure) is not null)
            .Select(value => (Day: Day(value.Day), Value: Number(value.Value)));
        var empty = Enumerable.Range(0, measure.ZeroWhenEmpty ? context.To.DayNumber - context.From.DayNumber + 1 : 0)
            .Select(offset => (Day: context.From.AddDays(offset), Value: 0m));
        return [.. found.Concat(empty).GroupBy(value => ReportGrains.BucketStart(value.Day, grain))
            .Select(bucket => new ReportPoint(bucket.Key, bucket.Sum(value => value.Value)))
            .OrderBy(point => point.Day)];
    }

    /// <summary>Gives the label of a group value: the bucket's first day for the time dimension, the source's label, or the value as text.</summary>
    /// <param name="field">The field grouped by.</param>
    /// <param name="value">The raw value.</param>
    /// <param name="grain">The time buckets.</param>
    /// <returns>The label; "(none)" for null.</returns>
    private static string Label(ReportField field, object? value, ReportGrain grain) => value switch
    {
        null => NoneLabel,
        _ when field.Kind == ReportFieldKind.Time => ReportGrains.BucketStart(Day(value), grain).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        _ when field.Labels is { } labels => labels(value),
        _ => Text(value)!,
    };

    /// <summary>Gives a value as plain text: dates in ISO form, Booleans as "Yes" or "No", numbers in the invariant culture.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text, or null for null.</returns>
    private static string? Text(object? value) => value switch
    {
        null => null,
        string text => text,
        bool flag => ReportingText.Get(flag ? "results.yes" : "results.no"),
        DateOnly day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime time => time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };

    /// <summary>Reads a measure value that can be missing: an average or a rate of nothing isn't 0.</summary>
    /// <param name="value">The raw value: any number type, or null.</param>
    /// <param name="measure">The measure.</param>
    /// <returns>The number; for null, 0 when the measure is 0 when empty and null otherwise.</returns>
    /// <exception cref="InvalidOperationException">When the value isn't a finite number.</exception>
    private static decimal? Measured(object? value, ReportField measure) => value is null && !measure.ZeroWhenEmpty ? null : Number(value);

    /// <summary>Reads a measure value.</summary>
    /// <param name="value">The raw value: any number type, or null.</param>
    /// <returns>The number; 0 for null, as SQL gives for a sum over no rows.</returns>
    /// <exception cref="InvalidOperationException">When the value isn't a finite number.</exception>
    private static decimal Number(object? value)
    {
        try
        {
            return value is null ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException)
        {
            throw new InvalidOperationException("A measure value of the data source is not a number.", exception);
        }
    }

    /// <summary>Reads a time dimension value.</summary>
    /// <param name="value">A <see cref="DateOnly"/>, <see cref="DateTime"/> or <see cref="DateTimeOffset"/>.</param>
    /// <returns>The day.</returns>
    /// <exception cref="InvalidOperationException">When the value isn't a date.</exception>
    internal static DateOnly Day(object? value) => value switch
    {
        DateOnly day => day,
        DateTime time => DateOnly.FromDateTime(time),
        DateTimeOffset time => DateOnly.FromDateTime(time.LocalDateTime),
        _ => throw new InvalidOperationException("A time dimension value of the data source is not a date."),
    };
}
