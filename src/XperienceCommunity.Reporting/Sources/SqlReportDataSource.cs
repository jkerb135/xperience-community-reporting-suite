using CMS.DataEngine;

using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Traffic;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting;

/// <summary>
/// A data source over SQL tables whose queries the library builds with Kentico's <see cref="DataQuery"/>: the declared expressions as columns,
/// the date range on the time dimension, day, week and month buckets, grouping, ordering and a row limit. Kentico sends values as query parameters, or
/// writes a list of texts as quoted, escaped strings.
/// Register it with <see cref="RegisterReportDataSourceAttribute{TSource}"/>. A <see cref="SqlReportDataSourceExtender"/> can add to it.
/// </summary>
/// <typeparam name="TSettings">The settings class marketers edit per tile.</typeparam>
public abstract class SqlReportDataSource<TSettings> : ReportDataSource<TSettings>
    where TSettings : class, IReportSettings, new()
{
    /// <summary>
    /// Describes the table and the fields marketers can pick, each with its SQL expression. Called at startup on an instance created without
    /// its constructor, and again for each query, so it must use only the builder and static data.
    /// </summary>
    /// <param name="source">Collects the table and the fields.</param>
    public abstract void Describe(SqlReportDataSourceBuilder source);

    /// <summary>Describes the source through <see cref="Describe(SqlReportDataSourceBuilder)"/>.</summary>
    /// <param name="source">Collects the fields.</param>
    public sealed override void Describe(ReportDataSourceBuilder source) => Describe(new SqlReportDataSourceBuilder(source));

    /// <summary>
    /// Picks the table or join for a tile's settings, for example the table of the chosen form. Look table names up from Kentico's classes,
    /// never from the settings' text. Extenders join their tables to what it returns, so keep the aliases of the declared tables.
    /// </summary>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The source, or null (the default) for the one declared with <see cref="SqlReportDataSourceBuilder.From"/>.</returns>
    public virtual string? From(TSettings settings) => null;

    /// <summary>
    /// Adds conditions to every query, for example for a setting, or for a filter that <c>FilterBy</c> can't express. Pass values through the
    /// condition's <c>Where…</c> methods, such as <c>where.WhereEquals("FormID", settings.FormId)</c>, which keep them from becoming SQL.
    /// </summary>
    /// <param name="where">Collects the conditions; they are joined to the range and the <c>FilterBy</c> filters with <c>AND</c>.</param>
    /// <param name="query">The query, with the filter values in its <see cref="ReportQuery.Context"/>.</param>
    /// <param name="settings">The tile's settings.</param>
    public virtual void Where(WhereCondition where, ReportQuery query, TSettings settings)
    {
    }

    /// <inheritdoc />
    internal sealed override bool HasOwnConditions =>
        GetType().GetMethod(nameof(Where), [typeof(WhereCondition), typeof(ReportQuery), typeof(TSettings)])!.DeclaringType != typeof(SqlReportDataSource<TSettings>);

    /// <summary>Runs the query the library builds against Kentico's database, on its own connection.</summary>
    /// <param name="query">What to read.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Cancels the database call.</param>
    /// <returns>The rows, with the query's result columns.</returns>
    /// <exception cref="InvalidOperationException">When the query names a field the source didn't describe, or sorts by a column it doesn't return.</exception>
    public sealed override async Task<ReportRows> Query(ReportQuery query, TSettings settings, CancellationToken cancellationToken)
    {
        int count = query.ResultColumns.Count;

        // A dedicated connection, because the tiles of one dashboard load in parallel.
        var containers = await BuildQuery(query, settings).GetDataContainerResultAsync(newConnection: true, cancellationToken: cancellationToken);
        var rows = containers
            .Select(container => (IReadOnlyList<object?>)Enumerable.Range(0, count)
                .Select(index => container[Alias(query, index)] is var value && value is DBNull ? null : value)
                .ToArray())
            .ToList();
        return new ReportRows(query.ResultColumns, rows);
    }

    /// <summary>Builds the query for a report query and the tile's settings, from the source's declared expressions, table and conditions.</summary>
    /// <param name="query">What to read.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The query, not yet run.</returns>
    /// <exception cref="InvalidOperationException">When the query names a field the source didn't describe, or sorts by a column it doesn't return.</exception>
    internal DataQuery BuildQuery(ReportQuery query, TSettings settings)
    {
        var description = new ReportDataSourceBuilder();
        Describe(description);
        foreach (var (extender, _) in query.Context.Extenders)
        {
            description.Sql!.Extend(extender);
        }

        var schema = description.Build([]).ForDate(query.Context.Date)
            ?? throw new InvalidOperationException("The query follows a date the data source doesn't describe.");
        var columns = new List<IQueryColumn>();
        var groupBy = new List<string>();

        // Result columns get positional aliases, so field identifiers never appear in the query.
        var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (query.Kind == ReportQueryKind.Aggregate)
        {
            foreach (var (group, index) in query.GroupBy.Select((group, index) => (group, index)))
            {
                var field = Require(schema, group.Identifier, ReportFieldKind.Time, ReportFieldKind.Dimension);
                string expression = field.Kind == ReportFieldKind.Time ? ReportGrains.Sql(field.Sql!, group.Grain ?? ReportGrain.Day) : $"({field.Sql})";
                columns.Add(QueryColumn.FromExpression(expression).As(Alias(query, index)));
                groupBy.Add(expression);
                aliases[field.Identifier] = Alias(query, index);
            }

            foreach (var (measure, index) in query.Measures.Select((measure, index) => (measure, index)))
            {
                var field = Require(schema, measure, ReportFieldKind.Measure);
                string alias = Alias(query, query.GroupBy.Count + index);
                columns.Add(QueryColumn.FromExpression(field.Sql!).As(alias));
                aliases[field.Identifier] = alias;
            }
        }
        else if (query.IsCount)
        {
            columns.Add(QueryColumn.FromExpression("COUNT(*)").As(Alias(query, 0)));
        }
        else
        {
            // Row column names come from the source's own GetRowColumns and its extenders, never from the client. An extender's is an expression.
            foreach (var (column, index) in query.Columns.Select((column, index) => (column, index)))
            {
                var added = schema.RowColumns.FirstOrDefault(added => string.Equals(added.Column.Identifier, column, StringComparison.OrdinalIgnoreCase));
                columns.Add((added is null ? new QueryColumn(column) : QueryColumn.FromExpression($"({added.Sql})")).As(Alias(query, index)));
                aliases[column] = Alias(query, index);
            }
        }

        // Records come newest first, by the date the tile follows or else the first one the source has. An extra column, because a text to order by is split at its commas.
        const string newest = "newest";
        var order = query.IsForRecords && !query.IsCount && query.Sort is null ? schema.TimeDimension ?? schema.Dates.FirstOrDefault() : null;
        if (order is not null)
        {
            columns.Add(QueryColumn.FromExpression($"({order.Sql})").As(newest));
        }

        var data = new DataQuery { CustomQueryText = SqlHelper.GENERAL_SELECT }
            .From(schema.SqlFrom(From(settings)))
            .Columns(columns.ToArray())
            .TopN(query.Limit);

        if (schema.TimeDimension is { } time)
        {
            // Half-open on whole days, so the last day is included whatever the column's time of day.
            var date = QueryColumn.FromExpression($"({time.Sql})");
            data = data
                .WhereGreaterOrEquals(date, query.Context.From.ToDateTime(TimeOnly.MinValue))
                .WhereLessThan(date, query.Context.To.AddDays(1).ToDateTime(TimeOnly.MinValue));
        }

        data = data.Where(Conditions(schema, query, settings));
        foreach (var (identifier, value) in query.Selection)
        {
            // The value stays a query parameter. SQL Server converts the text for a column of another type.
            string column = $"({Require(schema, identifier, ReportFieldKind.Dimension).Sql})";
            data = value is null ? data.WhereNull(column) : data.WhereEquals(column, value);
        }

        // Only single records: a total is the same for everyone. A row belongs to a workspace or to a channel, so one of them is enough.
        if (query.VisiblePlaces is { } places)
        {
            var fields = schema.Places.Where(field => places.Any(field.Covers)).ToList();
            var visible = new WhereCondition();
            foreach (var field in fields)
            {
                visible.Or().WhereIn($"({field.Sql})", field.Ids(places));
            }

            data = data.Where(fields.Count == 0 ? visible.NoResults() : visible);
        }

        // Each on its own, so that an OR in one can't let in rows the other conditions leave out.
        foreach (var (extender, extenderSettings) in query.Context.Extenders)
        {
            var added = new WhereCondition();
            extender.WhereWithSettings(added, description.Sql!.Columns, query, extenderSettings);
            data = data.Where(added);
        }

        if (groupBy.Count > 0)
        {
            data = data.GroupBy(groupBy.ToArray());
        }

        if (query.Sort is { } sort)
        {
            if (!aliases.TryGetValue(sort.Identifier, out string? alias))
            {
                throw new InvalidOperationException("The query sorts by a column it doesn't return.");
            }

            data = data.OrderBy(sort.Descending ? OrderDirection.Descending : OrderDirection.Ascending, $"[{alias}]");
        }

        return order is null ? data : data.OrderBy(OrderDirection.Descending, $"[{newest}]");
    }

    /// <summary>Gives the conditions besides the range: the filters described with <c>FilterBy</c>, then the source's own and the test traffic rule.</summary>
    /// <param name="schema">The source's description.</param>
    /// <param name="query">The query, with the selected filter values.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The conditions, joined with <c>AND</c>.</returns>
    internal WhereCondition Conditions(ReportSourceSchema schema, ReportQuery query, TSettings settings)
    {
        var where = new WhereCondition();
        foreach (var (filter, sql) in schema.FilterColumns)
        {
            if (!query.Context.Filters.TryGetValue(filter, out var values))
            {
                continue;
            }

            // Only a filter that a dimension offers has a choice for "no value"; for a registered filter an empty value is one like any other.
            bool withNone = values.Contains(ReportViews.NoValue) && schema.FindOffered(filter) is not null;
            var given = withNone ? values.Where(value => value != ReportViews.NoValue).ToList() : values;
            var matching = new WhereCondition();
            if (withNone)
            {
                // As text, because an empty text equals 0 in a column of numbers.
                matching = matching.WhereNull($"NULLIF(CONVERT(nvarchar(max), ({sql})), '')").Or();
            }

            // One value stays a query parameter. SQL Server converts the texts for a column of numbers.
            where = where.Where(given.Count switch
            {
                0 => matching,
                1 => matching.WhereEquals($"({sql})", given[0]),
                _ => matching.WhereIn($"({sql})", [.. given]),
            });
        }

        // On its own, so that an OR in it can't let in rows the filters leave out.
        var own = new WhereCondition();
        Where(own, query, settings);
        where.Where(own);
        if (query.Context.TestTraffic is { } rule && this is ILeavesOutTestTraffic source)
        {
            TrafficRuleSql.LeaveOut(where, rule, schema, source);
        }

        return where;
    }

    /// <summary>Gives a result column's alias: <c>g</c> for groups, <c>m</c> for measures, <c>c</c> for row columns, numbered within each.</summary>
    /// <param name="query">The query; its group columns come before its measures.</param>
    /// <param name="index">The column's position among the query's result columns.</param>
    /// <returns>The alias, without brackets.</returns>
    private static string Alias(ReportQuery query, int index) =>
        query.Kind == ReportQueryKind.Rows ? $"c{index}" : index < query.GroupBy.Count ? $"g{index}" : $"m{index - query.GroupBy.Count}";

    /// <summary>Finds a field the query names, refusing names the source didn't describe or fields of the wrong role.</summary>
    /// <param name="schema">The source's description.</param>
    /// <param name="identifier">The identifier from the query.</param>
    /// <param name="kinds">The roles allowed here.</param>
    /// <returns>The field.</returns>
    /// <exception cref="InvalidOperationException">When the field is missing or has another role.</exception>
    private static ReportField Require(ReportSourceSchema schema, string identifier, params ReportFieldKind[] kinds) =>
        schema.FindQueried(identifier) is { } field && kinds.Contains(field.Kind)
            ? field
            : throw new InvalidOperationException($"The query names a field the data source doesn't describe as {string.Join(" or ", kinds)}.");
}
