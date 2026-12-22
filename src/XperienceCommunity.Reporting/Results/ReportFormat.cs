namespace XperienceCommunity.Reporting;

/// <summary>How the dashboard shows a result's values: as numbers, percentages, durations, amounts of a currency, or (table columns only) text.</summary>
public sealed record ReportFormat
{
    /// <summary>Creates a format.</summary>
    /// <param name="kind">How values show.</param>
    /// <param name="currencyCode">The ISO 4217 code of <see cref="ReportFormatKind.Currency"/>; null for other kinds.</param>
    private ReportFormat(ReportFormatKind kind, string? currencyCode)
    {
        Kind = kind;
        CurrencyCode = currencyCode;
    }

    /// <summary>Gets plain numbers.</summary>
    public static ReportFormat Number { get; } = new(ReportFormatKind.Number, null);

    /// <summary>Gets fractions shown as percentages: 0.25 shows as 25 %.</summary>
    public static ReportFormat Percent { get; } = new(ReportFormatKind.Percent, null);

    /// <summary>Gets numbers of seconds shown as durations.</summary>
    public static ReportFormat Duration { get; } = new(ReportFormatKind.Duration, null);

    /// <summary>Gets amounts in the currency of the store, for measures described before the options are known; <see cref="InCurrency"/> gives the format to show.</summary>
    internal static ReportFormat SiteCurrency { get; } = new(ReportFormatKind.Currency, null);

    /// <summary>Gets plain text, for table columns only.</summary>
    public static ReportFormat Text { get; } = new(ReportFormatKind.Text, null);

    /// <summary>Gets how values show.</summary>
    public ReportFormatKind Kind { get; }

    /// <summary>Gets the upper-case ISO 4217 code of a currency format; null for other kinds.</summary>
    public string? CurrencyCode { get; }

    /// <summary>Gives amounts of one currency.</summary>
    /// <param name="currencyCode">The ISO 4217 code, three letters, for example <c>USD</c>; case-insensitive.</param>
    /// <returns>The format.</returns>
    /// <exception cref="ArgumentException">When the code is not three ASCII letters.</exception>
    public static ReportFormat Currency(string currencyCode)
    {
        if (currencyCode is not { Length: 3 } || !currencyCode.All(char.IsAsciiLetter))
        {
            throw new ArgumentException("A currency code is three letters, for example USD.", nameof(currencyCode));
        }

        return new(ReportFormatKind.Currency, currencyCode.ToUpperInvariant());
    }

    /// <summary>Fills in the site's currency.</summary>
    /// <param name="currencyCode">The site's ISO 4217 code; null when it has none.</param>
    /// <returns>Amounts of that currency for <see cref="SiteCurrency"/>, or plain numbers without one; any other format as it is.</returns>
    internal ReportFormat InCurrency(string? currencyCode) => this != SiteCurrency ? this : currencyCode is null ? Number : Currency(currencyCode);
}
