using System.ComponentModel.DataAnnotations;

using XperienceCommunity.Reporting.BuiltIn;

namespace XperienceCommunity.Reporting;

/// <summary>Limits of report tile loading and exporting, the switches for emailed reports and the first dashboard, the data sources offered and the ready-made tiles, set through <c>AddXperienceReporting</c> and validated when the host starts.</summary>
public sealed class ReportingOptions
{
    /// <summary>The data sources over optional features of Kentico that no <c>Include</c> method turned on yet.</summary>
    private readonly HashSet<string> notIncluded = new(StringComparer.OrdinalIgnoreCase)
    {
        OrdersSource.Identifier, ProductsSoldSource.Identifier, EmailsSource.Identifier, MembersSource.Identifier,
    };

    /// <summary>What <see cref="Exclude"/> took out; kept apart, so an <c>Include</c> method called later doesn't bring it back.</summary>
    private readonly HashSet<string> excluded = new(StringComparer.OrdinalIgnoreCase);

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
    /// Gets or sets whether the site has the <b>Marketing overview</b> dashboard as a system dashboard, which is created when it is missing and can't be
    /// deleted; true by default. Turning it off doesn't delete the dashboard, but lets people delete it.
    /// </summary>
    public bool CreateFirstDashboard { get; set; } = true;

    /// <summary>
    /// Gets the tiles the <b>Add tile</b> dialog offers ready-made, in its order; starts with those of the library. Add your own, or remove any.
    /// Those of a data source that isn't included, such as <b>Orders</b> without <see cref="IncludeDigitalCommerce"/>, are in the list but not offered.
    /// The host doesn't start when one can't be added to a dashboard; the message lists every problem.
    /// </summary>
    public IList<ReadyMadeTile> ReadyMadeTiles { get; } = [.. BuiltInTiles.All];

    /// <summary>Gets the currency of the store as an ISO 4217 code; null, which shows amounts as plain numbers, until <see cref="IncludeDigitalCommerce"/> sets it.</summary>
    internal string? CurrencyCode { get; private set; }

    /// <summary>
    /// Offers the <b>Orders</b> and <b>Products sold</b> data sources and their ready-made tiles, for a site with a store. Without it nobody can add
    /// such a tile; tiles already on a dashboard still work.
    /// </summary>
    /// <param name="currencyCode">
    /// The currency amounts show in: an ISO 4217 code, for example <c>USD</c>. Xperience stores amounts without a currency, so nothing is converted.
    /// </param>
    /// <returns>The same options, for chaining.</returns>
    /// <exception cref="ArgumentException">When the code isn't three letters; the host doesn't start.</exception>
    public ReportingOptions IncludeDigitalCommerce(string currencyCode)
    {
        CurrencyCode = ReportFormat.Currency(currencyCode).CurrencyCode;
        return Include(OrdersSource.Identifier, ProductsSoldSource.Identifier);
    }

    /// <summary>
    /// Offers the <b>Emails</b> data source and its ready-made tiles, for a site that sends marketing emails. Without it nobody can add such a tile;
    /// tiles already on a dashboard still work.
    /// </summary>
    /// <returns>The same options, for chaining.</returns>
    public ReportingOptions IncludeEmailMarketing() => Include(EmailsSource.Identifier);

    /// <summary>
    /// Offers the <b>Members</b> data source and its ready-made tiles, for a site where people can register. Without it nobody can add such a tile;
    /// tiles already on a dashboard still work.
    /// </summary>
    /// <returns>The same options, for chaining.</returns>
    public ReportingOptions IncludeMembers() => Include(MembersSource.Identifier);

    /// <summary>
    /// Takes data sources or widgets, of the library or of a package, out of what new tiles can use, with their ready-made tiles. Tiles already on a dashboard still work.
    /// The host doesn't start when one isn't registered.
    /// </summary>
    /// <param name="componentIdentifiers">Their identifiers, for example <c>XperienceReporting.Activities</c>.</param>
    /// <returns>The same options, for chaining.</returns>
    public ReportingOptions Exclude(params string[] componentIdentifiers)
    {
        excluded.UnionWith(componentIdentifiers);
        return this;
    }

    /// <summary>Tells whether new tiles may use a data source or widget on this site.</summary>
    /// <param name="componentIdentifier">Its identifier.</param>
    /// <returns>False for a data source of the library whose <c>Include</c> method wasn't called, and for what <see cref="Exclude"/> took out.</returns>
    internal bool IsIncluded(string componentIdentifier) => !notIncluded.Contains(componentIdentifier) && !excluded.Contains(componentIdentifier);

    /// <summary>Gets the identifiers <see cref="Exclude"/> took out, to check them.</summary>
    internal IReadOnlyCollection<string> Excluded => excluded;

    /// <summary>Turns data sources on.</summary>
    /// <param name="identifiers">Their identifiers.</param>
    /// <returns>The same options.</returns>
    private ReportingOptions Include(params string[] identifiers)
    {
        notIncluded.ExceptWith(identifiers);
        return this;
    }
}
