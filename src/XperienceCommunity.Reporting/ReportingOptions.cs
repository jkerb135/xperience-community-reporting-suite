using System.ComponentModel.DataAnnotations;

using XperienceCommunity.Reporting.BuiltIn;

namespace XperienceCommunity.Reporting;

/// <summary>Limits of report tile loading and exporting, the switch for emailed reports, the store's currency and the ready-made tiles, set through <c>AddXperienceReporting</c> and validated when the host starts.</summary>
public sealed class ReportingOptions
{
    /// <summary>Gets or sets how long one tile's load may run before the tile shows an error: 1 second to 5 minutes, 30 seconds by default.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:05:00", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public TimeSpan TileTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Gets or sets the most days a tile's date range may span, both ends included: 1 to 3,650, 366 by default.</summary>
    [Range(1, 3650)]
    public int MaxRangeDays { get; set; } = 366;

    /// <summary>Gets or sets the most rows one exported file may hold; data with more is refused, never cut. 1 to 500,000, 50,000 by default.</summary>
    [Range(1, 500_000)]
    public int MaxExportRows { get; set; } = 50_000;

    /// <summary>
    /// Gets or sets whether dashboards are sent by email to the people who subscribed to them; false by default. Turn it on in production only:
    /// a copy of the production database holds every subscription, and a test site that has one would send real people email.
    /// </summary>
    public bool EmailReports { get; set; }

    /// <summary>
    /// Gets or sets the currency the <b>Orders</b> and <b>Products sold</b> data sources show amounts in: an ISO 4217 code, <c>USD</c> by default.
    /// Xperience stores amounts without a currency, so nothing is converted.
    /// </summary>
    [Required(ErrorMessage = "CurrencyCode is missing. Set three letters, for example USD.")]
    [RegularExpression("[A-Za-z]{3}", ErrorMessage = "CurrencyCode is three letters, for example USD.")]
    public string CurrencyCode { get; set; } = "USD";

    /// <summary>
    /// Gets the tiles the <b>Add tile</b> dialog offers ready-made, in its order; starts with those of the library. Add your own, or remove any.
    /// The host doesn't start when one can't be added to a dashboard; the message lists every problem.
    /// </summary>
    public IList<ReadyMadeTile> ReadyMadeTiles { get; } = [.. BuiltInTiles.All];
}
