using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Text.Json;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Traffic;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// Loads one dashboard tile for the dashboard page: checks the request, then serves the result from the cache, or from the data source
/// through the tile's view, or from the custom widget.
/// </summary>
/// <param name="tiles">Reads the stored tile.</param>
/// <param name="registry">The registered data sources, widgets and filters.</param>
/// <param name="visibility">Tells whether the user may see the tile.</param>
/// <param name="services">The request's scope; creates data sources, widgets and filters.</param>
/// <param name="cache">Holds results between loads.</param>
/// <param name="gate">Keeps simultaneous loads of one result from each running its query.</param>
/// <param name="timeProvider">Gives today's date in the server's time zone.</param>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="settingsRules">Checks stored settings against the validation rules on their class.</param>
/// <param name="options">The tile timeout and the longest range.</param>
/// <param name="tileFilters">Tells which filters a tile reads.</param>
/// <param name="recordsAccess">Tells who may list the records behind a tile's numbers.</param>
/// <param name="filterChoices">Reads what a user may choose in a filter and is limited to.</param>
/// <param name="trafficRules">Reads the test traffic rule.</param>
/// <param name="logger">Receives failures, naming only the data source or widget identifier and the tile ID.</param>
internal sealed partial class TileLoader(
    ITileStore tiles,
    ReportRegistry registry,
    TileVisibility visibility,
    IServiceProvider services,
    IMemoryCache cache,
    TileLoadGate gate,
    TimeProvider timeProvider,
    CustomerDataPlatformDetector customerDataPlatform,
    TileSettingsRules settingsRules,
    IOptions<ReportingOptions> options,
    TileFilters tileFilters,
    RecordsAccess recordsAccess,
    FilterChoices filterChoices,
    TrafficRules trafficRules,
    ILogger<TileLoader> logger)
{
    /// <summary>
    /// Loads a tile. Refuses, in this order: a tile of another dashboard or one the user may not see, both as if it didn't exist, an unregistered
    /// data source or widget, one that doesn't work with the site's contact model, an invalid range or filter value, and unreadable settings,
    /// settings that fail their class's validation rules, or a view that no longer fits its source. Then serves the cached result, or queries under the tile timeout and caches a result within its shape's limits.
    /// A failure, timeout, refused answer or over-limit result is logged and becomes an error tile.
    /// </summary>
    /// <param name="dashboardId">The ID of the dashboard in the page's URL.</param>
    /// <param name="tileId">The tile's ID, from the client.</param>
    /// <param name="viewer">Who the tile is loaded for; decides which views are theirs and what they may see.</param>
    /// <param name="from">First day of the range, from the client.</param>
    /// <param name="to">Last day of the range, from the client.</param>
    /// <param name="filterValues">Chosen filter values from the client, by filter identifier: an empty list for "All", nothing for a filter left as the view sets it. Values of filters the tile doesn't follow, the dashboard hides or the view locks are ignored.</param>
    /// <param name="canUpdate">Whether the current user may edit the dashboard.</param>
    /// <param name="cancellationToken">Canceled when the request ends; then the load throws instead of giving an outcome.</param>
    /// <param name="withSettingsRules">Whether to check the settings against their class's validation rules. Pass false when nobody is signed in: a rule may ask who is, as a drop-down's does.</param>
    /// <param name="exportRows">
    /// For an export, the most rows its file holds: a Table or Rows view then gives up to one row more, to tell that there are too many, and the cache is
    /// neither read nor written. Null for what the tile shows.
    /// </param>
    /// <param name="draft">The tile with the current user's unsaved changes, already checked to be on the dashboard; null for the saved tile.</param>
    /// <param name="viewId">The saved view the user opened, 0 for the whole dashboard; null to find where they see the tile. Ignored with <paramref name="draft"/>.</param>
    /// <param name="draftView">With <paramref name="draft"/>, the view the current user is editing; null for the whole dashboard.</param>
    /// <param name="recordsKey">
    /// For the records behind something the tile shows, its key, from the client: the outcome then holds up to one row more than a table shows, to tell
    /// that there are others. Refused for whoever lacks the access of <see cref="RecordsAccess"/>, and the cache is neither read nor written. Null for the tile itself.
    /// </param>
    /// <param name="draftDashboard">With <paramref name="draft"/>, the dashboard with the current user's unsaved filters; null for the saved one.</param>
    /// <returns>What the tile shows.</returns>
    /// <exception cref="OperationCanceledException">When <paramref name="cancellationToken"/> is canceled.</exception>
    public async Task<TileOutcome> Load(int dashboardId, int tileId, ReportViewer viewer, DateOnly from, DateOnly to, IReadOnlyDictionary<string, IReadOnlyList<string>> filterValues,
        bool canUpdate, CancellationToken cancellationToken, bool withSettingsRules = true,
        int? exportRows = null, StoredTile? draft = null, int? viewId = null, StoredView? draftView = null,
        string? recordsKey = null, StoredDashboard? draftDashboard = null)
    {
        ArgumentNullException.ThrowIfNull(viewer);
        ArgumentNullException.ThrowIfNull(filterValues);

        // A tile of another dashboard is refused like a missing one, so the URL can't be used to probe tile IDs.
        var tile = draft ?? await tiles.Find(tileId, cancellationToken);
        if (tile is null || tile.DashboardId != dashboardId)
        {
            return TileOutcome.NotFound;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.TileTimeout);

        // Checked on every load and before the cache, because cached results are shared by every user. Comes before every other answer, so
        // none of them tells that a hidden tile exists.
        var (isVisible, hasOwnAccess, visibilityFailure, openView) = await visibility.Check(tile, viewer, timeout.Token, cancellationToken,
            draft is null ? viewId : null);
        if (!isVisible)
        {
            return TileOutcome.NotFound;
        }

        if (registry.FindFor(tile) is not { } component)
        {
            // Only users who can edit the dashboard need the identifier, to find and remove the tile.
            return TileOutcome.Unregistered(canUpdate ? tile.ComponentIdentifier : null);
        }

        // Read on every load. An unavailable source never runs a query, so this comes before the cache.
        bool withCustomerDataPlatform = customerDataPlatform.IsEnabled;
        if (!component.IsAvailable(withCustomerDataPlatform))
        {
            return TileOutcome.NotAvailable;
        }

        if (FindRangeProblem(from, to) is { } rangeProblem)
        {
            return TileOutcome.InvalidRequest(rangeProblem);
        }

        try
        {
            var dashboard = component.Filters.Count + component.OfferedFilters.Count == 0 ? null : draftDashboard ?? await tiles.FindDashboard(dashboardId, timeout.Token);
            var read = tileFilters.Of(component, tile.Properties, dashboard);
            openView = draft is null ? openView : draftView;
            if (await SelectFilters(tile, read, filterValues, dashboard, openView, viewer, timeout.Token) is not { } selected)
            {
                return TileOutcome.InvalidRequest(ReportingText.Get("range.filtervalue"));
            }

            TileView? view = null;

            // A view that no longer fits its source (a field the developer removed), or settings that fail a rule added since they were
            // saved, are refused before any query. Settings never saved are checked at their defaults. The rules see the settings as the
            // signed-in user's form would: a drop-down drops a choice the user may not view. Someone who sees the tile only because the
            // dashboard shows it may lack that access, so the rules don't run for them.
            bool needsConfiguration = !TileSettings.TryRead(tile.Properties, component, out var settings)
                || (withSettingsRules && hasOwnAccess && !await settingsRules.Pass(settings, timeout.Token))
                || (component.Kind == ReportComponentKind.DataSource && (!ReportViews.TryRead(tile.View, out view) || ReportViews.FindProblem(view!, component.Schema!) is not null));

            if (needsConfiguration)
            {
                if (canUpdate)
                {
                    return TileOutcome.NeedsConfiguration;
                }

                NotConfigured(logger, component.Identifier, tileId);
                return TileOutcome.NotConfigured;
            }

            // When the workspaces can't be read, the load fails instead of giving a cached result. Comes after the refusal of the settings,
            // because code that names the workspaces may count on valid ones.
            if (visibilityFailure is not null)
            {
                ExceptionDispatchInfo.Throw(visibilityFailure);
            }

            object instance = services.GetRequiredService(component.ComponentType);
            bool isRows = view?.Kind == ReportViewKind.Rows;
            var records = isRows || recordsKey is not null ? await recordsAccess.Find(component, instance, settings.Own, viewer, timeout.Token) : RecordsScope.Everything;
            if (records is null)
            {
                string denied = ReportingText.Get("records.denied");
                return recordsKey is null ? TileOutcome.Loaded(ReportResult.Empty(denied)) : TileOutcome.InvalidRequest(denied);
            }

            bool isFiltered = records.Visible is { Count: > 0 };

            // Answered here instead of asking the source: one that takes an empty list for "All" would show everything.
            if (selected.Values.Any(values => values.Count == 0))
            {
                return TileOutcome.Loaded(ReportResult.Empty(ReportingText.Get("results.noaccess")));
            }

            // Throws for a rule that can't be read, so the tile shows an error instead of numbers with test traffic in them.
            var testTraffic = await trafficRules.FindFor(component, timeout.Token);

            // The others count as plain dimensions, so their charts aren't split by values nobody can choose.
            var followed = read.Select(filter => filter.Identifier).Where(filter => (dashboard is not null && FilterRules.Follows(filter, dashboard, openView)) || selected.ContainsKey(filter)).ToList();

            // Not keyed by user: the visibility check above already ran for this user, and the values and records they are limited to are in the key.
            var key = new TileCacheKey(
                component.Identifier,
                component.SettingsTypes.Count == 0 ? string.Empty : tile.Properties ?? string.Empty,
                component.Kind == ReportComponentKind.DataSource ? tile.View! : string.Empty,
                from,
                to,
                JsonSerializer.Serialize(followed.Select(filter => new { Identifier = filter, Values = selected.GetValueOrDefault(filter) })),
                withCustomerDataPlatform,
                CultureInfo.CurrentUICulture.Name,
                records.Key,
                testTraffic?.ToJson());
            bool cacheable = component.CacheMinutes > 0 && exportRows is null && recordsKey is null;

            // The first of several simultaneous loads runs the query; the others wait here and find its result in the cache. After a failure the next one tries.
            using var turn = cacheable ? await gate.Enter(key, timeout.Token) : null;
            if (cacheable && cache.TryGetValue(key, out ReportResult? cached) && cached is not null)
            {
                return TileOutcome.Loaded(await Offer(cached), isFiltered) with { LeavesOutTestTraffic = testTraffic is not null };
            }

            var context = new ReportContext(from, to, selected, withCustomerDataPlatform)
            {
                Extenders = component.CreateExtenders(services, settings),
                VisiblePlaces = records.Visible,
                TestTraffic = testTraffic,
            };
            trafficRules.WarnOfMissingFields(testTraffic, component);
            var schema = component.Schema?.InCurrency(options.Value.CurrencyCode).Offering(followed);
            if (recordsKey is not null)
            {
                var listed = await LoadRecords(instance, schema, view, recordsKey, settings.Own, context, timeout.Token).WaitAsync(timeout.Token);
                if (listed?.Result is not { } found)
                {
                    return TileOutcome.InvalidRequest(ReportingText.Get("records.invalid"));
                }

                if ((found as TableResult)?.FindProblem(TableResult.MaxRows + 1) is { } recordsProblem)
                {
                    ResultRefused(logger, component.Identifier, tileId, recordsProblem);
                    return TileOutcome.Error;
                }

                var count = isFiltered && listed.Count is not null ? await TryCount(listed.Count, component.Identifier, tileId, timeout.Token, cancellationToken) : null;
                return TileOutcome.Loaded(found, isFiltered && count?.Hidden != 0) with { Count = count, LeavesOutTestTraffic = testTraffic is not null };
            }

            var load = instance switch
            {
                ReportWidget widget => widget.LoadWithProperties(context, settings.Own, timeout.Token),
                _ => ReportViews.Run((ReportDataSource)instance, schema!, view!, settings.Own, context, timeout.Token, exportRows + 1),
            };

            // WaitAsync stops waiting at the timeout even when the source or widget ignores its token.
            var result = await load.WaitAsync(timeout.Token);
            string? problem = result switch
            {
                null => "No result was returned.",
                TableResult table when exportRows is { } most && component.Kind == ReportComponentKind.DataSource => table.FindProblem(most + 1),
                _ => result.FindLimitProblem(to.DayNumber - from.DayNumber + 1),
            };
            if (problem is not null)
            {
                ResultRefused(logger, component.Identifier, tileId, problem);
                return TileOutcome.Error;
            }

            // "No data, try a longer range" would be wrong when the rows there are belong to places this person can't view.
            if (isRows && isFiltered && result is EmptyReportResult)
            {
                result = ReportResult.Empty(ReportingText.Get("results.noneviewable"));
            }

            if (cacheable)
            {
                // The cache is the site's own. When the site limits its size, an entry without a size throws.
                cache.Set(key, result, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(component.CacheMinutes), Size = 1 });
            }

            return TileOutcome.Loaded(await Offer(result!), isFiltered) with { LeavesOutTestTraffic = testTraffic is not null };

            // What a person may do with a result depends on them and the dashboard, so it isn't in the cached one.
            async Task<ReportResult> Offer(ReportResult loaded)
            {
                // The developer's local assistant selects nothing, so no filter is asked what it offers.
                var offered = viewer.UserId is null ? loaded : await Offered(loaded, read, dashboard, openView, viewer.FilterContext, timeout.Token);
                return HasRecords(offered) && await recordsAccess.Find(component, instance, settings.Own, viewer, timeout.Token) is null ? WithoutRecords(offered) : offered;
            }
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            TimedOut(logger, component.Identifier, tileId, options.Value.TileTimeout);
            return TileOutcome.Error;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LoadFailed(logger, exception, component.Identifier, tileId);
            return TileOutcome.Error;
        }
    }

    /// <summary>Reads the records behind something a tile shows.</summary>
    /// <param name="instance">The data source or widget.</param>
    /// <param name="schema">The data source's description for this tile; null for a widget.</param>
    /// <param name="view">A data source tile's view; null for a widget.</param>
    /// <param name="recordsKey">The key of what the user selected.</param>
    /// <param name="settings">The tile's settings; null for the defaults.</param>
    /// <param name="context">The range, filters and contact model.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The records; null when the view has nothing with this key.</returns>
    private async Task<ListedRecords?> LoadRecords(object instance, ReportSourceSchema? schema, TileView? view, string recordsKey, object? settings,
        ReportContext context, CancellationToken cancellationToken) => instance is ReportWidget widget
            ? await widget.LoadRecordsWithProperties(context, recordsKey, settings, cancellationToken) is { } listed ? new ListedRecords(listed, null) : null
            : await ReportViews.Records((ReportDataSource)instance, schema!, view!, recordsKey, settings, context, cancellationToken);

    /// <summary>Counts records already listed. A failure is logged and costs only the numbers, not the list.</summary>
    /// <param name="count">Counts them.</param>
    /// <param name="identifier">The data source's identifier.</param>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="timeout">Canceled when the load times out or the request ends.</param>
    /// <param name="cancellationToken">Canceled when the request ends; only then this throws.</param>
    /// <returns>How many there are; null when they couldn't be counted.</returns>
    private async Task<RecordsCount?> TryCount(Func<Task<RecordsCount>> count, string identifier, int tileId, CancellationToken timeout, CancellationToken cancellationToken)
    {
        try
        {
            return await count().WaitAsync(timeout);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            CountFailed(logger, exception, identifier, tileId);
            return null;
        }
    }

    /// <summary>Checks a requested range: in order, not after today in the server's time zone, at most the longest range, with a previous period the calendar can hold.</summary>
    /// <param name="from">First day of the range.</param>
    /// <param name="to">Last day of the range.</param>
    /// <returns>Why the range is refused, or null when it is valid.</returns>
    private string? FindRangeProblem(DateOnly from, DateOnly to)
    {
        if (from > to)
        {
            return ReportingText.Get("range.reversed");
        }

        if (to > DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime))
        {
            return ReportingText.Get("range.future");
        }

        int days = to.DayNumber - from.DayNumber + 1;
        if (days > options.Value.MaxRangeDays)
        {
            return ReportingText.Get("range.long", options.Value.MaxRangeDays);
        }

        // The previous period is as long as the range and ends the day before it, so it must fit after the first calendar day.
        return from.DayNumber < days ? ReportingText.Get("range.early") : null;
    }

    /// <summary>
    /// Works out the values of the filters a tile reads. What the user chose is checked against the options the filter offers them and the
    /// view's or dashboard's preset. The values of the view, the dashboard and the tile aren't, because a dashboard shows its data to its people. Last, only the values the user is limited to
    /// remain, if they are.
    /// </summary>
    /// <param name="tile">The tile.</param>
    /// <param name="read">The filters the tile reads.</param>
    /// <param name="filterValues">The client's values by filter identifier.</param>
    /// <param name="dashboard">The dashboard; null when it is gone.</param>
    /// <param name="view">The view the tile is on; null for the whole dashboard.</param>
    /// <param name="viewer">Who the tile is loaded for. The developer's local assistant gets no data and so has no limits.</param>
    /// <param name="cancellationToken">Cancels reading the options.</param>
    /// <returns>
    /// The selected values by filter identifier, sorted and once each, without filters that narrow nothing. An empty list means the user may see
    /// none of the filter's values. Null when a value is not one of the user's options.
    /// </returns>
    private async Task<Dictionary<string, IReadOnlyList<string>>?> SelectFilters(StoredTile tile, IReadOnlyList<ReportFilterRegistration> read,
        IReadOnlyDictionary<string, IReadOnlyList<string>> filterValues, StoredDashboard? dashboard, StoredView? view, ReportViewer viewer, CancellationToken cancellationToken)
    {
        var selected = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        var context = viewer.FilterContext;
        foreach (var filter in read)
        {
            var (values, isChosen) = FilterRules.Apply(filter.Identifier, filterValues, dashboard, view, tile);
            if (isChosen && values is not null && !(await Choosable(filter, FilterRules.Find(filter.Identifier, dashboard, view), context, cancellationToken)).IsSupersetOf(values))
            {
                return null;
            }

            // "All" means for a limited person all they may see. Values that leave nothing stay an empty list, never "All".
            var allowed = viewer.UserId is null ? null : await filterChoices.FindAllowed(filter, context, cancellationToken);
            if (values is not null)
            {
                selected[filter.Identifier] = FilterChoices.InOrder(allowed is null ? values : values.Intersect(allowed, StringComparer.Ordinal));
            }
            else if (allowed is not null)
            {
                selected[filter.Identifier] = allowed;
            }
        }

        return selected;
    }

    /// <summary>Logs a data source or widget that threw, or a data source answer that was refused.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">What was thrown.</param>
    /// <param name="identifier">The data source's or widget's identifier.</param>
    /// <param name="tileId">The tile's ID.</param>
    [LoggerMessage(EventId = 10, EventName = "LOAD_FAILED", Level = LogLevel.Error, Message = "Report component {Identifier} failed to load tile {TileId}.")]
    private static partial void LoadFailed(ILogger logger, Exception exception, string identifier, int tileId);

    /// <summary>Logs records that were listed but couldn't be counted.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">What was thrown.</param>
    /// <param name="identifier">The data source's identifier.</param>
    /// <param name="tileId">The tile's ID.</param>
    [LoggerMessage(EventId = 14, EventName = "COUNT_FAILED", Level = LogLevel.Warning, Message = "Report component {Identifier} listed the records behind tile {TileId}, but counting them failed.")]
    private static partial void CountFailed(ILogger logger, Exception exception, string identifier, int tileId);

    /// <summary>Logs a tile whose settings or view are refused, for a user who isn't told because they can't change them.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="identifier">The data source or widget.</param>
    /// <param name="tileId">The tile's ID.</param>
    [LoggerMessage(EventId = 13, EventName = "NOT_CONFIGURED", Level = LogLevel.Warning, Message = "Tile {TileId} of report component {Identifier} didn't load, because its settings aren't valid for the user or its view no longer fits.")]
    private static partial void NotConfigured(ILogger logger, string identifier, int tileId);

    /// <summary>Logs a data source or widget that outlasted the tile timeout.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="identifier">The data source's or widget's identifier.</param>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="timeout">The tile timeout.</param>
    [LoggerMessage(EventId = 11, EventName = "LOAD_TIMED_OUT", Level = LogLevel.Warning, Message = "Report component {Identifier} didn't load tile {TileId} within {Timeout}.")]
    private static partial void TimedOut(ILogger logger, string identifier, int tileId, TimeSpan timeout);

    /// <summary>
    /// Keeps a result's links from chart items only while a click can set their filter: the tile reads it, people can filter the dashboard by
    /// it and the view neither locks it nor leaves it out. Otherwise a click would set a filter that changes nothing. A tile that ignores the filter keeps its links, because a
    /// click still filters the other tiles. An item whose value the person can't choose, such as a form of a workspace they can't view, loses its
    /// link, because every tile would refuse the value.
    /// </summary>
    /// <param name="result">The result, possibly shared through the cache; it isn't changed.</param>
    /// <param name="read">The filters the tile reads.</param>
    /// <param name="dashboard">The tile's dashboard; null when it is gone or the tile reads no filter.</param>
    /// <param name="view">The view the tile is on; null for the whole dashboard.</param>
    /// <param name="context">The person.</param>
    /// <param name="cancellationToken">Cancels reading the options.</param>
    /// <returns>The result with the links the person can use.</returns>
    private async Task<ReportResult> Offered(ReportResult result, IReadOnlyList<ReportFilterRegistration> read, StoredDashboard? dashboard, StoredView? view,
        ReportFilterContext context, CancellationToken cancellationToken)
    {
        // The values the person can set the filter to with a click; null when a click can't set it.
        async Task<HashSet<string>?> Settable(string? filter)
        {
            var registration = filter is null ? null : read.FirstOrDefault(item => string.Equals(item.Identifier, filter, StringComparison.OrdinalIgnoreCase));
            var rule = filter is null ? null : FilterRules.Find(filter, dashboard, view);
            return registration is not null && dashboard is not null && FilterRules.Follows(filter!, dashboard, view) && rule?.Mode != ViewFilterMode.Locked
                ? await Choosable(registration, rule, context, cancellationToken)
                : null;
        }

        static string? Usable(string? value, HashSet<string>? values) => value is not null && values?.Contains(value) == true ? value : null;

        switch (result)
        {
            case BreakdownResult { Filter: { } filter } breakdown:
                var values = await Settable(filter);
                return new BreakdownResult([.. breakdown.Rows.Select(row => row with { FilterValue = Usable(row.FilterValue, values) })], breakdown.Format, breakdown.Display)
                {
                    Total = breakdown.Total,
                    Grain = breakdown.Grain,
                    Filter = values is null ? null : filter,
                };

            case SeriesResult { Filter: { } filter } series:
                var ofLines = await Settable(filter);
                return new SeriesResult([.. series.Series.Select(line => line with { FilterValue = Usable(line.FilterValue, ofLines) })], series.Format)
                {
                    Grain = series.Grain,
                    Filter = ofLines is null ? null : filter,
                };

            case GroupedResult grouped when (grouped.Filter ?? grouped.PartFilter) is not null:
                var (ofCategories, ofParts) = (await Settable(grouped.Filter), await Settable(grouped.PartFilter));
                return new GroupedResult([.. grouped.Categories.Select(category => category with { FilterValue = Usable(category.FilterValue, ofCategories) })],
                    [.. grouped.Parts.Select(part => part with { FilterValue = Usable(part.FilterValue, ofParts) })], grouped.Format, grouped.Arrangement, grouped.Display)
                {
                    Grain = grouped.Grain,
                    Filter = ofCategories is null ? null : grouped.Filter,
                    PartFilter = ofParts is null ? null : grouped.PartFilter,
                };

            default:
                return result;
        }
    }

    /// <summary>Lists the values a person can choose in a filter: those it offers them and those their view or the dashboard opens with.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="rule">What the view or the dashboard sets for it; null for nothing.</param>
    /// <param name="context">The person.</param>
    /// <param name="cancellationToken">Cancels reading the options.</param>
    /// <returns>The values.</returns>
    private async Task<HashSet<string>> Choosable(ReportFilterRegistration filter, ViewFilterRule? rule, ReportFilterContext context, CancellationToken cancellationToken) =>
        [.. (await filterChoices.List(filter, context, cancellationToken)).Select(option => option.Value), .. rule?.Values ?? []];

    /// <summary>Tells whether anything in a result offers its records.</summary>
    /// <param name="result">The result.</param>
    /// <returns>True when something has a key.</returns>
    private static bool HasRecords(ReportResult result) => result switch
    {
        KpiResult number => number.RecordsKey is not null,
        BreakdownResult breakdown => breakdown.Rows.Any(row => row.RecordsKey is not null),
        SeriesResult series => series.Series.Any(line => line.RecordsKey is not null),
        GroupedResult grouped => grouped.Parts.Any(part => part.RecordsKeys?.Any(key => key is not null) == true),
        _ => false,
    };

    /// <summary>Takes the keys of the records out of a result, for people who may not list them.</summary>
    /// <param name="result">The result, possibly shared through the cache; it isn't changed.</param>
    /// <returns>A copy without keys.</returns>
    private static ReportResult WithoutRecords(ReportResult result) => result switch
    {
        KpiResult number => new KpiResult(number.Value, number.PreviousValue, number.Format) { Comparison = number.Comparison, LowerIsBetter = number.LowerIsBetter },
        BreakdownResult breakdown => new BreakdownResult([.. breakdown.Rows.Select(row => row with { RecordsKey = null })], breakdown.Format, breakdown.Display)
        {
            Total = breakdown.Total,
            Grain = breakdown.Grain,
            Filter = breakdown.Filter,
        },
        SeriesResult series => new SeriesResult([.. series.Series.Select(line => line with { RecordsKey = null })], series.Format) { Grain = series.Grain, Filter = series.Filter },
        GroupedResult grouped => new GroupedResult(grouped.Categories, [.. grouped.Parts.Select(part => part with { RecordsKeys = null })], grouped.Format, grouped.Arrangement, grouped.Display)
        {
            Grain = grouped.Grain,
            Filter = grouped.Filter,
            PartFilter = grouped.PartFilter,
        },
        _ => result,
    };

    /// <summary>Logs a result refused for its shape's limits.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="identifier">The data source's or widget's identifier.</param>
    /// <param name="tileId">The tile's ID.</param>
    /// <param name="problem">The limit broken; names no data values.</param>
    [LoggerMessage(EventId = 12, EventName = "RESULT_REFUSED", Level = LogLevel.Error, Message = "Report component {Identifier} returned a result for tile {TileId} that was refused: {Problem}")]
    private static partial void ResultRefused(ILogger logger, string identifier, int tileId, string problem);

    /// <summary>Identifies a cached result: the same component, settings, view, range, filter values, contact model, language, visible records and test traffic rule give the same result for every user.</summary>
    /// <param name="Component">The data source or widget identifier.</param>
    /// <param name="Properties">The settings JSON as stored; empty when it has no settings.</param>
    /// <param name="View">The view JSON as stored; empty for a widget.</param>
    /// <param name="From">First day of the range.</param>
    /// <param name="To">Last day of the range.</param>
    /// <param name="Filters">
    /// The filters the tile reads with their values, null for "All", as JSON in the order they are declared. They are named, because two dashboards
    /// can add different filters to tiles of the same data source.
    /// </param>
    /// <param name="CustomerDataPlatform">Whether Customer Data Platform was on.</param>
    /// <param name="Language">The language of the names and labels in the result.</param>
    /// <param name="Records">Which single records it holds.</param>
    /// <param name="TestTraffic">The test traffic rule it leaves out, as JSON; null for none.</param>
    private sealed record TileCacheKey(string Component, string Properties, string View, DateOnly From, DateOnly To, string Filters, bool CustomerDataPlatform, string Language, string Records, string? TestTraffic);
}
