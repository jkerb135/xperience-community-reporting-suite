using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Traffic;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// A filter that editors added to a dashboard, of those that dimensions of the data sources offer. Its choices are the values in the data of the dashboard's
/// tiles that the person sees, saved ones or as they edit them, less what a developer's filter keeps from them.
/// </summary>
/// <param name="filter">The filter, with the dashboard that added it.</param>
/// <param name="tiles">Reads the dashboard's saved tiles.</param>
/// <param name="visibility">Tells which of them the person sees.</param>
/// <param name="registry">The registered data sources.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="choices">Tells which values of other filters the person is limited to.</param>
/// <param name="services">The request's scope; creates the data sources.</param>
/// <param name="cache">Holds the values between requests, as long as the data source's results.</param>
/// <param name="gate">Keeps simultaneous requests from each running the same query.</param>
/// <param name="timeProvider">Gives today's date in the server's time zone.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="trafficRules">Reads the test traffic rule, whose activities give no choices.</param>
/// <param name="options">The time the queries may take together, and the longest range.</param>
/// <param name="logger">Receives failures, naming only the filter and the data source.</param>
internal sealed partial class FieldFilter(
    ReportFilterRegistration filter,
    ITileStore tiles,
    TileVisibility visibility,
    ReportRegistry registry,
    TileFilters tileFilters,
    FilterChoices choices,
    IServiceProvider services,
    IMemoryCache cache,
    TileLoadGate gate,
    TimeProvider timeProvider,
    CustomerDataPlatformDetector customerDataPlatform,
    TrafficRules trafficRules,
    IOptions<ReportingOptions> options,
    ILogger<FieldFilter> logger) : ReportFilter
{
    /// <summary>The most choices, which the browser gets all at once.</summary>
    internal const int MaxChoices = 1000;

    /// <summary>
    /// Lists the values, by name with "(none)" last. Asks each data source once for every different settings of its tiles. One that fails is logged and
    /// its values are missing, so that the dashboard still opens.
    /// </summary>
    /// <param name="context">The person.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The choices, at most <see cref="MaxChoices"/>: of more, those with the largest numbers.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken)
    {
        if (context.Viewer is not { } viewer)
        {
            return [];
        }

        var all = viewer.EditedTiles ?? await tiles.List(filter.DashboardId, cancellationToken);
        var seen = context.IsForNames ? all : [.. (await visibility.List(all, viewer, cancellationToken)).Where(item => item.IsVisible).Select(item => item.Tile)];

        // One limit for all of them, so slow ones don't add up while the page opens.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, context.TimeUp);
        timeout.CancelAfter(options.Value.TileTimeout);
        var found = new List<IReadOnlyList<ReportFilterOption>>();
        foreach (var tile in seen.Where(tile => tileFilters.OfferedBy(tile).Any(IsThis)).DistinctBy(tile => (tile.ComponentIdentifier.ToUpperInvariant(), tile.Properties)))
        {
            var component = registry.FindFor(tile)!;
            try
            {
                found.Add(await Read(component, tile.Properties, viewer.FilterContext, timeout.Token));
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                // When the time is up, the others still give the values the cache holds.
                ChoicesFailed(logger, exception, filter.Identifier, component.Identifier);
            }
        }

        // The largest of every data source come first, so that none crowds out another.
        var kept = found.SelectMany(values => values.Index()).OrderBy(value => value.Index).Select(value => value.Item)
            .DistinctBy(option => option.Value, StringComparer.OrdinalIgnoreCase).Take(MaxChoices).ToList();
        var shared = kept.GroupBy(option => option.Label, StringComparer.CurrentCultureIgnoreCase).Where(group => group.Skip(1).Any()).SelectMany(group => group).ToHashSet();
        return [.. kept
            .Select(option => shared.Contains(option) && option.Value != ReportViews.NoValue ? option with { Label = $"{option.Label} ({option.Value})" } : option)
            .OrderBy(option => option.Value == ReportViews.NoValue)
            .ThenBy(option => option.Label, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>Tells whether a filter is this one.</summary>
    /// <param name="other">The filter.</param>
    /// <returns>True when it has the same identifier.</returns>
    private bool IsThis(ReportFilterRegistration other) => string.Equals(other.Identifier, filter.Identifier, StringComparison.OrdinalIgnoreCase);

    /// <summary>Reads the values in the data of a data source's tiles with some settings, from the cache or with a query over all dates.</summary>
    /// <param name="component">The data source.</param>
    /// <param name="properties">The tiles' settings JSON; null for the defaults.</param>
    /// <param name="context">The person, whose limits in other filters apply.</param>
    /// <param name="cancellationToken">Canceled when the request ends or the time is up.</param>
    /// <returns>The choices, from the largest number down; none for a person who may see no data, or while the data source or its settings can't be used.</returns>
    private async Task<IReadOnlyList<ReportFilterOption>> Read(ReportComponentRegistration component, string? properties, ReportFilterContext context, CancellationToken cancellationToken)
    {
        bool withCustomerDataPlatform = customerDataPlatform.IsEnabled;
        if (!component.IsAvailable(withCustomerDataPlatform) || !TileSettings.TryRead(properties, component, out var settings))
        {
            return [];
        }

        var limits = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var other in tileFilters.Of(component, properties, dashboard: null))
        {
            if (await choices.FindAllowed(other, context, cancellationToken) is { } allowed)
            {
                limits[other.Identifier] = allowed;
            }
        }

        // Answered here instead of asking the source: one that takes an empty list for "All" would give every value.
        if (limits.Values.Any(values => values.Count == 0))
        {
            return [];
        }

        // Not keyed by user: what the person is limited to is in the key.
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var testTraffic = await trafficRules.FindFor(component, cancellationToken);
        var key = new ChoicesCacheKey(component.Identifier, properties ?? string.Empty, filter.Identifier, JsonSerializer.Serialize(limits), today, withCustomerDataPlatform, CultureInfo.CurrentUICulture.Name, testTraffic?.ToJson());
        if (FindCached() is { } known)
        {
            return known;
        }

        cancellationToken.ThrowIfCancellationRequested();
        using var turn = component.CacheMinutes > 0 ? await gate.Enter(key, cancellationToken) : null;

        // Another request may have read them while this one waited.
        if (FindCached() is { } read)
        {
            return read;
        }

        // A source that is asked for the rows of a range can't give all dates, so it gives the longest range a dashboard can have.
        var schema = component.Schema!;
        var from = schema.OffersAllDates ? today : today.AddDays(1 - options.Value.MaxRangeDays);
        var values = await ReportViews.FilterOptions((ReportDataSource)services.GetRequiredService(component.ComponentType), schema, schema.FindOffered(filter.Identifier)!, settings.Own,
            new ReportContext(from, today, limits, withCustomerDataPlatform)
            {
                Date = schema.OffersAllDates ? ReportContext.AllDates : null,
                Extenders = component.CreateExtenders(services, settings),
                TestTraffic = testTraffic,
            }, MaxChoices, cancellationToken).WaitAsync(cancellationToken);
        if (component.CacheMinutes > 0)
        {
            // The cache is the site's own. When the site limits its size, an entry without a size throws.
            cache.Set(key, values, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(component.CacheMinutes), Size = 1 });
        }

        return values;

        IReadOnlyList<ReportFilterOption>? FindCached() =>
            component.CacheMinutes > 0 && cache.TryGetValue(key, out IReadOnlyList<ReportFilterOption>? cached) ? cached : null;
    }

    /// <summary>Logs a data source whose values couldn't be read.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">What was thrown.</param>
    /// <param name="filter">The filter's identifier.</param>
    /// <param name="identifier">The data source's identifier.</param>
    [LoggerMessage(EventId = 15, EventName = "CHOICES_FAILED", Level = LogLevel.Warning, Message = "The choices of filter {Filter} lack the values of data source {Identifier}, because reading them failed.")]
    private static partial void ChoicesFailed(ILogger logger, Exception exception, string filter, string identifier);

    /// <summary>Identifies cached values: the same data source, settings, limits, day, contact model and language give the same for every user and dashboard.</summary>
    /// <param name="Component">The data source's identifier.</param>
    /// <param name="Properties">The settings JSON as stored; empty for the defaults.</param>
    /// <param name="Filter">The filter's identifier.</param>
    /// <param name="Limits">The values of other filters the person is limited to, as JSON.</param>
    /// <param name="Today">The last day of the data.</param>
    /// <param name="CustomerDataPlatform">Whether Customer Data Platform was on.</param>
    /// <param name="Language">The language of the names.</param>
    /// <param name="TestTraffic">The test traffic rule as JSON; null for none.</param>
    private sealed record ChoicesCacheKey(string Component, string Properties, string Filter, string Limits, DateOnly Today, bool CustomerDataPlatform, string Language, string? TestTraffic);
}
