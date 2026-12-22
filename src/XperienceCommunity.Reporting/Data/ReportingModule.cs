using CMS;
using CMS.Base;
using CMS.Core;
using CMS.DataEngine;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Data;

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

    /// <summary>Runs the installer, and creates the first dashboard on a new installation unless it is turned off; both write to the database. Logs a failure instead of throwing, so the host still starts.</summary>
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
    }

    /// <summary>Logs a failed installation; dashboards can't be stored until a later start installs.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The failure.</param>
    [LoggerMessage(EventId = 1, EventName = "INSTALL", Level = LogLevel.Error, Message = "Report dashboards installation failed; dashboards can't be stored until it succeeds.")]
    private static partial void InstallFailed(ILogger logger, Exception exception);
}
