using CMS.DataEngine;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Adds to an SQL data source someone else wrote, such as one of the library: more dimensions, measures and joins, and conditions that every
/// tile of it follows. Derive from <see cref="SqlReportDataSourceExtender{TSettings}"/> for one with settings. Register it with <see cref="RegisterReportDataSourceExtenderAttribute{TExtender}"/>. Extenders are created through
/// dependency injection, scoped to the request.
/// It can only add: the data source's own fields, permission and conditions stay as they are.
/// </summary>
public abstract class SqlReportDataSourceExtender
{
    /// <summary>
    /// Adds fields and joins to the data source. Called at startup on an instance created without its constructor, and again for each query, so
    /// it must use only the builder and static data, never injected services or instance fields.
    /// Joins must match at most one row for each row of the data source, or its counts and sums grow.
    /// </summary>
    /// <param name="source">The data source's builder, with its tables declared. <c>From</c> and <c>Rows</c> belong to the data source and are refused.</param>
    public virtual void Describe(SqlReportDataSourceBuilder source)
    {
    }

    /// <summary>
    /// Adds conditions to every query of the data source. They are joined to the data source's own with <c>AND</c>, so they can only leave rows out.
    /// Pass values through the condition's <c>Where…</c> methods, which keep them from becoming SQL.
    /// </summary>
    /// <param name="where">Collects this extender's conditions.</param>
    /// <param name="columns">Writes the columns of the tables the data source and its extenders read.</param>
    /// <param name="query">The query, with the filter values in its <see cref="ReportQuery.Context"/>.</param>
    public virtual void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query)
    {
    }

    /// <summary>Gets whether the extender adds conditions, which may apply a filter.</summary>
    internal virtual bool HasConditions =>
        GetType().GetMethod(nameof(Where), [typeof(WhereCondition), typeof(SqlReportColumns), typeof(ReportQuery)])!.DeclaringType != typeof(SqlReportDataSourceExtender);

    /// <summary>Adds the conditions for a tile's settings; an extender without settings ignores them.</summary>
    /// <param name="where">Collects this extender's conditions.</param>
    /// <param name="columns">Writes the columns of the tables the data source and its extenders read.</param>
    /// <param name="query">The query.</param>
    /// <param name="settings">The tile's settings of this extender, or null for the defaults.</param>
    internal virtual void WhereWithSettings(WhereCondition where, SqlReportColumns columns, ReportQuery query, object? settings) =>
        Where(where, columns, query);
}
