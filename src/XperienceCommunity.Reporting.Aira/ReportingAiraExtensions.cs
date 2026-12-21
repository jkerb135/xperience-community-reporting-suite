using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Internal;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using XperienceCommunity.Reporting.Aira;
using XperienceCommunity.Reporting.Registration;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Adds the dashboard analyst to AIRA.</summary>
[Experimental("XCRAIRA001")]
public static partial class ReportingAiraExtensions
{
    /// <summary>The Kentico versions this package was tested with: from the first up to, not including, the second.</summary>
    private static readonly (Version From, Version Below) TestedVersions = (new(32, 0, 2), new(32, 1, 0));

    /// <summary>
    /// Adds an agent to AIRA that answers questions from report dashboards and creates new ones, with the permissions of the signed-in user. Data
    /// of a data source or widget goes to the AI service only when its registration sets <c>AllowAssistant</c>. Relies on Kentico internals: on a
    /// version of Kentico it wasn't tested with, it adds nothing and logs a warning when the site starts.
    /// </summary>
    /// <param name="services">The service collection, after <c>AddXperienceReporting</c>.</param>
    /// <returns>The same collection, for chaining.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="services"/> is null.</exception>
    /// <exception cref="InvalidOperationException">When <c>AddXperienceReporting</c> wasn't called before.</exception>
    public static IServiceCollection AddXperienceReportingAira(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (services.All(service => service.ServiceType != typeof(ReportRegistry)))
        {
            throw new InvalidOperationException("Call AddXperienceReporting before AddXperienceReportingAira.");
        }

        var running = typeof(UIPageAttribute).Assembly.GetName().Version!;
        if (running >= TestedVersions.From && running < TestedVersions.Below)
        {
            AddAgent(services);
        }
        else
        {
            services.AddHostedService(provider => new UntestedVersionWarning(running, provider.GetRequiredService<ILogger<UntestedVersionWarning>>()));
        }

        return services;
    }

    /// <summary>
    /// Registers the agent. A method of its own that is never inlined, so a version of Kentico without the agent types never gets to load them.
    /// </summary>
    /// <param name="services">The service collection.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AddAgent(IServiceCollection services)
    {
        services.AddScoped<DashboardAnalystFunctions>();

        // Kentico reads the agents into singletons, so a shorter lifetime would stop the site from starting.
        services.AddSingleton<ISpecializedAgent, DashboardAnalystAgent>();
    }

    /// <summary>Logs once, when the site starts, that the analyst is left out.</summary>
    /// <param name="running">The running version of Kentico.</param>
    /// <param name="logger">The logger.</param>
    private sealed partial class UntestedVersionWarning(Version running, ILogger<UntestedVersionWarning> logger) : IHostedService
    {
        /// <summary>Logs the warning.</summary>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>A completed task.</returns>
        public Task StartAsync(CancellationToken cancellationToken)
        {
            Untested(logger, running, TestedVersions.From, TestedVersions.Below);
            return Task.CompletedTask;
        }

        /// <summary>Does nothing.</summary>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>A completed task.</returns>
        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>Logs the versions.</summary>
        /// <param name="logger">The logger.</param>
        /// <param name="running">The running version.</param>
        /// <param name="from">The first tested version.</param>
        /// <param name="below">The first version not tested.</param>
        [LoggerMessage(EventId = 52, EventName = "AIRA_VERSION_NOT_TESTED", Level = LogLevel.Warning,
            Message = "The dashboard analyst isn't added to AIRA: Xperience by Kentico {Running} is running, and it was tested with {From} up to, not including, {Below}.")]
        private static partial void Untested(ILogger logger, Version running, Version from, Version below);
    }
}
