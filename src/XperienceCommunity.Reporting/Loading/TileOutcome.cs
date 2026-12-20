namespace XperienceCommunity.Reporting.Loading;

/// <summary>What one tile load gives the dashboard page to send to the client.</summary>
/// <param name="State">What the tile shows.</param>
/// <param name="Result">The widget's result when <paramref name="State"/> is <see cref="TileState.Loaded"/>; otherwise null.</param>
/// <param name="Message">Plain text for the tile in any other state; null when loaded.</param>
/// <param name="ComponentIdentifier">The missing data source's or widget's identifier for users who can edit the dashboard; otherwise null.</param>
internal sealed record TileOutcome(TileState State, ReportResult? Result, string? Message, string? ComponentIdentifier = null)
{
    /// <summary>Gets the outcome of a tile that isn't on the dashboard.</summary>
    public static TileOutcome NotFound { get; } = new(TileState.NotFound, null, "This tile doesn't exist.");

    /// <summary>Gets the outcome of a data source or widget that doesn't work with the site's contact model.</summary>
    public static TileOutcome NotAvailable { get; } = new(TileState.NotAvailable, null, "Not available with this site's marketing setup.");

    /// <summary>Gets the outcome of a user without the data source's or widget's permission.</summary>
    public static TileOutcome NoPermission { get; } = new(TileState.NoPermission, null, "You don't have permission to see this report.");

    /// <summary>Gets the outcome of a tile whose settings or view can't be used, for users who can edit the dashboard.</summary>
    public static TileOutcome NeedsConfiguration { get; } = new(TileState.NeedsConfiguration, null, "Configure this tile.");

    /// <summary>Gets the outcome of a failed load.</summary>
    public static TileOutcome Error { get; } = new(TileState.Error, null, "This report couldn't be loaded.");

    /// <summary>Gives the outcome of a successful load.</summary>
    /// <param name="result">The widget's result.</param>
    /// <returns>The outcome.</returns>
    public static TileOutcome Loaded(ReportResult result) => new(TileState.Loaded, result, null);

    /// <summary>Gives the outcome of a tile whose data source or widget is no longer registered.</summary>
    /// <param name="identifier">The stored identifier, or null to hide it from users who can't remove the tile.</param>
    /// <returns>The outcome.</returns>
    public static TileOutcome Unregistered(string? identifier) => new(TileState.Unregistered, null, "This data source or widget is no longer available.", identifier);

    /// <summary>Gives the outcome of a refused range or filter value.</summary>
    /// <param name="message">Why the request was refused; names no stored data.</param>
    /// <returns>The outcome.</returns>
    public static TileOutcome InvalidRequest(string message) => new(TileState.InvalidRequest, null, message);
}
