using System.Linq.Expressions;

using CMS.DataEngine;

using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Collects what an <see cref="SqlReportDataSource{TSettings}"/> offers, each field with the SQL expression that computes it. The library
/// writes queries only from these expressions, chosen by identifier, so nothing marketers or the client send becomes SQL text.
/// </summary>
public sealed class SqlReportDataSourceBuilder
{
    private readonly ReportDataSourceBuilder inner;

    /// <summary>The alias of each Info class declared with <see cref="From{TInfo}(string)"/> or a join, which typed columns are read through.</summary>
    private readonly Dictionary<Type, string> aliases = [];

    /// <summary>Writes the parts of a typed <c>FROM</c> clause, in order; empty when <see cref="From(string)"/> was used.</summary>
    private readonly List<Func<string>> tables = [];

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
        if (tables.Count > 0)
        {
            throw new ArgumentException("From(string) can't follow typed tables; write the whole FROM clause as text, or declare every table typed.", nameof(from));
        }

        inner.SqlFrom = string.IsNullOrWhiteSpace(from) ? null : () => from;
        return this;
    }

    /// <summary>
    /// Declares the table the fields read by its Info class, for example <c>From&lt;ContactInfo&gt;("c")</c>. The table name is read from
    /// Kentico's class when a query is built. Typed fields of this class read its columns through the alias.
    /// </summary>
    /// <typeparam name="TInfo">The Info class of the table.</typeparam>
    /// <param name="alias">The table's alias in the query, such as <c>c</c>; letters, digits and underscores.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the alias isn't a plain name, or a table was already declared, typed or as text.</exception>
    public SqlReportDataSourceBuilder From<TInfo>(string alias)
        where TInfo : BaseInfo, new()
    {
        if (tables.Count > 0 || inner.SqlFrom is not null)
        {
            throw new ArgumentException($"From<{typeof(TInfo).Name}> comes after another table; declare one table with From, then add others with Join or LeftJoin.", nameof(alias));
        }

        AddTable<TInfo>(alias, table => $"{table} {alias}");
        return this;
    }

    /// <summary>
    /// Adds a table that each row of the tables declared so far must match, joined on two columns being equal:
    /// <c>Join&lt;OrderInfo, OrderAddressInfo&gt;("a", o =&gt; o.OrderID, a =&gt; a.OrderAddressOrderID)</c>.
    /// </summary>
    /// <typeparam name="TFrom">The Info class of a table declared before, with its column to match.</typeparam>
    /// <typeparam name="TInfo">The Info class of the table to add.</typeparam>
    /// <param name="alias">The new table's alias in the query.</param>
    /// <param name="fromColumn">The column of the table declared before.</param>
    /// <param name="column">The new table's column that must equal it.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When a column isn't a property, a class isn't declared, or the alias or class is already used.</exception>
    public SqlReportDataSourceBuilder Join<TFrom, TInfo>(string alias, Expression<Func<TFrom, object?>> fromColumn, Expression<Func<TInfo, object?>> column)
        where TFrom : BaseInfo, new()
        where TInfo : BaseInfo, new() =>
        AddJoin("INNER JOIN", alias, fromColumn, column);

    /// <summary>
    /// Adds a table that rows of the tables declared so far may match, joined on two columns being equal; rows without a match keep
    /// NULL in its columns: <c>LeftJoin&lt;ContactInfo, CountryInfo&gt;("co", c =&gt; c.ContactCountryID, co =&gt; co.CountryID)</c>.
    /// </summary>
    /// <typeparam name="TFrom">The Info class of a table declared before, with its column to match.</typeparam>
    /// <typeparam name="TInfo">The Info class of the table to add.</typeparam>
    /// <param name="alias">The new table's alias in the query.</param>
    /// <param name="fromColumn">The column of the table declared before.</param>
    /// <param name="column">The new table's column that must equal it.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When a column isn't a property, a class isn't declared, or the alias or class is already used.</exception>
    public SqlReportDataSourceBuilder LeftJoin<TFrom, TInfo>(string alias, Expression<Func<TFrom, object?>> fromColumn, Expression<Func<TInfo, object?>> column)
        where TFrom : BaseInfo, new()
        where TInfo : BaseInfo, new() =>
        AddJoin("LEFT JOIN", alias, fromColumn, column);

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

    /// <summary>Declares the date the range filters on, as a column of a declared Info class: <c>TimeDimension&lt;ContactInfo&gt;("Created", "Created", c =&gt; c.ContactCreated)</c>.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From or a join.</typeparam>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="column">The date or date-time property.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the column isn't a property or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder TimeDimension<TInfo>(string identifier, string displayName, Expression<Func<TInfo, object?>> column)
        where TInfo : BaseInfo, new() =>
        TimeDimension(identifier, displayName, Column(column));

    /// <summary>Declares a field marketers can group by, as a column of a declared Info class.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From or a join.</typeparam>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="column">The property grouped by.</param>
    /// <param name="type">The kind of its values.</param>
    /// <param name="labels">Maps a non-null raw value to the label shown; null to show values as they are. Runs after the query.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the column isn't a property or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder Dimension<TInfo>(string identifier, string displayName, Expression<Func<TInfo, object?>> column,
        ReportDimensionType type = ReportDimensionType.Text, Func<object, string>? labels = null)
        where TInfo : BaseInfo, new() =>
        Dimension(identifier, displayName, Column(column), type, labels);

    /// <summary>Declares a count of the rows, as a number whose groups add up.</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <returns>The builder.</returns>
    public SqlReportDataSourceBuilder Count(string identifier, string displayName) =>
        Measure(identifier, displayName, "COUNT(*)", ReportFormat.Number);

    /// <summary>Declares a count of the different values of a column, such as people, as a number whose groups don't add up.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From or a join.</typeparam>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="column">The property whose different values are counted; NULL isn't counted.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the column isn't a property or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder CountDistinct<TInfo>(string identifier, string displayName, Expression<Func<TInfo, object?>> column)
        where TInfo : BaseInfo, new() =>
        Measure(identifier, displayName, $"COUNT(DISTINCT {Column(column)})", ReportFormat.Number, additive: false);

    /// <summary>Declares the total of a column, whose groups add up.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From or a join.</typeparam>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="column">The numeric property; NULL counts as nothing.</param>
    /// <param name="format">How its values show, for example <see cref="ReportFormat.Number"/> or an amount of money; not text.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the column isn't a property or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder Sum<TInfo>(string identifier, string displayName, Expression<Func<TInfo, object?>> column, ReportFormat format)
        where TInfo : BaseInfo, new() =>
        Measure(identifier, displayName, $"SUM({Column(column)})", format);

    /// <summary>Declares the average of a column, with decimals even for a whole-number column; groups don't add up.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From or a join.</typeparam>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="column">The numeric property; rows where it is NULL are left out.</param>
    /// <param name="format">How its values show, for example <see cref="ReportFormat.Number"/> or an amount of money; not text.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the column isn't a property or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder Average<TInfo>(string identifier, string displayName, Expression<Func<TInfo, object?>> column, ReportFormat format)
        where TInfo : BaseInfo, new() =>
        Measure(identifier, displayName, $"AVG(CAST({Column(column)} AS decimal(38, 6)))", format, additive: false);

    /// <summary>
    /// Narrows every query to the values selected in a dashboard filter: only rows whose expression equals one of them are read. Nothing is
    /// narrowed while the filter is at "All": <c>.FilterBy(ReportingFilters.Country, "c.ContactCountryID")</c>.
    /// </summary>
    /// <param name="filter">The filter's identifier; it must be one of the source's registered <c>Filters</c>.</param>
    /// <param name="sql">The expression the filter's values are compared with, such as an ID column.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the filter or expression is empty.</exception>
    public SqlReportDataSourceBuilder FilterBy(string filter, string sql)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filter);
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        inner.FilterColumns.Add((filter, sql));
        return this;
    }

    /// <summary>Narrows every query to the values selected in a dashboard filter, compared with a column of a declared Info class.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From or a join.</typeparam>
    /// <param name="filter">The filter's identifier; it must be one of the source's registered <c>Filters</c>.</param>
    /// <param name="column">The property holding the filter's value, such as <c>c =&gt; c.ContactCountryID</c>.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the filter is empty, the column isn't a property, or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder FilterBy<TInfo>(string filter, Expression<Func<TInfo, object?>> column)
        where TInfo : BaseInfo, new() =>
        FilterBy(filter, Column(column));

    /// <summary>
    /// Makes the dimension declared just before stand for a dashboard filter the source reads, so clicking its bar, slice or line sets that filter:
    /// <c>.Dimension("Country", "Country", "co.CountryDisplayName").LinksTo(ReportingFilters.Country, "c.ContactCountryID")</c>.
    /// </summary>
    /// <param name="filter">The filter's identifier; it must be one of the source's registered <c>Filters</c>.</param>
    /// <param name="filterValue">The expression of the filter's value for each group, such as an ID; groups whose value is NULL get no link.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the field declared just before isn't a dimension.</exception>
    public SqlReportDataSourceBuilder LinksTo(string filter, string filterValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filterValue);
        inner.LinkLastDimension(filter, filterValue);
        return this;
    }

    /// <summary>Makes the dimension declared just before stand for a dashboard filter, whose value is a column of a declared Info class.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From or a join.</typeparam>
    /// <param name="filter">The filter's identifier; it must be one of the source's registered <c>Filters</c>.</param>
    /// <param name="filterValue">The property holding the filter's value, such as <c>c =&gt; c.ContactCountryID</c>.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the field declared just before isn't a dimension, the column isn't a property, or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder LinksTo<TInfo>(string filter, Expression<Func<TInfo, object?>> filterValue)
        where TInfo : BaseInfo, new() =>
        LinksTo(filter, Column(filterValue));

    /// <summary>
    /// Makes the dimension declared just before one a Map view can show, by giving each group's country:
    /// <c>.Dimension("Country", "Country", "co.CountryDisplayName").OnMap("co.CountryTwoLetterCode")</c>.
    /// </summary>
    /// <param name="countryCode">The expression of the group's ISO 3166-1 two-letter country code; groups whose code is NULL or not two letters show under the map.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the field declared just before isn't a dimension.</exception>
    public SqlReportDataSourceBuilder OnMap(string countryCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(countryCode);
        inner.MapLastDimension(countryCode);
        return this;
    }

    /// <summary>Makes the dimension declared just before one a Map view can show, whose country code is a column of a declared Info class.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From or a join.</typeparam>
    /// <param name="countryCode">The property holding the ISO 3166-1 two-letter country code, such as <c>co =&gt; co.CountryTwoLetterCode</c>.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the field declared just before isn't a dimension, the column isn't a property, or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder OnMap<TInfo>(Expression<Func<TInfo, object?>> countryCode)
        where TInfo : BaseInfo, new() =>
        OnMap(Column(countryCode));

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

    /// <summary>Adds a joined table on two columns being equal.</summary>
    /// <typeparam name="TFrom">The Info class of a table declared before.</typeparam>
    /// <typeparam name="TInfo">The Info class of the table to add.</typeparam>
    /// <param name="join">The SQL join keyword.</param>
    /// <param name="alias">The new table's alias.</param>
    /// <param name="fromColumn">The column of the table declared before.</param>
    /// <param name="column">The new table's column.</param>
    /// <returns>The builder.</returns>
    private SqlReportDataSourceBuilder AddJoin<TFrom, TInfo>(string join, string alias, Expression<Func<TFrom, object?>> fromColumn, Expression<Func<TInfo, object?>> column)
        where TFrom : BaseInfo, new()
        where TInfo : BaseInfo, new()
    {
        if (tables.Count == 0)
        {
            throw new ArgumentException($"Join a table to {typeof(TFrom).Name} only after From<{typeof(TFrom).Name}>.", nameof(fromColumn));
        }

        string left = Column(fromColumn);
        string right = $"{alias}.{Property(column)}";
        AddTable<TInfo>(alias, table => $"{join} {table} {alias} ON {right} = {left}");
        return this;
    }

    /// <summary>Declares a table of an Info class under an alias; its name is read from Kentico's class when a query is built.</summary>
    /// <typeparam name="TInfo">The Info class.</typeparam>
    /// <param name="alias">The table's alias.</param>
    /// <param name="write">Writes the table's part of the <c>FROM</c> clause from its name.</param>
    private void AddTable<TInfo>(string alias, Func<string, string> write)
        where TInfo : BaseInfo, new()
    {
        if (string.IsNullOrEmpty(alias) || !alias.All(character => char.IsAsciiLetterOrDigit(character) || character == '_') || !char.IsAsciiLetter(alias[0]))
        {
            throw new ArgumentException($"The alias '{alias}' of {typeof(TInfo).Name} must be letters, digits and underscores, starting with a letter.", nameof(alias));
        }

        if (aliases.Values.Any(used => string.Equals(used, alias, StringComparison.OrdinalIgnoreCase)) || !aliases.TryAdd(typeof(TInfo), alias))
        {
            throw new ArgumentException($"{typeof(TInfo).Name} or the alias '{alias}' is declared twice; a typed source reads each class once. Use From(string) to read a table twice.", nameof(alias));
        }

        tables.Add(() => write(new TInfo().TypeInfo.ClassStructureInfo.TableName));
        var parts = tables;
        inner.SqlFrom = () => string.Join(" ", parts.Select(part => part()));
    }

    /// <summary>Writes a typed column as the alias of its class and its name.</summary>
    /// <typeparam name="TInfo">The Info class.</typeparam>
    /// <param name="column">The property.</param>
    /// <returns>For example <c>c.ContactCreated</c>.</returns>
    /// <exception cref="ArgumentException">When the class wasn't declared with From or a join.</exception>
    private string Column<TInfo>(Expression<Func<TInfo, object?>> column) =>
        aliases.TryGetValue(typeof(TInfo), out string? alias)
            ? $"{alias}.{Property(column)}"
            : throw new ArgumentException($"{typeof(TInfo).Name} isn't declared; add it with From or a join before reading its columns.", nameof(column));

    /// <summary>Reads the property a column lambda names.</summary>
    /// <typeparam name="TInfo">The Info class.</typeparam>
    /// <param name="column">The lambda, such as <c>c =&gt; c.ContactCreated</c>.</param>
    /// <returns>The property's name, which is the column's.</returns>
    /// <exception cref="ArgumentException">When the lambda is anything but one property of its parameter.</exception>
    private static string Property<TInfo>(Expression<Func<TInfo, object?>> column)
    {
        // Value-type properties arrive boxed, inside a conversion to object.
        var body = column.Body is UnaryExpression { NodeType: ExpressionType.Convert } conversion ? conversion.Operand : column.Body;
        return body is MemberExpression { Member: System.Reflection.PropertyInfo property, Expression: ParameterExpression }
            ? property.Name
            : throw new ArgumentException($"The column '{column}' of {typeof(TInfo).Name} must be one of its properties, such as x => x.Name.", nameof(column));
    }
}
