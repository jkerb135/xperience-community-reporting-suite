namespace XperienceCommunity.Reporting.Loading;

/// <summary>The columns of a stored tile that loading it reads.</summary>
/// <param name="DashboardId">The ID of the dashboard the tile belongs to.</param>
/// <param name="WidgetIdentifier">The identifier of the tile's widget, which may no longer be registered.</param>
/// <param name="Properties">The settings JSON; null or empty when the tile was never configured.</param>
internal sealed record StoredTile(int DashboardId, string WidgetIdentifier, string? Properties);
