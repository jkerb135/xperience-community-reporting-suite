namespace XperienceCommunity.Reporting;

/// <summary>One detail column a data source offers for the Rows view.</summary>
/// <param name="Identifier">The column's identifier; for an <see cref="SqlReportDataSource{TSettings}"/>, the name of a column of its table.</param>
/// <param name="DisplayName">The column header; plain text.</param>
/// <param name="Format">How the column's values show; <see cref="ReportFormat.Text"/> for text and dates.</param>
public sealed record ReportColumn(string Identifier, string DisplayName, ReportFormat Format)
{
    /// <summary>
    /// Gets whether the column holds personal data, which only users with the personal data permissions may see and export. True by default:
    /// set it to false only for columns that can't identify a person.
    /// </summary>
    public bool IsPersonalData { get; init; } = true;
}
