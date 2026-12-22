using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Rows a custom widget loaded, shaped the way data source tiles are: the library narrows them to the range and filters, groups, computes,
/// sorts and limits, and gives the same result as a <see cref="RowReportDataSource{TRow, TSettings}"/> with the same rows, fields and view.
/// </summary>
public sealed class ReportData
{
    private readonly ReportDataSource source;
    private readonly ReportSourceSchema schema;

    /// <summary>Wraps rows that can be queried.</summary>
    /// <param name="source">Answers queries from the rows, always with a completed task.</param>
    /// <param name="schema">The described fields.</param>
    private ReportData(ReportDataSource source, ReportSourceSchema schema)
    {
        this.source = source;
        this.schema = schema;
    }

    /// <summary>Describes rows from anywhere. All of them are read into memory, once.</summary>
    /// <typeparam name="TRow">The class of a row, such as an Info object, a content type's class or your own record.</typeparam>
    /// <param name="rows">The rows. They may include some outside the range or the selected filter values, which the library leaves out.</param>
    /// <param name="describe">Declares the fields a view can use, each with a function that reads it from a row.</param>
    /// <returns>The data, to show in one or more views.</returns>
    /// <exception cref="ArgumentException">When the description isn't valid, for example without a measure.</exception>
    public static ReportData From<TRow>(IEnumerable<TRow> rows, Action<RowReportDataSourceBuilder<TRow>> describe)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(describe);
        var fields = new ReportDataSourceBuilder();
        var builder = new RowReportDataSourceBuilder<TRow>(fields);
        describe(builder);
        var problems = new List<string>();
        var schema = fields.Build(problems);
        return problems.Count == 0
            ? new ReportData(new LoadedRows<TRow>([.. rows], builder.Plan), schema)
            : throw new ArgumentException($"The description of the rows isn't valid: {string.Join(" ", problems)}", nameof(describe));
    }

    /// <summary>
    /// Shows the rows in a view. A Number view with a comparison also reads the previous period from the same rows, so load those from
    /// <see cref="ReportContext.PreviousFrom"/> on; otherwise the previous period counts as empty.
    /// </summary>
    /// <param name="view">The view; its identifiers are those of the described fields.</param>
    /// <param name="context">The widget's context. Its filters apply when described with <c>FilterBy</c> and declared in the widget's registration.</param>
    /// <returns>The result, to return from the widget; an empty one when no row counts.</returns>
    /// <exception cref="ArgumentException">When the view doesn't fit the described fields.</exception>
    /// <exception cref="InvalidOperationException">When a value read from a row isn't of the declared type, or there are too many groups to fold.</exception>
    public ReportResult Show(ReportView view, ReportContext context)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(context);
        if (ReportViews.FindProblem(view.View, schema) is { } problem)
        {
            throw new ArgumentException(problem, nameof(view));
        }

        // The rows are in memory, so every query is answered at once and nothing here waits for a thread.
        return ReportViews.Run(source, schema, view.View, settings: null, context, CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <summary>Answers a view's queries from rows in memory.</summary>
    /// <typeparam name="TRow">The class of a row.</typeparam>
    /// <param name="rows">Every row.</param>
    /// <param name="plan">Reads the described fields.</param>
    private sealed class LoadedRows<TRow>(IReadOnlyList<TRow> rows, RowPlan<TRow> plan) : ReportDataSource
    {
        /// <summary>Not used: the rows were described when they were wrapped.</summary>
        /// <param name="source">Left as it is.</param>
        public override void Describe(ReportDataSourceBuilder source)
        {
        }

        /// <summary>Gives the described detail columns.</summary>
        /// <param name="cancellationToken">Not used: nothing is loaded.</param>
        /// <returns>The columns in declaration order.</returns>
        public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ReportColumn>>([.. plan.Columns.Select(column => column.Column)]);

        /// <summary>Answers a query from the rows in its range and matching its filters.</summary>
        /// <param name="query">What to read.</param>
        /// <param name="cancellationToken">Not used: nothing is loaded.</param>
        /// <returns>The answer.</returns>
        public override Task<ReportRows> Query(ReportQuery query, CancellationToken cancellationToken) =>
            Task.FromResult(plan.Answer(query, plan.Narrow(rows, query.Context)));
    }
}
