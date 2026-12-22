namespace XperienceCommunity.Reporting;

/// <summary>What <see cref="DashboardProvisioner.Ensure"/> did.</summary>
/// <param name="DashboardId">The ID of the dashboard with the definition's code name.</param>
/// <param name="Created">True when the dashboard was created; false when it already existed and nothing was written.</param>
public sealed record DashboardProvisionResult(int DashboardId, bool Created);
