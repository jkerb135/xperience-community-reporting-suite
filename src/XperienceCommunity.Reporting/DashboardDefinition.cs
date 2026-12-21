using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting;

/// <summary>A dashboard to create in code with <see cref="DashboardProvisioner"/>.</summary>
/// <param name="CodeName">The code name that identifies the dashboard, for example "Acme.Marketing"; a dashboard that already has it is never changed.</param>
/// <param name="DisplayName">The name shown to admin users; required, at most <see cref="DashboardInfo.DisplayNameMaxLength"/> characters.</param>
/// <param name="Tiles">The tiles; may be empty.</param>
public sealed record DashboardDefinition(string CodeName, string DisplayName, IReadOnlyList<TileDefinition> Tiles)
{
    /// <summary>Gets the date range, in days, the dashboard opens with: 7, 30 or 90.</summary>
    public int DefaultRangeDays { get; init; } = DashboardInfo.DefaultRangeDays;
}
