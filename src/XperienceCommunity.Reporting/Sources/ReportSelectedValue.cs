namespace XperienceCommunity.Reporting;

/// <summary>One condition of the records a user asks to see: a field has the value of the bar, slice, line or country they selected.</summary>
/// <param name="Identifier">The identifier of a dimension the source described.</param>
/// <param name="Value">
/// The value as text in the invariant culture, or null for records without a value. It comes from the browser, so pass it to other systems only as a
/// parameter, never as part of a query's text.
/// </param>
public sealed record ReportSelectedValue(string Identifier, string? Value);
