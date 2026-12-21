namespace XperienceCommunity.Reporting.Loading;

/// <summary>A stored dashboard without its tiles.</summary>
/// <param name="Id">The dashboard's ID.</param>
/// <param name="CodeName">The code name.</param>
/// <param name="DisplayName">The name shown to admin users.</param>
/// <param name="DefaultRangeDays">The date range, in days, the dashboard opens with.</param>
internal sealed record StoredDashboard(int Id, string CodeName, string DisplayName, int DefaultRangeDays);
