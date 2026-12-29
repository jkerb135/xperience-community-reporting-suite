namespace XperienceCommunity.Reporting.Loading;

/// <summary>What one tile load gives the dashboard page to send to the client.</summary>
/// <param name="State">What the tile shows.</param>
/// <param name="Result">The widget's result when <paramref name="State"/> is <see cref="TileState.Loaded"/>; otherwise null.</param>
/// <param name="Message">Plain text for the tile in any other state; null when loaded.</param>
/// <param name="ComponentIdentifier">The missing data source's or widget's identifier for users who can edit the dashboard; otherwise null.</param>
internal sealed record TileOutcome(TileState State, ReportResult? Result, string? Message, string? ComponentIdentifier = null)
{
    /// <summary>Gets whether single records were left out because the person may not see them.</summary>
    public bool IsFiltered { get; init; }

    /// <summary>Gets whether the site's test traffic rule applies to the result.</summary>
    public bool LeavesOutTestTraffic { get; init; }

    /// <summary>Gets how many records there are when some may be left out; null when nothing is left out or they couldn't be counted.</summary>
    public RecordsCount? Count { get; init; }

    /// <summary>Gets the outcome of a tile that isn't on the dashboard, or that the user may not see.</summary>
    public static TileOutcome NotFound => new(TileState.NotFound, null, ReportingText.Get("tile.missing"));

    /// <summary>Gets the outcome of a data source or widget that doesn't work with the site's contact model.</summary>
    public static TileOutcome NotAvailable => new(TileState.NotAvailable, null, ReportingText.Get("tile.notavailable"));

    /// <summary>Gets the outcome of a tile whose settings or view can't be used, for users who can edit the dashboard.</summary>
    public static TileOutcome NeedsConfiguration => new(TileState.NeedsConfiguration, null, ReportingText.Get("tile.configure"));

    /// <summary>Gets the same outcome for people who can't edit the dashboard. Names nothing of the settings.</summary>
    public static TileOutcome NotConfigured => new(TileState.NeedsConfiguration, null, ReportingText.Get("tile.notconfigured"));

    /// <summary>Gets the outcome of a failed load.</summary>
    public static TileOutcome Error => new(TileState.Error, null, ReportingText.Get("tile.failed"));

    /// <summary>Gives the outcome of a successful load.</summary>
    /// <param name="result">The widget's result.</param>
    /// <param name="isFiltered">Whether single records were left out because the person may not see them.</param>
    /// <returns>The outcome.</returns>
    public static TileOutcome Loaded(ReportResult result, bool isFiltered = false) => new(TileState.Loaded, result, null) { IsFiltered = isFiltered };

    /// <summary>Gives the outcome of a tile whose data source or widget is no longer registered.</summary>
    /// <param name="identifier">The stored identifier, or null to hide it from users who can't remove the tile.</param>
    /// <returns>The outcome.</returns>
    public static TileOutcome Unregistered(string? identifier) => new(TileState.Unregistered, null, ReportingText.Get("tile.unregistered"), identifier);

    /// <summary>Gives the outcome of a refused range or filter value.</summary>
    /// <param name="message">Why the request was refused; names no stored data.</param>
    /// <returns>The outcome.</returns>
    public static TileOutcome InvalidRequest(string message) => new(TileState.InvalidRequest, null, message);
}
