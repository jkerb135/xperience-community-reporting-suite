namespace XperienceCommunity.Reporting;

/// <summary>The order a <see cref="ReportQuery"/> asks for.</summary>
/// <param name="Identifier">The field or column to sort by; always one of the query's result columns.</param>
/// <param name="Descending">True for largest first.</param>
public sealed record ReportSort(string Identifier, bool Descending);
