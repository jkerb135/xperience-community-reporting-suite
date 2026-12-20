namespace XperienceCommunity.Reporting.Loading;

/// <summary>What a tile shows after a load.</summary>
internal enum TileState
{
    /// <summary>The widget's result.</summary>
    Loaded,

    /// <summary>The tile doesn't exist on this dashboard; nothing more is said.</summary>
    NotFound,

    /// <summary>The tile's data source or widget is no longer registered.</summary>
    Unregistered,

    /// <summary>The tile's data source or widget doesn't work with the site's contact model (Customer Data Platform on or off); nothing was queried.</summary>
    NotAvailable,

    /// <summary>The user lacks the data source's or widget's permission; no data was loaded.</summary>
    NoPermission,

    /// <summary>The range or a filter value was refused.</summary>
    InvalidRequest,

    /// <summary>The tile's settings or view can't be read or no longer fit its data source; shown to users who can edit the dashboard.</summary>
    NeedsConfiguration,

    /// <summary>The load failed, timed out or returned a result over its limits.</summary>
    Error,
}
