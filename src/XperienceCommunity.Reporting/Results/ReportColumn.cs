namespace XperienceCommunity.Reporting;

/// <summary>One detail column a data source offers for the Rows view.</summary>
/// <param name="Identifier">The column's identifier; for an <see cref="SqlReportDataSource{TSettings}"/>, the name of a column of its table; for a <see cref="RowReportDataSource{TRow, TSettings}"/>, one its description declared.</param>
/// <param name="DisplayName">The column header: plain text, or a localization expression such as <c>{$acme.reports.visits$}</c>.</param>
/// <param name="Format">How the column's values show; <see cref="ReportFormat.Text"/> for text and dates. Users see a <see cref="DateTime"/> in their own time zone, and only the days in a column without times.</param>
public sealed record ReportColumn(string Identifier, string DisplayName, ReportFormat Format)
{
    /// <summary>Gets the function that gives the text to show for a value that isn't null, such as the name of a status stored as a number; null to show text columns as they are.</summary>
    public Func<object, string>? Labels { get; init; }
}
