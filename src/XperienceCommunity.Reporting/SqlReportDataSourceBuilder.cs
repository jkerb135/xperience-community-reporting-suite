using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Collects what an <see cref="SqlReportDataSource{TSettings}"/> offers, each field with the SQL expression that computes it. The library
/// writes queries only from these expressions, chosen by identifier, so nothing marketers or the client send becomes SQL text.
/// </summary>
public sealed class SqlReportDataSourceBuilder
{
    private readonly ReportDataSourceBuilder inner;

    /// <summary>Creates a builder that declares into a source's description.</summary>
    /// <param name="inner">The description being built.</param>
    internal SqlReportDataSourceBuilder(ReportDataSourceBuilder inner)
    {
        this.inner = inner;
        inner.IsSql = true;
    }

    /// <summary>Declares the table or join the fields read, for example <c>OM_Contact c</c>. Required.</summary>
    /// <param name="from">The <c>FROM</c> clause, without the keyword; trusted SQL written by the developer.</param>
    /// <returns>The builder.</returns>
    public SqlReportDataSourceBuilder From(string from)
    {
        inner.SqlFrom = from;
        return this;
    }

    /// <summary>Declares the date the range filters on: from the range's first day, inclusive, to the day after its last, exclusive.</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="sql">The date or date-time expression, for example <c>c.ContactCreated</c>.</param>
    /// <returns>The builder.</returns>
    public SqlReportDataSourceBuilder TimeDimension(string identifier, string displayName, string sql)
    {
        inner.Add(new(identifier, displayName, ReportFieldKind.Time, Sql: sql));
        return this;
    }

    /// <summary>Declares a field marketers can group by.</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="sql">The expression grouped by, for example <c>c.ContactCountryID</c>.</param>
    /// <param name="type">The kind of its values.</param>
    /// <param name="labels">Maps a non-null raw value to the label shown; null to show values as they are. Runs after the query.</param>
    /// <returns>The builder.</returns>
    public SqlReportDataSourceBuilder Dimension(string identifier, string displayName, string sql, ReportDimensionType type = ReportDimensionType.Text,
        Func<object, string>? labels = null)
    {
        inner.Add(new(identifier, displayName, ReportFieldKind.Dimension, type, Labels: labels, Sql: sql));
        return this;
    }

    /// <summary>Declares a value marketers can show.</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="sql">The aggregate expression, for example <c>COUNT(*)</c>.</param>
    /// <param name="format">How its values show; not <see cref="ReportFormat.Text"/>.</param>
    /// <param name="additive">False when values of groups can't be summed, as with <c>COUNT(DISTINCT …)</c>.</param>
    /// <returns>The builder.</returns>
    public SqlReportDataSourceBuilder Measure(string identifier, string displayName, string sql, ReportFormat format, bool additive = true)
    {
        inner.Add(new(identifier, displayName, ReportFieldKind.Measure, Format: format, Additive: additive, Sql: sql));
        return this;
    }

    /// <summary>
    /// Offers the Rows view. Its columns come from <see cref="ReportDataSource{TSettings}.GetRowColumns(TSettings, CancellationToken)"/>, and
    /// each column's identifier must be a column name of the <c>FROM</c> clause.
    /// </summary>
    /// <returns>The builder.</returns>
    public SqlReportDataSourceBuilder Rows()
    {
        inner.Rows();
        return this;
    }
}
