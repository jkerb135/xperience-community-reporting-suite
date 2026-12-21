namespace XperienceCommunity.Reporting.Loading;

/// <summary>A stored dashboard without its tiles.</summary>
/// <param name="Id">The dashboard's ID.</param>
/// <param name="CodeName">The code name.</param>
/// <param name="DisplayName">The name shown to admin users.</param>
/// <param name="DefaultRangeDays">The date range, in days, the dashboard opens with.</param>
/// <param name="WorkspaceId">The workspace it belongs to; null when it is shared with everyone who can open the application.</param>
/// <param name="ViewsOnly">Whether only the people of its views can open it, besides administrators. Being in a view then opens the view's tiles without the access their data needs.</param>
internal sealed record StoredDashboard(int Id, string CodeName, string DisplayName, int DefaultRangeDays, int? WorkspaceId = null, bool ViewsOnly = false);
