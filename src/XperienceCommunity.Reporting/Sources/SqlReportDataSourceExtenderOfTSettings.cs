using CMS.DataEngine;

namespace XperienceCommunity.Reporting;

/// <summary>
/// An extender with settings of its own, which marketers edit per tile below the data source's settings. A tile stores both together, so each
/// setting's name must differ from those of the data source and its other extenders. Tiles saved before the extender was added have its defaults.
/// </summary>
/// <typeparam name="TSettings">The settings class. Its property initializers are the defaults; decorate its properties with Kentico's editing component attributes.</typeparam>
public abstract class SqlReportDataSourceExtender<TSettings> : SqlReportDataSourceExtender
    where TSettings : class, IReportSettings, new()
{
    /// <summary>
    /// Adds conditions to every query of the data source for a tile's settings. They are joined to the data source's own with <c>AND</c>, so
    /// they can only leave rows out. Pass values through the condition's <c>Where…</c> methods, which keep them from becoming SQL.
    /// </summary>
    /// <param name="where">Collects this extender's conditions.</param>
    /// <param name="columns">Writes the columns of the tables the data source and its extenders read.</param>
    /// <param name="query">The query, with the filter values in its <see cref="ReportQuery.Context"/>.</param>
    /// <param name="settings">The tile's settings of this extender.</param>
    public virtual void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query, TSettings settings)
    {
    }

    /// <summary>Adds the conditions for default settings.</summary>
    /// <param name="where">Collects this extender's conditions.</param>
    /// <param name="columns">Writes the columns of the tables the data source and its extenders read.</param>
    /// <param name="query">The query.</param>
    public sealed override void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query) =>
        Where(where, columns, query, new TSettings());

    /// <inheritdoc />
    internal override bool HasConditions =>
        GetType().GetMethod(nameof(Where), [typeof(WhereCondition), typeof(SqlReportColumns), typeof(ReportQuery), typeof(TSettings)])!.DeclaringType != typeof(SqlReportDataSourceExtender<TSettings>);

    /// <inheritdoc />
    internal override void WhereWithSettings(WhereCondition where, SqlReportColumns columns, ReportQuery query, object? settings) =>
        Where(where, columns, query, settings as TSettings ?? new TSettings());
}
