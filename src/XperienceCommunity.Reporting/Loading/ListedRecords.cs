namespace XperienceCommunity.Reporting.Loading;

/// <summary>The records behind something a tile shows.</summary>
/// <param name="Result">The records as a table, or why there are none.</param>
/// <param name="Count">Counts them, which asks the data source again; null for a widget, which lists what it likes.</param>
internal sealed record ListedRecords(ReportResult Result, Func<Task<RecordsCount>>? Count);
