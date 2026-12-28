using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Collects what a <see cref="RowReportDataSource{TRow, TSettings}"/> offers, each field with a function that reads it from a row. The names
/// are those of <see cref="SqlReportDataSourceBuilder"/>. Extension methods on this class can add your own shorthands, for example a measure
/// that several sources share.
/// </summary>
/// <typeparam name="TRow">The class of a row.</typeparam>
public sealed class RowReportDataSourceBuilder<TRow>
{
    private readonly ReportDataSourceBuilder inner;

    /// <summary>Creates a builder that declares into a source's description.</summary>
    /// <param name="inner">The description being built.</param>
    internal RowReportDataSourceBuilder(ReportDataSourceBuilder inner) => this.inner = inner.AppliesSelection();

    /// <summary>Gets how to read what was declared from the rows.</summary>
    internal RowPlan<TRow> Plan { get; } = new();

    /// <summary>
    /// Declares the date the range filters on. The library leaves out rows outside the range, and rows without a date. A source without a
    /// time dimension ignores the range.
    /// </summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="date">Reads the date from a row: a <see cref="DateOnly"/>, or a <see cref="DateTime"/> in the server's time zone, or a <see cref="DateTimeOffset"/>.</param>
    /// <returns>The builder.</returns>
    public RowReportDataSourceBuilder<TRow> TimeDimension(string identifier, string displayName, Func<TRow, object?> date)
    {
        ArgumentNullException.ThrowIfNull(date);
        inner.TimeDimension(identifier, displayName);
        Plan.Time = identifier;
        Plan.Dates[identifier] = date;
        return this;
    }

    /// <summary>
    /// Declares a date a tile can follow instead of the time dimension. The library leaves out rows outside the range by the date the tile
    /// picked, so a <c>Load</c> that asks another system for a range must ask by <see cref="ReportContext.Date"/>.
    /// </summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="date">Reads the date from a row, as for <see cref="TimeDimension"/>.</param>
    /// <returns>The builder.</returns>
    public RowReportDataSourceBuilder<TRow> AdditionalDate(string identifier, string displayName, Func<TRow, object?> date)
    {
        ArgumentNullException.ThrowIfNull(date);
        inner.AdditionalDate(identifier, displayName);
        Plan.Dates[identifier] = date;
        return this;
    }

    /// <summary>Declares a field marketers can group by. Texts that differ only in case are one group, and null shows as "(none)".</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="value">Reads or computes the value from a row; every value has the same type.</param>
    /// <param name="type">The kind of its values.</param>
    /// <param name="labels">Maps a non-null value to the label shown; null to show values as they are. Runs after grouping, so two values with the same label stay two groups.</param>
    /// <returns>The builder.</returns>
    public RowReportDataSourceBuilder<TRow> Dimension(string identifier, string displayName, Func<TRow, object?> value,
        ReportDimensionType type = ReportDimensionType.Text, Func<object, string>? labels = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        inner.Dimension(identifier, displayName, type, labels);
        Plan.Groups[identifier] = value;
        return this;
    }

    /// <summary>
    /// Makes the dimension declared just before stand for a dashboard filter the source reads, so clicking its bar, slice or line sets that
    /// filter: <c>.Dimension("Country", "Country", r =&gt; r.CountryName).LinksTo(ReportingFilters.Country, r =&gt; r.CountryCodeName)</c>.
    /// </summary>
    /// <param name="filter">The filter's identifier; it must be one of the source's registered <c>Filters</c>.</param>
    /// <param name="filterValue">Reads the filter's value from a row, such as an ID; groups whose value is null get no link.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the field declared just before isn't a dimension, or the filter is empty.</exception>
    public RowReportDataSourceBuilder<TRow> LinksTo(string filter, Func<TRow, object?> filterValue)
    {
        ArgumentNullException.ThrowIfNull(filterValue);
        Plan.Groups[inner.LinkLastDimension(filter, sql: null).Identifier] = filterValue;
        return this;
    }

    /// <summary>
    /// Lets editors add the dimension declared just before as a filter of their dashboard, on its General page:
    /// <c>.Dimension("Team", "Team", r =&gt; r.TeamName).OffersFilter("Acme.Team", r =&gt; r.TeamCode)</c>. No filter class and no <c>FilterBy</c> is
    /// needed: the choices are the values in the data of the dashboard's tiles, and the library leaves out the other rows. Dimensions of several data
    /// sources that offer the same identifier are one filter. Everyone who can open the dashboard can read the choices, so don't offer names of people.
    /// </summary>
    /// <param name="filter">The filter's identifier, a code name of your own; not that of a registered filter, which takes <see cref="LinksTo"/>.</param>
    /// <param name="filterValue">Reads the filter's value from a row, such as a code name; "(none)" stands for rows whose value is null or empty.</param>
    /// <param name="displayName">The filter's name, plain or a <c>{$key$}</c>; null for the dimension's. When several data sources offer the filter, one of their names is used.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the field declared just before isn't a dimension or stands for a filter already, or a text is empty.</exception>
    public RowReportDataSourceBuilder<TRow> OffersFilter(string filter, Func<TRow, object?> filterValue, string? displayName = null)
    {
        ArgumentNullException.ThrowIfNull(filterValue);
        Plan.Groups[inner.OfferLastDimension(filter, sql: null, displayName).Identifier] = filterValue;
        Plan.Filters.Add((filter, (row, selected) => selected.Contains(ReportViews.FilterValue(filterValue(row)) ?? ReportViews.NoValue, StringComparer.OrdinalIgnoreCase)));
        return this;
    }

    /// <summary>Makes the dimension declared just before one a Map view can show, by giving each group's country.</summary>
    /// <param name="countryCode">Reads the ISO 3166-1 two-letter country code from a row; groups whose code is null or not two letters show under the map.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the field declared just before isn't a dimension.</exception>
    public RowReportDataSourceBuilder<TRow> OnMap(Func<TRow, string?> countryCode)
    {
        ArgumentNullException.ThrowIfNull(countryCode);
        Plan.Groups[inner.MapLastDimension(sql: null).Identifier] = countryCode;
        return this;
    }

    /// <summary>Declares a count of the rows, as a number whose groups add up.</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <returns>The builder.</returns>
    public RowReportDataSourceBuilder<TRow> Count(string identifier, string displayName) =>
        Measure(identifier, displayName, rows => rows.Count, ReportFormat.Number);

    /// <summary>Declares a count of the different values, such as people, as a number whose groups don't add up.</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="value">Reads the value whose different ones are counted; null isn't counted, and texts that differ only in case count once.</param>
    /// <returns>The builder.</returns>
    public RowReportDataSourceBuilder<TRow> CountDistinct(string identifier, string displayName, Func<TRow, object?> value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Measure(identifier, displayName,
            rows => rows.Select(value).OfType<object>().Select(found => found is string text ? text.ToUpperInvariant() : found).Distinct().Count(),
            ReportFormat.Number, additive: false, zeroWhenEmpty: true);
    }

    /// <summary>
    /// Declares the total of a value, whose groups add up. Use it only for what can be added: rows that hold users per day don't add up to
    /// users per month, because the same person can be in both.
    /// </summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="value">Reads the number from a row; null counts as nothing.</param>
    /// <param name="format">How its values show, for example <see cref="ReportFormat.Number"/> or an amount of money; not text.</param>
    /// <returns>The builder.</returns>
    public RowReportDataSourceBuilder<TRow> Sum(string identifier, string displayName, Func<TRow, decimal?> value, ReportFormat format)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Measure(identifier, displayName, rows => rows.Sum(value), format);
    }

    /// <summary>Declares the average of a value; groups don't add up.</summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="value">Reads the number from a row; rows where it is null are left out.</param>
    /// <param name="format">How its values show, for example <see cref="ReportFormat.Number"/> or an amount of money; not text.</param>
    /// <returns>The builder.</returns>
    public RowReportDataSourceBuilder<TRow> Average(string identifier, string displayName, Func<TRow, decimal?> value, ReportFormat format)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Measure(identifier, displayName, rows => rows.Average(value), format, additive: false);
    }

    /// <summary>
    /// Declares a value computed from all rows of a group, for what the other measures can't express, such as a rate:
    /// <c>.Measure("Rate", "Conversion rate", rows =&gt; rows.Sum(r =&gt; r.Visits) is var visits and &gt; 0 ? (decimal)rows.Sum(r =&gt; r.Orders) / visits : null, ReportFormat.Percent, additive: false)</c>.
    /// </summary>
    /// <param name="identifier">The identifier queries use.</param>
    /// <param name="displayName">The name marketers see.</param>
    /// <param name="compute">Computes the value from a group's rows; the list is empty when a view without groups finds nothing. Null means there is no value.</param>
    /// <param name="format">How its values show; not <see cref="ReportFormat.Text"/>.</param>
    /// <param name="additive">False when values of groups can't be summed, as with rates, averages and distinct counts.</param>
    /// <param name="zeroWhenEmpty">
    /// True when the value of nothing is 0, as with distinct counts, so a line shows 0 for days without data; false when there is no value then,
    /// as with averages and rates, so the line has a gap. Null for the same as <paramref name="additive"/>.
    /// </param>
    /// <returns>The builder.</returns>
    public RowReportDataSourceBuilder<TRow> Measure(string identifier, string displayName, Func<IReadOnlyList<TRow>, decimal?> compute, ReportFormat format, bool additive = true,
        bool? zeroWhenEmpty = null)
    {
        ArgumentNullException.ThrowIfNull(compute);
        inner.Measure(identifier, displayName, format, additive, zeroWhenEmpty);
        Plan.Measures[identifier] = compute;
        return this;
    }

    /// <summary>
    /// Keeps only the rows whose value equals one of those selected in a dashboard filter, ignoring case. Nothing is left out while the
    /// filter is at "All": <c>.FilterBy(ReportingFilters.Country, r =&gt; r.CountryCodeName)</c>.
    /// </summary>
    /// <param name="filter">The filter's identifier; it must be one of the source's registered <c>Filters</c>.</param>
    /// <param name="value">Reads the value the filter's values are compared with, such as an ID; a row where it is null is left out.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the filter is empty.</exception>
    public RowReportDataSourceBuilder<TRow> FilterBy(string filter, Func<TRow, object?> value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return FilterBy(filter, (row, selected) => ReportViews.FilterValue(value(row)) is { } own && selected.Contains(own, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Keeps only the rows your own rule matches with the values selected in a dashboard filter, for example a row that has several of the
    /// filter's values: <c>.FilterBy("Acme.Tag", (article, tags) =&gt; article.Tags.Any(tags.Contains))</c>.
    /// </summary>
    /// <param name="filter">The filter's identifier; it must be one of the source's registered <c>Filters</c>.</param>
    /// <param name="matches">Tells whether a row matches the selected values, of which there is at least one; not called while the filter is at "All".</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the filter is empty.</exception>
    public RowReportDataSourceBuilder<TRow> FilterBy(string filter, Func<TRow, IReadOnlyList<string>, bool> matches)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filter);
        ArgumentNullException.ThrowIfNull(matches);
        inner.FilterColumns.Add((filter, null));
        Plan.Filters.Add((filter, matches));
        return this;
    }

    /// <summary>Declares a detail column, which offers the Rows view: one line per row that <c>Load</c> returned, in range and matching the filters.</summary>
    /// <param name="identifier">The identifier queries use, unique among the columns, ignoring case.</param>
    /// <param name="displayName">The column header.</param>
    /// <param name="value">Reads the value from a row.</param>
    /// <param name="format">How its values show; null for text, which also fits dates.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException">When the identifier or header is empty, or the identifier is used by another column.</exception>
    public RowReportDataSourceBuilder<TRow> Column(string identifier, string displayName, Func<TRow, object?> value, ReportFormat? format = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(value);
        if (Plan.Columns.Exists(column => string.Equals(column.Column.Identifier, identifier, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException($"The column '{identifier}' is declared more than once.", nameof(identifier));
        }

        inner.Rows();
        Plan.Columns.Add((new ReportColumn(identifier, displayName, format ?? ReportFormat.Text), value));
        return this;
    }

    /// <summary>
    /// Offers the detail columns only for the records behind a number, to people with the permissions of <see cref="RecordsPermissionAttribute"/>, and
    /// not as the Rows view, which everyone who sees the dashboard could read. Use it when a column holds names, email addresses or other personal data.
    /// </summary>
    /// <returns>The builder.</returns>
    public RowReportDataSourceBuilder<TRow> RecordsOnly()
    {
        inner.RecordsOnly();
        return this;
    }

    /// <summary>
    /// Says which workspace a row belongs to, so that people see single records only of the workspaces they can view: in the Rows view, behind a number and
    /// in exports. Totals still count every row. <c>GetWorkspaces</c> must return the workspaces the tile reads. A row that belongs to none of the
    /// declared workspaces and channels shows only to people who can view them all.
    /// </summary>
    /// <param name="applicationType">The workspace-scoped application that owns the data, such as <c>typeof(FormsApplication)</c>.</param>
    /// <param name="workspaceId">Reads the workspace's ID from a row; null when it has none.</param>
    /// <returns>The builder.</returns>
    public RowReportDataSourceBuilder<TRow> InWorkspace(Type applicationType, Func<TRow, int?> workspaceId)
    {
        ArgumentNullException.ThrowIfNull(applicationType);
        return AddPlace(new(applicationType, null), workspaceId);
    }

    /// <summary>
    /// Says which channel a row belongs to, so that people see single records only of the channels they can view: in the Rows view, behind a number and in
    /// exports. Totals still count every row. Either <c>GetWorkspaces</c> returns the channels the tile reads, or <see cref="RecordsPermissionAttribute"/> names a channel
    /// application, such as <c>EmailChannelApplication.IDENTIFIER</c>, for every channel of its type.
    /// </summary>
    /// <param name="channelId">Reads the channel's ID (<c>ChannelInfo.ChannelID</c>) from a row; null when it has none.</param>
    /// <returns>The builder.</returns>
    public RowReportDataSourceBuilder<TRow> InChannel(Func<TRow, int?> channelId) => AddPlace(new(null, null), channelId);

    /// <summary>Declares a workspace or channel.</summary>
    /// <param name="field">What it names.</param>
    /// <param name="id">Reads its ID from a row.</param>
    /// <returns>The builder.</returns>
    private RowReportDataSourceBuilder<TRow> AddPlace(ReportPlaceField field, Func<TRow, int?> id)
    {
        ArgumentNullException.ThrowIfNull(id);
        inner.Places.Add(field);
        Plan.Places.Add((field, id));
        return this;
    }
}
