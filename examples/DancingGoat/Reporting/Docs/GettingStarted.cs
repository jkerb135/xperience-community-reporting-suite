#nullable enable

using System;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace DancingGoat.Reporting.Docs;

/// <summary>
/// The registration samples of the Getting started guide. The example site registers the library in <c>Program.cs</c>; these methods
/// are never called and exist so the guide's code compiles.
/// </summary>
public static class GettingStartedSamples
{
    /// <summary>Turns the Dashboards application on with the default limits.</summary>
    /// <param name="builder">The site's application builder.</param>
    public static void AddWithDefaults(WebApplicationBuilder builder)
    {
        // docs:start add-reporting
        builder.Services.AddXperienceReporting();
        // docs:end add-reporting
    }

    /// <summary>Turns the Dashboards application on with its two limits changed.</summary>
    /// <param name="builder">The site's application builder.</param>
    public static void AddWithOptions(WebApplicationBuilder builder)
    {
        // docs:start add-reporting-options
        builder.Services.AddXperienceReporting(options =>
        {
            // How long one tile may load before it shows an error: 1 second to 5 minutes. Default: 30 seconds.
            options.TileTimeout = TimeSpan.FromSeconds(20);

            // The longest date range a dashboard can show, in days, both ends included: 1 to 3,650. Default: 366.
            options.MaxRangeDays = 731;
        });
        // docs:end add-reporting-options
    }
}
