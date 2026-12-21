using Microsoft.Extensions.DependencyInjection;

namespace DancingGoat.Reporting.Docs;

/// <summary>The dashboard analyst in AIRA, as the guide describes it.</summary>
public static class AiraAgentSamples
{
    /// <summary>Adds the dashboard analyst to AIRA.</summary>
    /// <param name="services">The site's services, after report dashboards were added.</param>
    public static void AddDashboardAnalyst(this IServiceCollection services)
    {
        // docs:start add-aira
        #pragma warning disable XCRAIRA001 // The dashboard analyst relies on Kentico internals that can change with any update.
        services.AddXperienceReportingAira();
        #pragma warning restore XCRAIRA001
        // docs:end add-aira
    }
}
