using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Traffic;

namespace XperienceCommunity.Reporting.Registration;

/// <summary>A validated data source or widget registration.</summary>
/// <param name="Kind">Data source or widget.</param>
/// <param name="Identifier">The identifier as registered.</param>
/// <param name="DisplayName">The name shown in the picker.</param>
/// <param name="CustomerDataPlatformDisplayName">The name shown while Customer Data Platform is on, or null to use <paramref name="DisplayName"/>.</param>
/// <param name="Description">The description shown in the picker, or null.</param>
/// <param name="IconName">The icon shown in the picker, or null.</param>
/// <param name="Permission">The permission that gates its data.</param>
/// <param name="Filters">The filters it reads, each once, in declaration order.</param>
/// <param name="CacheMinutes">The minutes a result stays cached; 0 for none.</param>
/// <param name="MinWidth">The smallest tile width in grid columns.</param>
/// <param name="MinHeight">The smallest tile height in grid rows.</param>
/// <param name="DefaultWidth">The width of a new tile in grid columns.</param>
/// <param name="DefaultHeight">The height of a new tile in grid rows.</param>
/// <param name="Availability">Which contact model it works with.</param>
/// <param name="AllowAssistant">Whether an AI assistant in the administration may read its data.</param>
/// <param name="ComponentType">The concrete type, resolved from dependency injection.</param>
/// <param name="SettingsType">The settings or properties type; null when it has none.</param>
/// <param name="Schema">A data source's description; null for a widget.</param>
/// <param name="Extenders">A data source's extenders, in the order they run.</param>
internal sealed record ReportComponentRegistration(
    ReportComponentKind Kind,
    string Identifier,
    string DisplayName,
    string? CustomerDataPlatformDisplayName,
    string? Description,
    string? IconName,
    string Permission,
    IReadOnlyList<ReportFilterRegistration> Filters,
    int CacheMinutes,
    int MinWidth,
    int MinHeight,
    int DefaultWidth,
    int DefaultHeight,
    ReportAvailability Availability,
    bool AllowAssistant,
    Type ComponentType,
    Type? SettingsType,
    ReportSourceSchema? Schema,
    IReadOnlyList<ReportDataSourceExtenderRegistration> Extenders)
{
    /// <summary>Gets the name shown in the picker, in the user's language.</summary>
    public string DisplayName { get => ReportingText.Resolve(field); init; } = DisplayName;

    /// <summary>Gets the name shown while Customer Data Platform is on, in the user's language, or null.</summary>
    public string? CustomerDataPlatformDisplayName { get => ReportingText.Resolve(field); init; } = CustomerDataPlatformDisplayName;

    /// <summary>Gets the description shown in the picker, in the user's language, or null.</summary>
    public string? Description { get => ReportingText.Resolve(field); init; } = Description;

    /// <summary>Gets what people need to list the records behind its numbers; empty when nobody can.</summary>
    public IReadOnlyList<RecordsPermissionAttribute> Records { get; init; } = [];

    /// <summary>Gets the filters its dimensions offer, whose choices come from the tiles of a dashboard.</summary>
    public IReadOnlyList<ReportFilterRegistration> OfferedFilters { get; init; } = [];

    /// <summary>Gets whether its tiles show the same whatever the range and filters are, so they don't name the filters they ignore.</summary>
    public bool IsStatic { get; init; }

    /// <summary>Gets whether the test traffic rule applies to it.</summary>
    public bool LeavesOutTestTraffic => typeof(ILeavesOutTestTraffic).IsAssignableFrom(ComponentType);

    /// <summary>Gets the settings types of its tiles, each once: its own first, then those of its extenders.</summary>
    public IReadOnlyList<Type> SettingsTypes { get; } = [.. Extenders.Select(extender => extender.SettingsType).Prepend(SettingsType).OfType<Type>().Distinct()];

    /// <summary>Tells whether it works with the site's contact model.</summary>
    /// <param name="customerDataPlatform">Whether Customer Data Platform is on.</param>
    /// <returns>True when its tiles may load.</returns>
    public bool IsAvailable(bool customerDataPlatform) => Availability.Includes(customerDataPlatform);

    /// <summary>Tells whether a user may use it: it works with the site's contact model and the user has its permission.</summary>
    /// <param name="customerDataPlatform">Whether Customer Data Platform is on.</param>
    /// <param name="hasPermission">Tells whether the user has a permission of the dashboards application.</param>
    /// <returns>True when the user may add it, see its data and edit its tiles.</returns>
    public async Task<bool> IsUsable(bool customerDataPlatform, Func<string, Task<bool>> hasPermission) =>
        IsAvailable(customerDataPlatform) && await hasPermission(Permission);

    /// <summary>Lists the filters its tiles can read on a dashboard: those it declares, then those its dimensions offer, also ones the dashboard doesn't have.</summary>
    /// <param name="dashboard">The dashboard; null for none, which leaves out those that dimensions offer.</param>
    /// <returns>The filters.</returns>
    public IReadOnlyList<ReportFilterRegistration> FiltersOn(StoredDashboard? dashboard) => dashboard is null ? Filters
        : [.. Filters, .. OfferedFilters.Select(filter => filter with { DashboardId = dashboard.Id })];

    /// <summary>Creates its extenders for a load.</summary>
    /// <param name="services">The request's scope.</param>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The extenders with the tile's settings of each, in the order they run.</returns>
    public IReadOnlyList<AppliedExtender> CreateExtenders(IServiceProvider services, TileSettings settings) =>
        [.. Extenders.Select(extender => new AppliedExtender((SqlReportDataSourceExtender)services.GetRequiredService(extender.ExtenderType), settings.Of(extender.SettingsType)))];

    /// <summary>Gives the name to show for the site's contact model.</summary>
    /// <param name="customerDataPlatform">Whether Customer Data Platform is on.</param>
    /// <returns>The Customer Data Platform name when it is on and one was registered; otherwise the display name.</returns>
    public string DisplayNameFor(bool customerDataPlatform) =>
        customerDataPlatform && !string.IsNullOrWhiteSpace(CustomerDataPlatformDisplayName) ? CustomerDataPlatformDisplayName : DisplayName;
}
