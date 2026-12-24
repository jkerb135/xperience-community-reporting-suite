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

    /// <summary>Writes the parts of the data source's own <c>FROM</c> clause, in order.</summary>
    private readonly List<Func<string>> tables = [];

    /// <summary>Writes the joins extenders added, in order.</summary>
    private readonly List<Func<string>> joined = [];

    /// <summary>Whether an extender is adding to the data source's own description.</summary>
    private bool extending;

    /// <summary>Creates a builder that declares into a source's description.</summary>
    /// <param name="inner">The description being built.</param>
    internal SqlReportDataSourceBuilder(ReportDataSourceBuilder inner)
    {
        this.inner = inner;
        inner.Sql = this;
        inner.AppliesSelection();
    }

    /// <summary>Gets what writes the columns of the declared Info classes, to use in an SQL expression: <c>$"SUM({source.Columns.Of&lt;OrderInfo&gt;(o =&gt; o.OrderTotalTax)})"</c>.</summary>
    public SqlReportColumns Columns { get; } = new();

    /// <summary>Lets an extender add to the data source, whose own fields, tables and Rows view it can't change.</summary>
    /// <param name="extender">The extender.</param>
    internal void Extend(SqlReportDataSourceExtender extender)
    {
        extending = true;
        inner.KeepFields();
        extender.Describe(this);
    }

    /// <summary>
    /// Declares the table or join the fields read, for example <c>OM_Contact c</c>. Name the Info classes it reads with <see cref="Reads{TInfo}"/>,
    /// so typed columns, joins and extenders can use them.
    /// </summary>
    /// <param name="from">The <c>FROM</c> clause, without the keyword; trusted SQL written by the developer.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When a table was already declared, typed or as text.</exception>
    /// <exception cref="InvalidOperationException">When an extender calls it.</exception>
    public SqlReportDataSourceBuilder From(string from)
    {
        RefuseWhileExtending(nameof(From));
        if (tables.Count > 0)
        {
            throw new ArgumentException("From(string) can't follow another table; write the whole FROM clause as text, or declare every table typed.", nameof(from));
        }

        // Without a table the description is reported as incomplete, with its other problems.
        if (!string.IsNullOrWhiteSpace(from))
        {
            Add(() => from);
        }

        return this;
    }

    /// <summary>
    /// Names the Info class a table written as text belongs to: <c>.From("Commerce_Order o").Reads&lt;OrderInfo&gt;("o")</c>. It adds nothing to the
    /// query; typed columns, joins and extenders can then use the class without knowing the alias.
    /// </summary>
    /// <typeparam name="TInfo">The Info class whose columns the alias has.</typeparam>
    /// <param name="alias">The table's alias in the text.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the alias isn't a plain name, or the alias or class is already used.</exception>
    public SqlReportDataSourceBuilder Reads<TInfo>(string alias)
        where TInfo : BaseInfo
    {
        Columns.Add<TInfo>(alias);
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
    /// <exception cref="InvalidOperationException">When an extender calls it.</exception>
    public SqlReportDataSourceBuilder From<TInfo>(string alias)
        where TInfo : BaseInfo, new()
    {
        RefuseWhileExtending(nameof(From));
        if (tables.Count > 0)
        {
            throw new ArgumentException($"From<{typeof(TInfo).Name}> comes after another table; declare one table with From, then add others with Join or LeftJoin.", nameof(alias));
        }

        Columns.Add<TInfo>(alias);
        Add(() => $"{TableName<TInfo>()} {alias}");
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

    /// <summary>
    /// Adds a join written as text, for a table without an Info class, a table that is read twice, or a condition on more than one column:
    /// <c>source.Join($"LEFT JOIN Acme_Score s ON s.ScoreContactID = {source.Columns.Of&lt;ContactInfo&gt;(c =&gt; c.ContactID)}")</c>.
    /// </summary>
    /// <param name="join">The join, with its keyword; trusted SQL written by the developer.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the text is empty, or no table was declared before.</exception>
    public SqlReportDataSourceBuilder Join(string join)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(join);
        if (tables.Count == 0)
        {
            throw new ArgumentException("Join a table only after From.", nameof(join));
        }

        Add(() => join);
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

    /// <summary>Declares the date the range filters on, as a column of a declared Info class: <c>TimeDimension&lt;ContactInfo&gt;("Created", "Created", c =&gt; c.ContactCreated)</c>.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From or a join.</typeparam>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="column">The date or date-time property.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the column isn't a property or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder TimeDimension<TInfo>(string identifier, string displayName, Expression<Func<TInfo, object?>> column)
        where TInfo : BaseInfo, new() =>
        TimeDimension(identifier, displayName, Columns.Of(column));

    /// <summary>Declares a date a tile can follow instead of the time dimension. Tiles that don't pick it stay as they are.</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="sql">The date or date-time expression, for example <c>o.OrderModifiedWhen</c>.</param>
    /// <returns>The builder.</returns>
    public SqlReportDataSourceBuilder AdditionalDate(string identifier, string displayName, string sql)
    {
        inner.Add(new(identifier, displayName, ReportFieldKind.Time, Sql: sql, IsAdditional: true));
        return this;
    }

    /// <summary>Declares a date a tile can follow instead of the time dimension, as a column of a declared Info class.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From or a join.</typeparam>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="column">The date or date-time property.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the column isn't a property or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder AdditionalDate<TInfo>(string identifier, string displayName, Expression<Func<TInfo, object?>> column)
        where TInfo : BaseInfo, new() =>
        AdditionalDate(identifier, displayName, Columns.Of(column));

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
        Dimension(identifier, displayName, Columns.Of(column), type, labels);

    /// <summary>
    /// Declares a field marketers can group by, as a column named in text, for a field added to the class in the administration:
    /// <c>Dimension&lt;ContactInfo&gt;("Industry", "Industry", "ContactIndustry")</c>.
    /// </summary>
    /// <typeparam name="TInfo">The Info class, declared with From, a join or Reads.</typeparam>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="column">The name of the column grouped by.</param>
    /// <param name="type">The kind of its values.</param>
    /// <param name="labels">Maps a non-null raw value to the label shown; null to show values as they are. Runs after the query.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the column isn't a plain name or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder Dimension<TInfo>(string identifier, string displayName, string column,
        ReportDimensionType type = ReportDimensionType.Text, Func<object, string>? labels = null)
        where TInfo : BaseInfo =>
        Dimension(identifier, displayName, Columns.Of<TInfo>(column), type, labels);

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
        Measure(identifier, displayName, $"COUNT(DISTINCT {Columns.Of(column)})", ReportFormat.Number, additive: false, zeroWhenEmpty: true);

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
        Measure(identifier, displayName, $"SUM({Columns.Of(column)})", format);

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
        Measure(identifier, displayName, $"AVG(CAST({Columns.Of(column)} AS decimal(38, 6)))", format, additive: false);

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
        FilterBy(filter, Columns.Of(column));

    /// <summary>
    /// Says that less is better for the measure declared just before, such as a bounce rate: a Number tile then shows a decrease in green and an
    /// increase in red.
    /// </summary>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the field declared just before isn't a measure.</exception>
    public SqlReportDataSourceBuilder LowerIsBetter()
    {
        inner.PreferLowerLastMeasure();
        return this;
    }

    /// <summary>
    /// Sets what a tile without data suggests, in place of a longer range. For a source that leaves data out by a rule of its own, so that a
    /// longer range may not help.
    /// </summary>
    /// <param name="hint">A plain text of a sentence or two, or a <c>{$key$}</c> of a localized one.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the hint is empty.</exception>
    public SqlReportDataSourceBuilder EmptyHint(string hint)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hint);
        inner.EmptyHint = hint;
        return this;
    }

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
        LinksTo(filter, Columns.Of(filterValue));

    /// <summary>
    /// Lets editors add the dimension declared just before as a filter of their dashboard, on its General page:
    /// <c>.Dimension("Team", "Team", "t.TeamName").OffersFilter("Acme.Team", "t.TeamCode")</c>. No filter class and no <c>FilterBy</c> is needed: the
    /// choices are the values in the data of the dashboard's tiles, and the library narrows the queries. Dimensions of several data sources that
    /// offer the same identifier are one filter. Everyone who can open the dashboard can read the choices, so don't offer names of people.
    /// </summary>
    /// <param name="filter">The filter's identifier, a code name of your own; not that of a registered filter, which takes <see cref="LinksTo(string, string)"/>.</param>
    /// <param name="filterValue">The expression of the filter's value for each group, such as a code name; "(none)" stands for groups whose value is NULL or empty.</param>
    /// <param name="displayName">The filter's name, plain or a <c>{$key$}</c>; null for the dimension's. When several data sources offer the filter, one of their names is used.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the field declared just before isn't a dimension or stands for a filter already, or a text is empty.</exception>
    public SqlReportDataSourceBuilder OffersFilter(string filter, string filterValue, string? displayName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filterValue);
        inner.OfferLastDimension(filter, filterValue, displayName);
        return this;
    }

    /// <summary>Lets editors add the dimension declared just before as a filter of their dashboard, whose value is a column of a declared Info class.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From or a join.</typeparam>
    /// <param name="filter">The filter's identifier, a code name of your own; not that of a registered filter.</param>
    /// <param name="filterValue">The property holding the filter's value, such as <c>s =&gt; s.OrderStatusName</c>.</param>
    /// <param name="displayName">The filter's name, plain or a <c>{$key$}</c>; null for the dimension's.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the field declared just before isn't a dimension or stands for a filter already, a text is empty, the column isn't a property, or the class isn't declared.</exception>
    public SqlReportDataSourceBuilder OffersFilter<TInfo>(string filter, Expression<Func<TInfo, object?>> filterValue, string? displayName = null)
        where TInfo : BaseInfo, new() =>
        OffersFilter(filter, Columns.Of(filterValue), displayName);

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
        OnMap(Columns.Of(countryCode));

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
    /// <param name="zeroWhenEmpty">
    /// True when the value of nothing is 0, as with distinct counts, so a line shows 0 for days without data; false when there is no value then,
    /// as with averages and rates, so the line has a gap. Null for the same as <paramref name="additive"/>.
    /// </param>
    /// <returns>The builder.</returns>
    public SqlReportDataSourceBuilder Measure(string identifier, string displayName, string sql, ReportFormat format, bool additive = true,
        bool? zeroWhenEmpty = null)
    {
        inner.Add(new(identifier, displayName, ReportFieldKind.Measure, Format: format, Additive: additive, ZeroWhenEmpty: zeroWhenEmpty ?? additive, Sql: sql));
        return this;
    }

    /// <summary>
    /// Adds a column to the data source's detail rows, after its own: in the Rows view, behind a number, in exports and in emails. For extenders only, at
    /// most 5 for a data source; a data source gives its own in <see cref="ReportDataSource{TSettings}.GetRowColumns(TSettings, CancellationToken)"/>.
    /// Everyone who can see the data source's rows sees the column.
    /// </summary>
    /// <param name="identifier">The identifier a Rows view sorts by; it must differ from the data source's own row columns, so start it with a name of yours.</param>
    /// <param name="displayName">The column's header.</param>
    /// <param name="sql">The expression of the column's value in one row, for example <c>acmeState.StateDisplayName</c>; not an aggregate.</param>
    /// <param name="format">How its values show; null for <see cref="ReportFormat.Text"/>, which is for text and dates.</param>
    /// <param name="labels">Maps a non-null raw value of a text column to the text shown; null to show values as they are. Runs after the query.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="InvalidOperationException">When a data source calls it.</exception>
    public SqlReportDataSourceBuilder RowColumn(string identifier, string displayName, string sql, ReportFormat? format = null, Func<object, string>? labels = null)
    {
        if (!extending)
        {
            throw new InvalidOperationException("Only an extender can call RowColumn; a data source gives its row columns in GetRowColumns.");
        }

        inner.RowColumns.Add(new(new(identifier, displayName, format ?? ReportFormat.Text) { Labels = labels }, sql));
        return this;
    }

    /// <summary>Adds a column of a declared Info class to the data source's detail rows, as <see cref="RowColumn(string, string, string, ReportFormat?, Func{object, string}?)"/> does.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From, a join or Reads.</typeparam>
    /// <param name="identifier">The identifier a Rows view sorts by; it must differ from the data source's own row columns, so start it with a name of yours.</param>
    /// <param name="displayName">The column's header.</param>
    /// <param name="column">The property shown.</param>
    /// <param name="format">How its values show; null for <see cref="ReportFormat.Text"/>, which is for text and dates.</param>
    /// <param name="labels">Maps a non-null raw value of a text column to the text shown; null to show values as they are. Runs after the query.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the column isn't a property or the class isn't declared.</exception>
    /// <exception cref="InvalidOperationException">When a data source calls it.</exception>
    public SqlReportDataSourceBuilder RowColumn<TInfo>(string identifier, string displayName, Expression<Func<TInfo, object?>> column,
        ReportFormat? format = null, Func<object, string>? labels = null)
        where TInfo : BaseInfo, new() =>
        RowColumn(identifier, displayName, Columns.Of(column), format, labels);

    /// <summary>
    /// Offers the Rows view. Its columns come from <see cref="ReportDataSource{TSettings}.GetRowColumns(TSettings, CancellationToken)"/>, and
    /// each column's identifier must be a column name of the <c>FROM</c> clause.
    /// </summary>
    /// <returns>The builder.</returns>
    /// <exception cref="InvalidOperationException">When an extender calls it.</exception>
    public SqlReportDataSourceBuilder Rows()
    {
        RefuseWhileExtending(nameof(Rows));
        inner.Rows();
        return this;
    }

    /// <summary>
    /// Offers the detail rows only as the records behind a number, to people with the permissions of <see cref="RecordsPermissionAttribute"/>, and not
    /// as the Rows view, which everyone who sees the dashboard could read. Use it instead of <see cref="Rows"/> for names, email addresses and other
    /// personal data; the columns are given the same way.
    /// </summary>
    /// <returns>The builder.</returns>
    /// <exception cref="InvalidOperationException">When an extender calls it.</exception>
    public SqlReportDataSourceBuilder RecordsOnly()
    {
        RefuseWhileExtending(nameof(RecordsOnly));
        inner.RecordsOnly();
        return this;
    }

    /// <summary>
    /// Says which workspace a row belongs to, so that people see single records only of the workspaces they can view: in the Rows view, behind a number and
    /// in exports. Totals still count every row. <c>GetWorkspaces</c> must return the workspaces the tile reads. A row that belongs to none of the
    /// declared workspaces and channels shows only to people who can view them all.
    /// </summary>
    /// <param name="applicationType">The workspace-scoped application that owns the data, such as <c>typeof(FormsApplication)</c>.</param>
    /// <param name="sql">The expression of the workspace's ID, such as a column.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the expression is empty.</exception>
    /// <exception cref="InvalidOperationException">When an extender calls it.</exception>
    public SqlReportDataSourceBuilder InWorkspace(Type applicationType, string sql)
    {
        ArgumentNullException.ThrowIfNull(applicationType);
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        RefuseWhileExtending(nameof(InWorkspace));
        inner.Places.Add(new(applicationType, sql));
        return this;
    }

    /// <summary>
    /// Says which channel a row belongs to, so that people see single records only of the channels they can view: in the Rows view, behind a number and in
    /// exports. Totals still count every row. Either <c>GetWorkspaces</c> returns the channels the tile reads, or <see cref="RecordsPermissionAttribute"/> names a channel
    /// application, such as <c>EmailChannelApplication.IDENTIFIER</c>, for every channel of its type.
    /// </summary>
    /// <param name="sql">The expression of the channel's ID (<c>ChannelInfo.ChannelID</c>), such as a column.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the expression is empty.</exception>
    /// <exception cref="InvalidOperationException">When an extender calls it.</exception>
    public SqlReportDataSourceBuilder InChannel(string sql)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        RefuseWhileExtending(nameof(InChannel));
        inner.Places.Add(new(null, sql));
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
            throw new ArgumentException($"Join a table to {typeof(TFrom).Name} only after From.", nameof(fromColumn));
        }

        string left = Columns.Of(fromColumn);
        Columns.Add<TInfo>(alias);
        string right = Columns.Of(column);
        Add(() => $"{join} {TableName<TInfo>()} {alias} ON {right} = {left}");
        return this;
    }

    /// <summary>Reads the table name of an Info class from Kentico's class, which exists only once Kentico has started.</summary>
    /// <typeparam name="TInfo">The Info class.</typeparam>
    /// <returns>The table's name.</returns>
    private static string TableName<TInfo>()
        where TInfo : BaseInfo, new() => new TInfo().TypeInfo.ClassStructureInfo.TableName;

    /// <summary>Adds a part of the <c>FROM</c> clause, to the data source's own or, while an extender runs, after them.</summary>
    /// <param name="part">Writes the part.</param>
    private void Add(Func<string> part)
    {
        (extending ? joined : tables).Add(part);
        inner.SqlFrom = WriteFrom;
    }

    /// <summary>Writes the <c>FROM</c> clause: the data source's own tables, then what extenders joined.</summary>
    /// <param name="replacement">What the data source reads instead of its own tables for a tile's settings; null for its own tables.</param>
    /// <returns>The clause, without the keyword.</returns>
    private string WriteFrom(string? replacement) =>
        string.Join(" ", [.. replacement is null ? tables.Select(part => part()) : [replacement], .. joined.Select(part => part())]);

    /// <summary>Refuses what only the data source itself may declare.</summary>
    /// <param name="method">The method called.</param>
    /// <exception cref="InvalidOperationException">While an extender runs.</exception>
    private void RefuseWhileExtending(string method)
    {
        if (extending)
        {
            throw new InvalidOperationException($"An extender can't call {method}, which belongs to the data source; it can add joins, dimensions, measures, row columns and filters.");
        }
    }
}
