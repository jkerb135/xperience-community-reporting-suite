namespace XperienceCommunity.Reporting;

/// <summary>
/// Defines a dashboard that comes with a site's or package's code. Register it with <see cref="RegisterSystemDashboardAttribute{TDashboard}"/>.
/// Created through dependency injection, so the constructor can take services. People can edit, move, share and clone the dashboard, but not delete it.
/// </summary>
public abstract class SystemDashboard
{
    /// <summary>
    /// Defines the dashboard. Called when the site starts and the dashboard is missing, and when someone resets it to the original. A dashboard that
    /// exists isn't changed by a new definition until someone resets it.
    /// </summary>
    /// <returns>The dashboard, with the code name it is registered under.</returns>
    public abstract DashboardDefinition Define();
}
