namespace XperienceCommunity.Reporting.Loading;

/// <summary>What a tile shows after a load.</summary>
internal enum TileState
{
    /// <summary>The widget's result.</summary>
    Loaded,

    /// <summary>The tile doesn't exist on this dashboard; nothing more is said.</summary>
    NotFound,

    /// <summary>The tile's widget is no longer registered.</summary>
    WidgetUnavailable,

    /// <summary>The user lacks the widget's permission; no data was loaded.</summary>
    NoPermission,

    /// <summary>The range or a filter value was refused.</summary>
    InvalidRequest,

    /// <summary>The tile's settings can't be read; shown to users who can edit the dashboard.</summary>
    NeedsConfiguration,

    /// <summary>The load failed, timed out or returned a result over its limits.</summary>
    Error,
}
