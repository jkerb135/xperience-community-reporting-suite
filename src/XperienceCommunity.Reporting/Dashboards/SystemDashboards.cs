using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting;

/// <summary>Creates and resets the dashboards that come with the running site's code, and tells them from ordinary ones.</summary>
/// <param name="registry">The registered system dashboards.</param>
/// <param name="options">Tells whether the library's own dashboard is one of them.</param>
/// <param name="services">Creates the classes that define the dashboards.</param>
/// <param name="provisioner">Writes the dashboards.</param>
/// <param name="store">Tells which dashboards exist.</param>
/// <param name="logger">Receives the dashboards that can't be written.</param>
internal sealed partial class SystemDashboards(ReportRegistry registry, IOptions<ReportingOptions> options, IServiceProvider services,
    DashboardProvisioner provisioner, ITileStore store, ILogger<SystemDashboards> logger)
{
    /// <summary>Tells whether a dashboard comes with the running site's code.</summary>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <returns>True when it does; false once its registration is gone.</returns>
    public bool Contains(string codeName) => Find(codeName) is not null;

    /// <summary>
    /// Creates the system dashboards that don't exist, and leaves the others as they are. Writes to the database. One that can't be created is
    /// logged with its class, and doesn't stop the others.
    /// </summary>
    /// <param name="cancellationToken">Cancels the reads and writes.</param>
    /// <returns>A task that completes when every dashboard was handled.</returns>
    public async Task CreateMissing(CancellationToken cancellationToken)
    {
        foreach (var registration in registry.SystemDashboards.Where(IsOn))
        {
            // Checked before the class is created, so an existing dashboard costs one read.
            if (await store.FindDashboard(registration.CodeName, cancellationToken) is not null)
            {
                continue;
            }

            try
            {
                await provisioner.Ensure(Define(registration), cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Servers of a web farm start together, and the unique code name lets only one of them create the dashboard.
                if (await store.FindDashboard(registration.CodeName, cancellationToken) is null)
                {
                    WriteFailed(logger, exception, registration.CodeName, registration.DashboardType);
                }
            }
        }
    }

    /// <summary>
    /// Puts back the name, default range and tiles a system dashboard is defined with. Its workspace, audience, subscriptions, hidden filters and
    /// views stay; a view loses the tiles that are gone. Writes to the database.
    /// </summary>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <param name="cancellationToken">Cancels the reads and the write.</param>
    /// <returns>True when it was reset; false when it isn't a system dashboard or its definition can't be stored, which is logged.</returns>
    public async Task<bool> Reset(string codeName, CancellationToken cancellationToken)
    {
        if (Find(codeName) is not { } registration)
        {
            return false;
        }

        try
        {
            // Without a workspace in the definition the dashboard keeps the one it is in, so a reset never opens it to other people.
            await provisioner.Replace(Define(registration) with { Workspace = null }, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            WriteFailed(logger, exception, registration.CodeName, registration.DashboardType);
            return false;
        }
    }

    /// <summary>Finds the registration of a system dashboard of this site.</summary>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <returns>The registration; null for an ordinary dashboard.</returns>
    private SystemDashboardRegistration? Find(string codeName) => registry.FindSystemDashboard(codeName) is { } registration && IsOn(registration) ? registration : null;

    /// <summary>Tells whether the site wants a registered dashboard; only the library's own can be turned off.</summary>
    /// <param name="registration">The registration.</param>
    /// <returns>True when it does.</returns>
    private bool IsOn(SystemDashboardRegistration registration) => options.Value.CreateFirstDashboard || registration.DashboardType != typeof(FirstDashboard);

    /// <summary>Asks a dashboard's class for its definition.</summary>
    /// <param name="registration">The registration.</param>
    /// <returns>The definition, not checked further.</returns>
    /// <exception cref="InvalidOperationException">When the definition has another code name than the registration, so the dashboard would never be found again.</exception>
    private DashboardDefinition Define(SystemDashboardRegistration registration)
    {
        var definition = ((SystemDashboard)services.GetRequiredService(registration.DashboardType)).Define();
        return string.Equals(definition.CodeName, registration.CodeName, StringComparison.OrdinalIgnoreCase)
            ? definition
            : throw new InvalidOperationException($"The dashboard is registered as '{registration.CodeName}', but its definition has the code name '{definition.CodeName}'.");
    }

    /// <summary>Logs a system dashboard that couldn't be created or reset.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The failure.</param>
    /// <param name="codeName">The dashboard's code name.</param>
    /// <param name="type">The class that defines it.</param>
    [LoggerMessage(EventId = 1, EventName = "SYSTEM_DASHBOARD", Level = LogLevel.Error, Message = "The system dashboard {CodeName} ({Type}) couldn't be created or reset.")]
    private static partial void WriteFailed(ILogger logger, Exception exception, string codeName, Type type);
}
