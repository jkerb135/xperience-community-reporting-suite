using CMS.Core;

using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardSettings;
using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Export;
using XperienceCommunity.Reporting.Layout;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Traffic;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers report dashboards.</summary>
public static class ReportingServiceCollectionExtensions
{
    /// <summary>
    /// Turns report dashboards on; without this call the library is inert. Reads every <see cref="RegisterReportDataSourceAttribute{TSource}"/>,
    /// <see cref="RegisterReportDataSourceExtenderAttribute{TExtender}"/>, <see cref="RegisterReportWidgetAttribute{TWidget}"/>,
    /// <see cref="RegisterReportFilterAttribute{TFilter}"/> and <see cref="RegisterSystemDashboardAttribute{TDashboard}"/> of the discoverable
    /// assemblies now, runs each data source's description with its extenders, registers the data source, extender, widget, filter and system dashboard types and <see cref="DashboardProvisioner"/> scoped,
    /// and binds <see cref="ReportingOptions"/>, validated when the host starts. Also adds the memory cache that holds tile results.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Sets the options; null keeps the defaults.</param>
    /// <returns>The same collection, for chaining.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="services"/> is null.</exception>
    /// <exception cref="InvalidOperationException">When this method was already called, or a registration is invalid (the message lists every problem).</exception>
    public static IServiceCollection AddXperienceReporting(this IServiceCollection services, Action<ReportingOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        // A second call would register every data source and widget twice and bind the options twice.
        if (services.Any(descriptor => descriptor.ServiceType == typeof(ReportRegistry)))
        {
            throw new InvalidOperationException("AddXperienceReporting was called twice. Call it once.");
        }

        var options = services.AddOptions<ReportingOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        options.ValidateDataAnnotations().ValidateOnStart();

        // Read here rather than on first use, so an invalid registration stops the host at startup. The library's own assembly is
        // added in case the host's discovery doesn't probe it.
        var registry = new ReportRegistry(AssemblyDiscoveryHelper.GetAssemblies(discoverableOnly: true).Append(typeof(ReportRegistry).Assembly));
        services.AddSingleton(registry);
        foreach (var component in registry.Components)
        {
            services.AddScoped(component.ComponentType);
        }

        // One class may extend several data sources.
        foreach (var extender in registry.Components.SelectMany(component => component.Extenders))
        {
            services.TryAddScoped(extender.ExtenderType);
        }

        foreach (var filter in registry.Filters)
        {
            services.AddScoped(filter.FilterType);
        }

        // One class may define several dashboards.
        foreach (var dashboard in registry.SystemDashboards)
        {
            services.TryAddScoped(dashboard.DashboardType);
        }

        services.AddMemoryCache();
        services.AddSingleton<TileLoadGate>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<TileLayoutRules>();
        services.AddSingleton<IValidateOptions<ReportingOptions>, ReadyMadeTileCheck>();
        services.AddSingleton<CustomerDataPlatformDetector>();
        services.AddScoped<ITileStore, TileStore>();
        services.AddScoped<IDraftStore, DraftStore>();
        services.AddScoped<TileSettingsRules>();
        services.AddScoped<TileVisibility>();
        services.AddScoped<RecordsAccess>();
        services.AddScoped<TileLoader>();
        services.AddScoped<TileFilters>();
        services.AddScoped<FilterChoices>();
        services.AddScoped<TileExporter>();
        services.AddScoped<ITrafficRuleStore, TrafficRuleStore>();
        services.AddScoped<TrafficRules>();

        // Its constructor takes internal types, so it isn't public and the container can't call it.
        services.AddScoped(provider => new TestTraffic(provider.GetRequiredService<TrafficRules>(), provider.GetRequiredService<ReportRegistry>(),
            provider.GetRequiredService<ActivitiesSource>(), provider.GetRequiredService<CustomerDataPlatformDetector>(), provider));
        services.AddScoped<IChannelAccess, ChannelAccess>();
        services.AddScoped<WorkspaceAccess>();
        services.AddScoped<DashboardAccess>();
        services.AddScoped<DashboardDrafts>();
        services.AddScoped<DashboardCommands>();
        services.AddScoped<FilterCommands>();
        services.AddScoped<ViewCommands>();
        services.AddScoped<AudienceChoices>();
        services.AddScoped<AccessFields>();
        services.AddScoped<DashboardFilters>();
        services.AddScoped<IDashboardAudience, DashboardAudience>();
        services.AddScoped<MissingAccessFinder>();

        // Its constructor takes internal types, so it isn't public and the container can't call it.
        services.AddScoped(provider => new DashboardProvisioner(
            provider.GetRequiredService<ITileStore>(), provider.GetRequiredService<ReportRegistry>(), provider.GetRequiredService<TileLayoutRules>()));
        services.AddScoped<SystemDashboards>();
        services.AddScoped<FilterListConversion>();
        services.AddScoped<ReportingAssistantFunctions>();
        services.AddScoped<ISubscriptionStore, SubscriptionStore>();
        services.AddScoped<EmailReportSender>();
        services.AddScoped<EmailSubscriptions>();
        DashboardInfo.LinkToWorkspaces();
        SubscriptionInfo.LinkToUsers();
        DraftInfo.LinkToUsers();
        services.AddSingleton<ReportingModuleInstaller>();
        return services;
    }
}
