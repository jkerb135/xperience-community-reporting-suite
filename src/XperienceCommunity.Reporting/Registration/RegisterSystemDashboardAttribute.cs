using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Registers a dashboard that comes with a site's or package's code: the library creates it when the site starts and it is missing, and nobody can
/// delete it in the administration. Put it on an assembly marked <c>[assembly: AssemblyDiscoverable]</c>. Without the registration, for example
/// after the package is uninstalled, the dashboard stays and is an ordinary one that can be deleted.
/// </summary>
/// <typeparam name="TDashboard">The class that defines the dashboard: a concrete <see cref="SystemDashboard"/>.</typeparam>
/// <param name="codeName">The dashboard's code name, the same as in its definition, for example <c>Acme.Overview</c>.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class RegisterSystemDashboardAttribute<TDashboard>(string codeName) : Attribute, ISystemDashboardAttribute
    where TDashboard : SystemDashboard
{
    /// <summary>Gets the dashboard's code name.</summary>
    public string CodeName { get; } = codeName;

    /// <inheritdoc />
    Type ISystemDashboardAttribute.DashboardType => typeof(TDashboard);
}
