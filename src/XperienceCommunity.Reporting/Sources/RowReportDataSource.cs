using System.Runtime.CompilerServices;

using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting;

/// <summary>
/// A data source over rows loaded from anywhere: Kentico's object or content queries, another system's API or a file. You load the rows and
/// describe how to read them; the library narrows them to the range and filters, groups, computes, sorts and limits, with the same rules as an
/// <see cref="SqlReportDataSource{TSettings}"/>. Rows are grouped in memory, so prefer SQL for large Kentico tables.
/// Register it with <see cref="RegisterReportDataSourceAttribute{TSource}"/>.
/// </summary>
/// <typeparam name="TRow">The class of a row, such as an Info object, a content type's class or your own record.</typeparam>
/// <typeparam name="TSettings">The settings class marketers edit per tile.</typeparam>
public abstract class RowReportDataSource<TRow, TSettings> : ReportDataSource<TSettings>
    where TSettings : class, IReportSettings, new()
{
    /// <summary>
    /// The rows of each tile load and period, so a view that asks twice, such as a donut with a total, loads them once. A context belongs to
    /// one tile load, whose settings don't change, and its rows go when the context does.
    /// </summary>
    private readonly ConditionalWeakTable<ReportContext, Task<Loaded>> loads = [];

    /// <summary>
    /// Gets the most rows <see cref="Load"/> may return; 50,000 by default. More makes the tile show an error, because a total of only some
    /// rows looks right and isn't. Override it with care: all rows of a tile are held in memory while it loads.
    /// </summary>
    public virtual int MaxRows => 50_000;

    /// <summary>
    /// Describes the fields marketers can pick, each with a function that reads it from a row. Called at startup on an instance created
    /// without its constructor, and again for each load, so it must use only the builder and static data.
    /// </summary>
    /// <param name="source">Collects the fields.</param>
    public abstract void Describe(RowReportDataSourceBuilder<TRow> source);

    /// <summary>
    /// Loads the rows of a range. It may return rows outside the range or the selected filter values, which the library leaves out; ask the
    /// other system for less only to be faster. Called once per tile load and period; a compared Number view also loads the previous period.
    /// </summary>
    /// <param name="context">The range to load, the selected filter values and the contact model.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>Every row that counts, at most <see cref="MaxRows"/>. When you limit the request, ask for one more than that, so rows cut off are noticed.</returns>
    public abstract Task<IEnumerable<TRow>> Load(ReportContext context, TSettings settings, CancellationToken cancellationToken);

    /// <summary>Describes the source through <see cref="Describe(RowReportDataSourceBuilder{TRow})"/>.</summary>
    /// <param name="source">Collects the fields.</param>
    public sealed override void Describe(ReportDataSourceBuilder source) => Describe(new RowReportDataSourceBuilder<TRow>(source));

    /// <summary>Gives the detail columns of the Rows view: those described with <c>Column</c>. Override it to offer only some of them for a tile's settings.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The columns; each must be a described one.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(TSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>([.. Plan().Columns.Select(column => column.Column)]);

    /// <summary>Loads the rows and answers a query from them.</summary>
    /// <param name="query">What to read.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The rows, with the query's result columns.</returns>
    /// <exception cref="InvalidOperationException">When there are more than <see cref="MaxRows"/> rows, or the query names a field the source didn't describe.</exception>
    public sealed override async Task<ReportRows> Query(ReportQuery query, TSettings settings, CancellationToken cancellationToken) =>
        (await LoadNarrowed(query.Context, settings, cancellationToken)).Answer(query);

    /// <summary>Answers a query of a tile load, from the rows an earlier query of the same load and period read when there was one.</summary>
    /// <param name="query">What to read.</param>
    /// <param name="settings">The tile's settings object, or null for the defaults.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The rows, with the query's result columns.</returns>
    internal sealed override async Task<ReportRows> QueryWithSettings(ReportQuery query, object? settings, CancellationToken cancellationToken) =>
        (await loads.GetValue(query.Context, context => LoadNarrowed(context, settings as TSettings ?? new TSettings(), cancellationToken))).Answer(query);

    /// <summary>Loads the rows, refuses too many, and keeps those in the range and matching the filters.</summary>
    /// <param name="context">The range and the selected filter values.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The rows, with how to read them.</returns>
    /// <exception cref="InvalidOperationException">When there are more than <see cref="MaxRows"/> rows.</exception>
    private async Task<Loaded> LoadNarrowed(ReportContext context, TSettings settings, CancellationToken cancellationToken)
    {
        // Counted before narrowing: a request cut off at the limit may have lost rows that count.
        var rows = (await Load(context, settings, cancellationToken)).Take(MaxRows + 1).ToList();
        if (rows.Count > MaxRows)
        {
            throw new InvalidOperationException($"The data source loaded more than {MaxRows} rows, so its totals would be incomplete. Load fewer rows, or total them where they are stored.");
        }

        var plan = Plan();
        return new Loaded(plan, plan.Narrow(rows, context));
    }

    /// <summary>Gives how to read the described fields from the rows.</summary>
    /// <returns>The plan.</returns>
    private RowPlan<TRow> Plan()
    {
        var builder = new RowReportDataSourceBuilder<TRow>(new ReportDataSourceBuilder());
        Describe(builder);
        return builder.Plan;
    }

    /// <summary>The rows of one period, with how to read them.</summary>
    /// <param name="Plan">Reads the described fields.</param>
    /// <param name="Rows">The rows in the range and matching the filters.</param>
    private sealed record Loaded(RowPlan<TRow> Plan, IReadOnlyList<TRow> Rows)
    {
        /// <summary>Answers a query from the rows.</summary>
        /// <param name="query">What to read.</param>
        /// <returns>The answer.</returns>
        public ReportRows Answer(ReportQuery query) => Plan.Answer(query, Rows);
    }
}
