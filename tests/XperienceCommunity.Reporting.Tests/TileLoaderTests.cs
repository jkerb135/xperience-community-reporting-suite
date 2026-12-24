using System.Diagnostics;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Loading one tile: the order of the checks, the cache, the timeout, result limits and what reaches the widget and the log.</summary>
public class TileLoaderTests
{
    private static DateOnly Day(string value) => DateOnly.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public async Task A_user_without_the_widget_permission_gets_no_data_even_when_the_result_is_cached()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        Assert.Equal(TileState.Loaded, (await harness.Load()).State);

        var outcome = await harness.Load(permitted: false);

        Assert.Equal(TileState.NotFound, outcome.State);
        Assert.Null(outcome.Result);
        Assert.Equal(1, harness.Probe.Calls);
    }

    // Bug: the cache is shared by every user, so an editor who adds a tile gets a form's totals without access to its workspace.
    [Theory]
    [InlineData("widget")]
    [InlineData("data source")]
    public async Task A_user_who_cannot_view_the_workspace_gets_no_data_even_when_the_result_is_cached(string kind)
    {
        using var harness = new LoaderHarness();
        if (kind == "widget")
        {
            harness.Tiles.Add(1);
            harness.Probe.Workspaces = _ => [new(typeof(object), 5)];
        }
        else
        {
            harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Count"]}""");
            harness.Source.AnswerWith([3]);
            harness.Source.Workspaces = [new(typeof(object), 5)];
        }

        Assert.Equal(TileState.Loaded, (await harness.Load(viewable: [5], unsaved: true)).State);

        var outcome = await harness.Load(viewable: [6], unsaved: true);

        Assert.Equal(TileState.NotFound, outcome.State);
        Assert.Null(outcome.Result);
    }

    [Fact]
    public async Task A_tile_that_reads_from_several_workspaces_needs_access_to_all_of_them()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        harness.Probe.Workspaces = _ => [new(typeof(object), 5), new(typeof(object), 6)];

        Assert.Equal(TileState.NotFound, (await harness.Load(viewable: [5], unsaved: true)).State);
        Assert.Equal(TileState.Loaded, (await harness.Load(viewable: [5, 6], unsaved: true)).State);
    }

    // Bug: whoever may view a workspace publishes the names of pages in a channel they can't open, because pages belong to no workspace.
    [Fact]
    public async Task A_tile_that_reads_a_channel_can_be_published_only_with_access_to_that_channel()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        harness.Probe.Workspaces = _ => [new(typeof(object), 5), new ReportChannel(2)];
        harness.Permissions.Viewable.Add((typeof(object), 5));
        harness.Channels.Viewable.Add((harness.SignedIn.UserId, 3));

        Assert.Single(await NotPublishable());

        harness.Channels.Viewable.Add((harness.SignedIn.UserId, 2));

        Assert.Empty(await NotPublishable());

        async Task<IReadOnlyList<StoredTile>> NotPublishable()
        {
            using var scope = harness.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<TileVisibility>().FindNotPublishable([(await harness.Tiles.Find(1, CancellationToken.None))!],
                new ReportViewer(harness.SignedIn.UserId, _ => Task.FromResult(true), scope.ServiceProvider.GetRequiredService<WorkspaceAccess>().CanView), CancellationToken.None);
        }
    }

    // Bug: the workspace of the default settings is checked instead of the tile's own.
    [Fact]
    public async Task The_workspace_comes_from_the_tiles_own_settings()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1, properties: """{"count":5}""");
        harness.Tiles.Add(2, properties: """{"count":6}""");
        harness.Probe.Workspaces = properties => [new(typeof(object), properties.Count)];

        Assert.Equal(TileState.Loaded, (await harness.Load(tileId: 1, viewable: [5], unsaved: true)).State);
        Assert.Equal(TileState.NotFound, (await harness.Load(tileId: 2, viewable: [5], unsaved: true)).State);
    }

    [Fact]
    public async Task A_failed_workspace_lookup_is_an_error_not_the_cached_result()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        await harness.Load(unsaved: true);
        harness.Probe.Workspaces = _ => throw new InvalidOperationException("boom");

        var outcome = await harness.Load(unsaved: true);

        Assert.Equal(TileState.Error, outcome.State);
        Assert.Null(outcome.Result);
    }

    // Bug: a tile tells an editor without access to its workspace to configure it, because their drop-down doesn't offer the value.
    [Fact]
    public async Task A_missing_workspace_is_reported_before_settings_that_are_refused()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Gone"]}""");
        harness.Source.Workspaces = [new(typeof(object), 5)];

        Assert.Equal(TileState.NotFound, (await harness.Load(viewable: [6], unsaved: true)).State);
        Assert.Equal(TileState.NeedsConfiguration, (await harness.Load(viewable: [5], unsaved: true)).State);
    }

    // Bug: a tile nobody configured yet shows an error, because the code that names its workspace can't work with its settings.
    [Fact]
    public async Task A_workspace_lookup_that_fails_on_refused_settings_still_asks_for_configuration()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1, properties: """{"count":"not a number"}""");
        harness.Probe.Workspaces = _ => throw new InvalidOperationException("boom");

        Assert.Equal(TileState.NeedsConfiguration, (await harness.Load(unsaved: true)).State);
    }

    [Fact]
    public async Task A_tile_that_names_no_workspace_loads_for_a_user_without_any()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);

        Assert.Equal(TileState.Loaded, (await harness.Load(viewable: [])).State);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(null)]
    public async Task A_tile_of_another_dashboard_or_no_tile_is_not_found(int? storedOnDashboard)
    {
        using var harness = new LoaderHarness();
        if (storedOnDashboard is { } dashboardId)
        {
            harness.Tiles.Add(1, dashboardId);
        }

        var outcome = await harness.Load(tileId: 1, dashboardId: 1);

        Assert.Equal(TileState.NotFound, outcome.State);
        Assert.Equal(0, harness.Probe.Calls);
    }

    [Theory]
    [InlineData("2026-06-10", "2026-06-09", false)]
    [InlineData("2026-06-15", "2026-06-15", true)]
    [InlineData("2026-06-14", "2026-06-16", false)]
    [InlineData("2025-06-15", "2026-06-15", true)]
    [InlineData("2025-06-14", "2026-06-15", false)]
    public async Task Only_ranges_in_order_ending_by_today_and_within_the_longest_range_load(string from, string to, bool loads)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);

        var outcome = await harness.Load(from: Day(from), to: Day(to));

        Assert.Equal(loads ? TileState.Loaded : TileState.InvalidRequest, outcome.State);
        Assert.Equal(loads ? 1 : 0, harness.Probe.Calls);
    }

    // Bug: in the evening west of UTC the range ends tomorrow, and in the morning east of it today is refused.
    [Theory]
    [InlineData(20, -5, 0, "Loaded")]
    [InlineData(20, -5, 1, "InvalidRequest")]
    [InlineData(1, 9, 0, "Loaded")]
    public async Task Today_is_the_servers_day_not_the_UTC_day(int hour, int offset, int daysAfterToday, string state)
    {
        using var harness = new LoaderHarness(now: new DateTimeOffset(LoaderHarness.Today, new TimeOnly(hour, 0), TimeSpan.FromHours(offset)));
        harness.Tiles.Add(1);

        var outcome = await harness.Load(to: LoaderHarness.Today.AddDays(daysAfterToday));

        Assert.Equal(Enum.Parse<TileState>(state), outcome.State);
    }

    // Bug: only the first of several values is checked against the person's choices.
    [Theory]
    [InlineData("web' OR 1=1")]
    [InlineData("web", "team")]
    public async Task A_filter_value_that_is_not_an_option_is_refused(params string[] values)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);

        var outcome = await harness.Load(filters: new() { ["Tests.Channel"] = values });

        Assert.Equal(TileState.InvalidRequest, outcome.State);
        Assert.Equal(0, harness.Probe.Calls);
    }

    [Fact]
    public async Task Only_declared_filters_reach_the_widget()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);

        var outcome = await harness.Load(filters: new() { ["Tests.Channel"] = ["web"], ["Tests.Region"] = ["anything"] });

        Assert.Equal(TileState.Loaded, outcome.State);
        Assert.Equal(new Dictionary<string, IReadOnlyList<string>> { ["Tests.Channel"] = ["web"] }, harness.Probe.LastContext!.Filters);
    }

    [Theory]
    [InlineData("""{"name":"Custom","renamedAway":true}""", true, "Loaded", "Custom", 7)]
    [InlineData("""{"count":3}""", true, "Loaded", "default", 3)]
    [InlineData("""{"name":""", true, "NeedsConfiguration", null, 0)]
    [InlineData("""{"name":""", false, "NeedsConfiguration", null, 0)]
    public async Task Settings_ignore_unknown_fields_keep_defaults_and_unreadable_ones_ask_for_configuration(string json, bool canUpdate, string state,
        string? name, int count)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1, properties: json);

        var outcome = await harness.Load(canUpdate: canUpdate);

        Assert.Equal(Enum.Parse<TileState>(state), outcome.State);
        if (outcome.State == TileState.Loaded)
        {
            Assert.Equal(name, harness.Probe.LastProperties!.Name);
            Assert.Equal(count, harness.Probe.LastProperties.Count);
        }
    }

    [Theory]
    [InlineData("2026-06-01", "2026-06-07", "2026-05-25", "2026-05-31")]
    [InlineData("2026-03-01", "2026-03-01", "2026-02-28", "2026-02-28")]
    [InlineData("2026-03-01", "2026-03-31", "2026-01-29", "2026-02-28")]
    public async Task The_previous_period_is_as_long_as_the_range_and_ends_the_day_before_it(string from, string to, string previousFrom, string previousTo)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);

        await harness.Load(from: Day(from), to: Day(to));

        Assert.Equal(Day(previousFrom), harness.Probe.LastContext!.PreviousFrom);
        Assert.Equal(Day(previousTo), harness.Probe.LastContext.PreviousTo);
    }

    [Theory]
    [InlineData("6 series", true)]
    [InlineData("7 series", false)]
    [InlineData("more points than days", false)]
    [InlineData("50 breakdown rows", true)]
    [InlineData("51 breakdown rows", false)]
    [InlineData("300 map rows", true)]
    [InlineData("301 map rows", false)]
    [InlineData("map row whose code isn't two capitals", false)]
    [InlineData("funnel of 1 step", false)]
    [InlineData("funnel of 8 steps", true)]
    [InlineData("funnel of 9 steps", false)]
    [InlineData("funnel with a negative step", false)]
    [InlineData("50 split columns", true)]
    [InlineData("51 split columns", false)]
    [InlineData("split column without a value for each part", false)]
    [InlineData("7 parts", false)]
    [InlineData("shares of values below 0", false)]
    [InlineData("shares of a bar without a total", true)]
    [InlineData("10 columns", true)]
    [InlineData("11 columns", false)]
    [InlineData("10 columns and 5 of extenders", true)]
    [InlineData("11 columns and 1 of an extender", false)]
    [InlineData("500 table rows", true)]
    [InlineData("501 table rows", false)]
    public async Task A_result_over_its_shape_limits_is_an_error_not_truncated(string shape, bool loads)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        var week = Enumerable.Range(0, 7).Select(day => new ReportPoint(LoaderHarness.Today.AddDays(-day), day)).ToList();
        ReportResult result = shape switch
        {
            "6 series" => new SeriesResult(Enumerable.Range(0, 6).Select(index => new ReportSeries($"S{index}", week)).ToList(), ReportFormat.Number),
            "7 series" => new SeriesResult(Enumerable.Range(0, 7).Select(index => new ReportSeries($"S{index}", week)).ToList(), ReportFormat.Number),
            "more points than days" => new SeriesResult([new ReportSeries("S", [.. week, new ReportPoint(LoaderHarness.Today.AddDays(-7), 1)])], ReportFormat.Number),
            "50 breakdown rows" => Breakdown(50),
            "51 breakdown rows" => Breakdown(51),
            "300 map rows" => Breakdown(300, BreakdownDisplay.Map),
            "301 map rows" => Breakdown(301, BreakdownDisplay.Map),
            "map row whose code isn't two capitals" => new BreakdownResult([new ReportBreakdownRow("USA", 1, CountryCode: "USA")], ReportFormat.Number, BreakdownDisplay.Map),
            "funnel of 1 step" => Breakdown(1, BreakdownDisplay.Funnel),
            "funnel of 8 steps" => Breakdown(8, BreakdownDisplay.Funnel),
            "funnel of 9 steps" => Breakdown(9, BreakdownDisplay.Funnel),
            "funnel with a negative step" => new BreakdownResult([new ReportBreakdownRow("Visited", 5), new ReportBreakdownRow("Bought", -1)], ReportFormat.Number, BreakdownDisplay.Funnel),
            "50 split columns" => Split(50, 6),
            "51 split columns" => Split(51, 6),
            "split column without a value for each part" => new GroupedResult([new("A"), new("B")], [new("P", [1])], ReportFormat.Number),
            "7 parts" => Split(1, 7),
            "shares of values below 0" => new GroupedResult([new("A")], [new("P", [3]), new("Q", [-1])], ReportFormat.Number, ReportArrangement.Stacked100),
            "shares of a bar without a total" => new GroupedResult([new("A")], [new("P", [0]), new("Q", [null])], ReportFormat.Number, ReportArrangement.Stacked100),
            "10 columns" => Table(10, 1),
            "11 columns" => Table(11, 1),
            "10 columns and 5 of extenders" => Table(15, 1, added: 5),
            "11 columns and 1 of an extender" => Table(12, 1, added: 1),
            "500 table rows" => Table(1, 500),
            "501 table rows" => Table(1, 501),
            _ => throw new ArgumentOutOfRangeException(nameof(shape)),
        };
        harness.Probe.Behavior = _ => Task.FromResult(result);

        var outcome = await harness.Load();

        Assert.Equal(loads ? TileState.Loaded : TileState.Error, outcome.State);
        Assert.Equal(loads ? result : null, outcome.Result);

        static BreakdownResult Breakdown(int rows, BreakdownDisplay display = BreakdownDisplay.Bar) =>
            new(Enumerable.Range(0, rows).Select(index => new ReportBreakdownRow($"R{index}", index)).ToList(), ReportFormat.Number, display);

        static GroupedResult Split(int categories, int parts) => new([.. Enumerable.Range(0, categories).Select(index => new ReportCategory($"C{index}"))],
            [.. Enumerable.Range(0, parts).Select(index => new ReportPart($"P{index}", new decimal?[categories]))], ReportFormat.Number);

        static TableResult Table(int columns, int rows, int added = 0) => new(
            Enumerable.Range(0, columns).Select(index => new ReportTableColumn($"C{index}", ReportFormat.Number)).ToList(),
            Enumerable.Range(0, rows).Select(row => (IReadOnlyList<object?>)Enumerable.Range(0, columns).Select(column => (object?)column).ToList()).ToList())
        {
            AddedColumns = added,
        };
    }

    // Bug: a filter value the user can't choose, such as a form in a workspace they can't view, still narrows their tile.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_filter_value_the_user_is_not_offered_is_refused(bool viewsTeam)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);

        var outcome = await harness.Load(filters: new() { ["Tests.Channel"] = ["team"] }, viewable: viewsTeam ? [ChannelFilter.TeamWorkspace] : null);

        Assert.Equal(viewsTeam ? TileState.Loaded : TileState.InvalidRequest, outcome.State);
        Assert.Equal(viewsTeam ? ["team"] : null, harness.Probe.LastContext?.Filters["Tests.Channel"]);
    }

    // Bug: a person limited to one channel sees every channel by leaving the filter at "All", or because the dashboard doesn't have the filter.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_limited_person_gets_only_their_values_without_choosing_any(bool hidden)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Shared", "Shared", 30) { Filters = hidden ? [] : ["tests.channel"], FiltersByAnyItem = false });
        harness.Limits.Channels = _ => ["web", "shop"];

        await harness.Load();

        Assert.Equal(["shop", "web"], harness.Probe.LastContext!.Filters["Tests.Channel"]);
    }

    // Bug: the cache, shared by every user, gives a limited person the figures of someone who may see everything.
    [Fact]
    public async Task A_limited_person_does_not_get_the_cached_result_of_someone_without_limits()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        await harness.Load();
        harness.Limits.Channels = _ => ["web"];

        await harness.Load();

        Assert.Equal(["web"], harness.Probe.LastContext!.Filters["Tests.Channel"]);
    }

    // Bug: a crafted request names a value the filter offers but the person may not see.
    [Theory]
    [InlineData(true, "web")]
    [InlineData(false, "shop")]
    [InlineData(false, "web", "shop")]
    public async Task A_limited_person_can_choose_only_among_their_values(bool loads, params string[] chosen)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        harness.Limits.Channels = _ => ["web", "secret-channel"];

        var outcome = await harness.Load(filters: new() { ["Tests.Channel"] = chosen });

        Assert.Equal(loads ? TileState.Loaded : TileState.InvalidRequest, outcome.State);
        Assert.Equal(loads ? chosen : null, harness.Probe.LastContext?.Filters["Tests.Channel"]);
    }

    // Bug: an empty limit, or one that can't be read, counts as "All" and shows everything.
    [Theory]
    [InlineData(false, TileState.Loaded)]
    [InlineData(true, TileState.Error)]
    public async Task A_person_who_may_see_no_value_gets_no_data_and_nothing_is_queried(bool fails, object state)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        harness.Limits.Channels = _ => fails ? throw new InvalidOperationException("boom") : [];

        var outcome = await harness.Load();

        Assert.Equal(state, outcome.State);
        Assert.True(outcome.Result is null or EmptyReportResult);
        Assert.Equal(0, harness.Probe.Calls);
    }

    // Bug: a filter nobody can filter the dashboard by still narrows a tile, from a stale page, an old link or a crafted request.
    [Fact]
    public async Task A_value_of_a_filter_the_dashboard_does_not_have_is_ignored()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Shared", "Shared", 30) { FiltersByAnyItem = false });

        var outcome = await harness.Load(filters: new() { ["Tests.Channel"] = ["web"] });

        Assert.Equal(TileState.Loaded, outcome.State);
        Assert.False(harness.Probe.LastContext!.Filters.ContainsKey("Tests.Channel"));
    }

    // Bug: a click sets a filter nobody can filter the dashboard by or the tile doesn't read, which the loader then drops, so the page seems to filter but nothing changes.
    [Theory]
    [InlineData("Tests.Probe", false, "Tests.Channel")]
    [InlineData("Tests.Probe", true, null)]
    [InlineData("Tests.ProbeWithoutFilters", false, null)]
    public async Task A_chart_links_only_to_a_filter_the_dashboard_offers(string widget, bool hidden, string? expected)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1, widget: widget);
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Shared", "Shared", 30) { Filters = hidden ? [] : ["tests.channel"], FiltersByAnyItem = false });
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(
            new BreakdownResult([new ReportBreakdownRow("Web", 3, "web")], ReportFormat.Number) { Filter = "Tests.Channel" });

        var outcome = await harness.Load();

        Assert.Equal(expected, Assert.IsType<BreakdownResult>(outcome.Result).Filter);
    }

    // Bug: someone selects the bar of a form in a workspace they can't view, which sets a filter value they aren't offered, and every tile that
    // reads the filter fails. The second load of the same tile comes from the cache, which holds one result for everyone.
    [Theory]
    [InlineData("bars")]
    [InlineData("lines")]
    [InlineData("columns that are split")]
    [InlineData("parts of columns")]
    public async Task A_chart_item_links_only_to_a_value_the_person_can_choose(string shape)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Shared", "Shared", 30));
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(shape switch
        {
            "lines" => new SeriesResult([new("Web", [], "web"), new("Team", [], "team")], ReportFormat.Number) { Filter = "Tests.Channel" },
            "columns that are split" => new GroupedResult([new("Web", "web"), new("Team", "team")], [new("Part", [3, 2])], ReportFormat.Number) { Filter = "Tests.Channel" },
            "parts of columns" => new GroupedResult([new("Column")], [new("Web", [3], "web"), new("Team", [2], "team")], ReportFormat.Number) { PartFilter = "Tests.Channel" },
            _ => new BreakdownResult([new("Web", 3, "web"), new("Team", 2, "team")], ReportFormat.Number) { Filter = "Tests.Channel" },
        });
        async Task<string> Links(int[] viewable) => (await harness.Load(viewable: viewable)).Result switch
        {
            BreakdownResult breakdown => string.Join("|", breakdown.Rows.Select(row => $"{row.Label}={row.FilterValue}")),
            SeriesResult series => string.Join("|", series.Series.Select(item => $"{item.Name}={item.FilterValue}")),
            GroupedResult { Filter: not null } grouped => string.Join("|", grouped.Categories.Select(item => $"{item.Label}={item.FilterValue}")),
            GroupedResult grouped => string.Join("|", grouped.Parts.Select(item => $"{item.Name}={item.FilterValue}")),
            _ => throw new InvalidOperationException("Not a chart."),
        };

        Assert.Equal("Web=web|Team=team", await Links([ChannelFilter.TeamWorkspace]));
        Assert.Equal("Web=web|Team=", await Links([]));
    }

    [Fact]
    public async Task A_load_that_outlasts_the_timeout_becomes_an_error_tile()
    {
        using var harness = new LoaderHarness(options => options.TileTimeout = TimeSpan.FromSeconds(1));
        harness.Tiles.Add(1);

        // Never completes and ignores its token.
        harness.Probe.Behavior = _ => new TaskCompletionSource<ReportResult>().Task;
        var stopwatch = Stopwatch.StartNew();

        var outcome = await harness.Load();

        Assert.Equal(TileState.Error, outcome.State);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(10), $"The load took {stopwatch.Elapsed}.");
        Assert.Contains(harness.Logger.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("Tests.Probe", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_failed_load_is_logged_with_the_widget_and_tile_only()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(41, properties: """{"name":"secret-property-value"}""");
        var failure = new InvalidOperationException("boom");
        harness.Probe.Behavior = _ => throw failure;

        var outcome = await harness.Load(tileId: 41, filters: new() { ["Tests.Channel"] = ["secret-channel"] });

        Assert.Equal(TileState.Error, outcome.State);
        var entry = Assert.Single(harness.Logger.Entries);
        Assert.Same(failure, entry.Exception);
        Assert.Contains("Tests.Probe", entry.Message, StringComparison.Ordinal);
        Assert.Contains("41", entry.Message, StringComparison.Ordinal);
        string logged = string.Join("|", entry.State.Select(pair => $"{pair.Key}={pair.Value}").Append(entry.Message));
        Assert.DoesNotContain("secret", logged, StringComparison.Ordinal);
    }

    // Bug: everyone who opens a dashboard at the same moment runs its queries again.
    [Fact]
    public async Task Simultaneous_loads_of_one_tile_run_its_query_once()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        var answer = new TaskCompletionSource<ReportResult>();
        harness.Probe.Behavior = _ => answer.Task;

        Task<TileOutcome>[] loads = [.. Enumerable.Range(0, 5).Select(_ => harness.Load())];
        answer.SetResult(new KpiResult(1, null, ReportFormat.Number));

        Assert.All(await Task.WhenAll(loads), outcome => Assert.Equal(TileState.Loaded, outcome.State));
        Assert.Equal(1, harness.Probe.Calls);
    }

    // Bug: when the first of several loads fails, the others wait until they time out, or show its failure.
    [Fact]
    public async Task A_waiting_load_tries_itself_when_the_one_before_it_failed()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        var failure = new TaskCompletionSource<ReportResult>();
        harness.Probe.Behavior = _ => harness.Probe.Calls == 1 ? failure.Task : Task.FromResult<ReportResult>(new KpiResult(1, null, ReportFormat.Number));

        var first = harness.Load();
        var second = harness.Load();
        failure.SetException(new InvalidOperationException());

        Assert.Equal(TileState.Error, (await first).State);
        Assert.Equal(TileState.Loaded, (await second).State);
    }

    // Bug: every tile shows an error on a site that limits the size of its memory cache.
    [Fact]
    public async Task Tiles_load_and_are_cached_when_the_site_limits_its_memory_cache()
    {
        using var harness = new LoaderHarness();
        harness.Services.GetRequiredService<IOptions<MemoryCacheOptions>>().Value.SizeLimit = 100;
        harness.Tiles.Add(1);

        Assert.Equal(TileState.Loaded, (await harness.Load()).State);
        await harness.Load();

        Assert.Equal(1, harness.Probe.Calls);
    }

    // Bug: checking the same boxes in another order loads again, or a choice of two shows the cached figures of one of them.
    [Theory]
    [InlineData(1, "shop", "web")]
    [InlineData(1, "web", "shop", "web")]
    [InlineData(2, "web")]
    [InlineData(2, "web", "secret-channel")]
    public async Task The_cache_ignores_the_order_of_filter_values_but_not_the_values(int loads, params string[] then)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        await harness.Load(filters: new() { ["Tests.Channel"] = ["web", "shop"] });

        await harness.Load(filters: new() { ["Tests.Channel"] = then });

        Assert.Equal(loads, harness.Probe.Calls);
    }

    [Theory]
    [InlineData("nothing", 1)]
    [InlineData("properties", 2)]
    [InlineData("range", 2)]
    [InlineData("declared filter", 2)]
    [InlineData("undeclared filter", 1)]
    public async Task The_cache_misses_on_settings_range_or_declared_filters_only(string changed, int loads)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1, properties: """{"name":"a"}""");
        harness.Tiles.Add(2, properties: """{"name":"b"}""");
        await harness.Load(filters: new() { ["Tests.Channel"] = ["web"], ["Tests.Region"] = ["eu"] });

        await (changed switch
        {
            "nothing" => harness.Load(filters: new() { ["Tests.Channel"] = ["web"], ["Tests.Region"] = ["eu"] }),
            "properties" => harness.Load(tileId: 2, filters: new() { ["Tests.Channel"] = ["web"], ["Tests.Region"] = ["eu"] }),
            "range" => harness.Load(from: LoaderHarness.Today.AddDays(-7), filters: new() { ["Tests.Channel"] = ["web"], ["Tests.Region"] = ["eu"] }),
            "declared filter" => harness.Load(filters: new() { ["Tests.Channel"] = ["shop"], ["Tests.Region"] = ["eu"] }),
            "undeclared filter" => harness.Load(filters: new() { ["Tests.Channel"] = ["web"], ["Tests.Region"] = ["us"] }),
            _ => throw new ArgumentOutOfRangeException(nameof(changed)),
        });

        Assert.Equal(loads, harness.Probe.Calls);
    }
}
