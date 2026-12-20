using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>The columns of a stored tile that loading it reads.</summary>
/// <param name="DashboardId">The ID of the dashboard the tile belongs to.</param>
/// <param name="Kind">Whether the tile shows a data source or a widget.</param>
/// <param name="ComponentIdentifier">The identifier of the tile's data source or widget, which may no longer be registered.</param>
/// <param name="View">A data source tile's view JSON; null or empty for a widget or a tile never configured.</param>
/// <param name="Properties">The settings or properties JSON; null or empty when the tile was never configured.</param>
internal sealed record StoredTile(int DashboardId, ReportComponentKind Kind, string ComponentIdentifier, string? View, string? Properties);
