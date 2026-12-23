using CMS;
using CMS.Base;
using CMS.Core;
using CMS.DataEngine;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

[assembly: RegisterModule(typeof(ReportingModule))]

namespace XperienceCommunity.Reporting.Data;

/// <summary>On hosts that called <c>AddXperienceReporting</c>, installs the dashboard and tile classes when the application starts.</summary>
internal sealed partial class ReportingModule : Module
{
    private IServiceProvider? services;

    /// <summary>Creates the module.</summary>
    public ReportingModule()
        : base("XperienceCommunity.Reporting")
    {
    }

    /// <summary>Subscribes the installation to the application's start.</summary>
    /// <param name="parameters">Supplies the service provider.</param>
    protected override void OnInit(ModuleInitParameters parameters)
    {
        base.OnInit(parameters);
        services = parameters.Services;
        ApplicationEvents.Initialized.Execute += (_, _) => Install();
    }

    /// <summary>
    /// Runs the installer, and creates the first dashboard on a new installation unless it is turned off; both write to the database. Logs a failure
    /// instead of throwing, so the host still starts. Then warns of permissions that can't be granted.
    /// </summary>
    private void Install()
    {
        // Registered only by AddXperienceReporting; without it the library is inert.
        if (services?.GetService<ReportingModuleInstaller>() is not { } installer)
        {
            return;
        }

        try
        {
            if (installer.Install() && services.GetRequiredService<IOptions<ReportingOptions>>().Value.CreateFirstDashboard)
            {
                // The start-up event is synchronous, and nothing else runs on this thread yet.
                using var scope = services.CreateScope();
                var dashboard = FirstDashboard.Define(scope.ServiceProvider.GetRequiredService<CustomerDataPlatformDetector>().IsEnabled);
                scope.ServiceProvider.GetRequiredService<DashboardProvisioner>().Ensure(dashboard, CancellationToken.None).GetAwaiter().GetResult();
            }
        }
        catch (Exception exception)
        {
            if (services.GetService<ILogger<ReportingModule>>() is { } logger)
            {
                InstallFailed(logger, exception);
            }
        }

        if (services.GetService<ILogger<ReportingModule>>() is { } warnings)
        {
            // The application may come from a module this site doesn't have, so it is no reason not to start.
            foreach (var (component, application) in RecordsAccess.FindUnregistered(services.GetRequiredService<ReportRegistry>().Components))
            {
                ApplicationMissing(warnings, component.Identifier, component.ComponentType, application);
            }
        }
    }

    /// <summary>Logs a <see cref="RecordsPermissionAttribute"/> that names an application nobody registered.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="identifier">The data source or widget.</param>
    /// <param name="type">Its class.</param>
    /// <param name="application">The identifier it names.</param>
    [LoggerMessage(EventId = 2, EventName = "RECORDS_APPLICATION", Level = LogLevel.Warning,
        Message = "RecordsPermission of report component {Identifier} ({Type}) names the application {Application}, which isn't registered, so nobody can list its records.")]
    private static partial void ApplicationMissing(ILogger logger, string identifier, Type type, string application);

    /// <summary>Logs a failed installation; dashboards can't be stored until a later start installs.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The failure.</param>
    [LoggerMessage(EventId = 1, EventName = "INSTALL", Level = LogLevel.Error, Message = "Report dashboards installation failed; dashboards can't be stored until it succeeds.")]
    private static partial void InstallFailed(ILogger logger, Exception exception);
}
