using CMS.Membership;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.TileProperties;
using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>What a tile does with dashboard filters it doesn't follow: which values it gets, what it says about them, and where its rules are kept.</summary>
public class TileFilterTests
{
    private const string Channel = "Tests.Channel";
    private const int User = 2;

    /// <summary>Dashboard 1 with tile 1, which reads the channel, for everyone; view 1 shows the tile too.</summary>
    /// <param name="rule">The tile's rule for the channel; null when it follows the dashboard.</param>
    /// <param name="view">The view's rule for the channel; null for none.</param>
    /// <param name="hidden">Whether nobody can filter the dashboard by the channel.</param>
    /// <returns>The harness, with a user who may edit signed in.</returns>
    private static async Task<LoaderHarness> WithTile(TileFilterRule? rule, ViewFilterRule? view = null, bool hidden = false)
    {
        var harness = new LoaderHarness(options => options.EmailReports = true);
        harness.SignedIn.UserId = User;
        harness.Tiles.Dashboards.Add(new(1, "Tests.Sales", "Sales", 30) { Filters = hidden ? [] : [Channel], FiltersByAnyItem = false });
        harness.Tiles.Add(1);
        await SetRule(harness, rule);
        harness.Tiles.Views[1] =
            [new(1, "Team", [new(1, 0, 0, 4, 3)], [], [], IsRestricted: false) { Filters = view is null ? new Dictionary<string, ViewFilterRule>() : new() { [Channel] = view } }];
        return harness;
    }

    /// <summary>Gives the saved tile 1 a rule for the channel, written in another case than the filter is registered in.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="rule">The rule; null for none.</param>
    private static async Task SetRule(LoaderHarness harness, TileFilterRule? rule)
    {
        var tile = (await harness.Tiles.Find(1, CancellationToken.None))! with { Title = "Tile", Filters = rule is null ? null : FilterRules.Write(new Dictionary<string, TileFilterRule> { ["tests.channel"] = rule }) };
        await harness.Tiles.ReplaceTiles(1, [tile], [], CancellationToken.None);
    }

    /// <summary>Writes a rule from its mode and values.</summary>
    /// <param name="rule">For example "Fixed:web,shop".</param>
    /// <returns>The mode's name and the values.</returns>
    private static (string Mode, string[] Values) Split(string rule) => (rule.Split(':')[0], rule.Split(':')[^1].Split(',', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Reads a tile's rule from a test case.</summary>
    /// <param name="rule">"Ignore", or for example "Fixed:web,shop".</param>
    /// <returns>The rule.</returns>
    private static TileFilterRule TileRule(string rule) =>
        rule == "Ignore" ? new(TileFilterMode.Ignore, []) : new(Enum.Parse<TileFilterMode>(Split(rule).Mode), Split(rule).Values);

    /// <summary>Reads a view's rule from a test case.</summary>
    /// <param name="rule">For example "Locked:web"; null for none.</param>
    /// <returns>The rule.</returns>
    private static ViewFilterRule? ViewRule(string? rule) => rule is null ? null : new(Enum.Parse<ViewFilterMode>(Split(rule).Mode), Split(rule).Values);

    /// <summary>Lists the tiles as the dashboard's page does.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="viewId">The view; 0 for the whole dashboard.</param>
    /// <returns>The page's answer.</returns>
    private static async Task<TileListResult> ListTiles(LoaderHarness harness, int viewId)
    {
        using var scope = harness.Services.CreateScope();
        var page = ActivatorUtilities.CreateInstance<DashboardPage>(scope.ServiceProvider);
        page.DashboardId = 1;
        return (await page.ListTiles(new DraftArguments { ViewId = viewId }, CancellationToken.None)).Result;
    }

    // Bugs: a tile changes with a filter it should ignore, or its rule opens a view's lock or a person's limit.
    [Theory]
    [InlineData("Ignore", null, false, null, null)]
    [InlineData("Ignore", "Preset:web", false, null, null)]
    [InlineData("Ignore", "Locked:web", false, null, "web")]
    [InlineData("Ignore", null, false, "web", "web")]
    [InlineData("Fixed:web", null, false, null, "web")]
    [InlineData("Fixed:web", null, true, null, "web")]
    [InlineData("Fixed:web", "Preset:shop", false, null, "web")]
    [InlineData("Fixed:web,secret-channel", "Locked:shop,web", false, null, "web")]
    [InlineData("Fixed:web,secret-channel", null, false, "shop,web", "web")]
    public async Task A_tile_with_a_rule_gets_its_own_values_within_locks_and_limits(string rule, string? view, bool hidden, string? limit, string? expected)
    {
        using var harness = await WithTile(TileRule(rule), ViewRule(view), hidden);
        harness.Limits.Channels = _ => limit?.Split(',');

        var outcome = await harness.Load(filters: new() { [Channel] = ["shop"] }, viewId: 1);

        Assert.Equal(TileState.Loaded, outcome.State);
        Assert.Equal(expected, harness.Probe.LastContext!.Filters.TryGetValue(Channel, out var used) ? string.Join(",", used) : null);
    }

    // Bug: a tile whose fixed values are all outside the view's lock shows everything.
    [Fact]
    public async Task Fixed_values_outside_a_lock_give_no_data_and_nothing_is_queried()
    {
        using var harness = await WithTile(TileRule("Fixed:web"), ViewRule("Locked:shop"));

        var outcome = await harness.Load(viewId: 1);

        Assert.IsType<EmptyReportResult>(outcome.Result);
        Assert.Equal(0, harness.Probe.Calls);
    }

    // Bugs: a tile doesn't say that its numbers are only of some values, names values the reader may not see, or the page offers a filter that changes nothing.
    [Theory]
    [InlineData("Ignore", null, false, null)]
    [InlineData("Ignore", "Locked:web", true, null)]
    [InlineData("Fixed:shop,web", null, false, "Always filtered by Channel: Shop, Website")]
    [InlineData("Fixed:shop,web", "Locked:web", true, "Always filtered by Channel: Website")]
    public async Task The_page_offers_a_filter_only_when_it_reaches_a_tile_and_tells_fixed_values(string rule, string? view, bool offered, string? text)
    {
        using var harness = await WithTile(TileRule(rule), ViewRule(view));

        var page = await ListTiles(harness, viewId: 1);

        Assert.Equal(offered, page.Filters.Any(filter => filter.Identifier == Channel));
        var tile = Assert.Single(page.Tiles);
        Assert.Equal(offered ? [Channel] : [], tile.Filters);
        Assert.Equal(text, tile.FixedFilters.SingleOrDefault()?.Text);
    }

    // Bug: a tile tells someone the names of values a developer keeps from them.
    [Fact]
    public async Task Fixed_values_outside_a_persons_limit_are_not_named()
    {
        using var harness = await WithTile(TileRule("Fixed:shop,web"));
        harness.Limits.Channels = _ => ["web"];

        Assert.Equal("Always filtered by Channel: Website", Assert.Single(Assert.Single((await ListTiles(harness, 0)).Tiles).FixedFilters).Text);
    }

    // Bug: an email names a filter at the top, and nothing says that a tile below doesn't follow it.
    [Theory]
    [InlineData("Ignore", "Not filtered by Channel.")]
    [InlineData("Fixed:web", "Always filtered by Channel: Website.")]
    public async Task An_email_says_which_tiles_do_not_follow_its_filter(string rule, string note)
    {
        using var harness = await WithTile(TileRule(rule));
        harness.Audience.Add(User, "Reader", [SystemPermissions.VIEW, "Tests.Secret"], email: "reader@example.com");
        harness.Subscriptions.Items.Add(new Subscription(1, 1, User, new ReportSchedule(ReportFrequency.Daily, DayOfWeek.Sunday, 8),
            new Dictionary<string, IReadOnlyList<string>> { [Channel] = ["shop"] }, new DateTime(2026, 1, 1)));

        await harness.SendDue();

        string text = Assert.Single(harness.Emails.Queue).PlainTextBody;
        Assert.Contains(note, text);
        Assert.Equal(rule == "Ignore", text.Contains("Not filtered by", StringComparison.Ordinal));
    }

    // Bugs: a rule never reaches the saved dashboard, a later change of the title drops it, or a tile is fixed to nothing or to a value that doesn't exist.
    [Fact]
    public async Task Rules_are_checked_and_saved_with_the_tile()
    {
        using var harness = await WithTile(null);
        using var scope = harness.Services.CreateScope();
        var commands = scope.ServiceProvider.GetRequiredService<DashboardCommands>();
        Task<string?> Save(Dictionary<string, TileFilterRule>? rules) =>
            commands.SaveProperties(1, true, 1, LoaderHarness.AllowedAll(User), "Renamed", null, null, null, CancellationToken.None, rules);

        Assert.NotNull(await Save(new() { [Channel] = TileRule("Fixed:") }));
        Assert.NotNull(await Save(new() { [Channel] = TileRule("Fixed:nowhere") }));
        Assert.NotNull(await Save(new() { ["Tests.Region"] = TileRule("Fixed:eu") }));
        Assert.Null((await commands.Find(1, 1, CancellationToken.None))!.Filters);

        Assert.Null(await Save(new() { [Channel] = TileRule("Fixed:web") }));
        Assert.Null(await Save(null));
        await scope.ServiceProvider.GetRequiredService<DashboardDrafts>().Save(1, false, (_, _) => Task.FromResult<string?>(null), CancellationToken.None);
        Assert.Equal(["web"], (await harness.Tiles.Find(1, CancellationToken.None))!.FindFilter(Channel)!.Values);

        Assert.Null(await Save([]));
        Assert.Null((await commands.Find(1, 1, CancellationToken.None))!.FindFilter(Channel));
    }

    // Bugs: applying the properties panel unchanged loses a rule or mixes up two filters, or a tile set to chosen values without one is stored as following the dashboard.
    [Fact]
    public void The_properties_panel_gives_back_the_rules_it_shows()
    {
        using var harness = new LoaderHarness();
        var filters = harness.Services.GetRequiredService<ReportRegistry>().Filters.Where(filter => filter.Identifier is Channel or "Tests.Region").ToList();
        var stored = new Dictionary<string, TileFilterRule> { [Channel] = TileRule("Fixed:shop,web"), ["Tests.Region"] = TileRule("Ignore") };

        var model = TilePropertiesModel.From("Title", null, null, stored);
        Assert.Equal(FilterRules.Write(stored), FilterRules.Write(model.ToFilterRules(filters).Rules));

        // Values left over from before the filter was ignored aren't stored.
        model.TileFilterRules = [new("tests.channel", true, ["web"])];
        Assert.Empty(model.ToFilterRules(filters).Rules[Channel].Values);

        model.TileFilterRules = [new(Channel, false, [])];
        Assert.Contains("Channel", model.ToFilterRules(filters).Problem);
    }

    // Bug: a rule whose filter is written in another letter case, as identifiers may be, is lost when an editor applies the panel.
    [Fact]
    public void The_properties_panel_keeps_a_rule_whose_filter_is_written_in_another_case()
    {
        using var harness = new LoaderHarness();
        var filters = harness.Services.GetRequiredService<ReportRegistry>().Filters.Where(filter => filter.Identifier is Channel).ToList();
        var model = TilePropertiesModel.From("Title", null, null, new Dictionary<string, TileFilterRule> { ["tests.channel"] = TileRule("Fixed:web") });

        Assert.Equal(["web"], model.ToFilterRules(filters).Rules[Channel].Values);
    }

    // Bug: a value of a tile that was deleted, or that the editor isn't offered, gets no name or the wrong one.
    [Fact]
    public async Task The_properties_panel_names_the_values_a_tile_has()
    {
        using var harness = await WithTile(TileRule("Fixed:web,gone"));
        using var scope = harness.Services.CreateScope();
        var tile = (await harness.Tiles.Find(1, CancellationToken.None))!;

        var listed = await scope.ServiceProvider.GetRequiredService<DashboardFilters>().ListFor(tile, await harness.Tiles.FindDashboard(1, CancellationToken.None), new ReportFilterContext(User, _ => Task.FromResult(true)), CancellationToken.None);

        var channel = listed.Single(filter => filter.Identifier == Channel);
        Assert.Contains(channel.Options, option => option is { Value: "web", Label: "Website" });
        Assert.Equal(["web"], channel.Rule!.Values.Select(option => option.Value));
    }

    // Bug: an assistant that reads a dashboard and saves it back opens every tile that had fixed values.
    [Fact]
    public async Task An_assistant_gives_back_the_rules_it_read()
    {
        using var harness = await WithTile(TileRule("Fixed:web"));
        using var scope = harness.Services.CreateScope();
        var assistant = scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>();

        var read = await assistant.GetDashboard("Tests.Sales", CancellationToken.None);
        Assert.Null((await assistant.Save(read!, replace: true, CancellationToken.None)).Problems);

        var rule = Assert.Single(await harness.Tiles.List(1, CancellationToken.None)).FindFilter(Channel);
        Assert.Equal(TileFilterMode.Fixed, rule!.Mode);
        Assert.Equal(["web"], rule.Values);
    }

    /// <summary>Rules a definition can't have.</summary>
    public static TheoryData<string, TileFilter> WrongRules => new() { { "Tests.Region", TileFilter.Ignored }, { Channel, TileFilter.Fixed() } };

    // Bug: a misspelled filter in a dashboard written in code is stored, and the tile silently follows the dashboard.
    [Theory]
    [MemberData(nameof(WrongRules))]
    public async Task A_definition_with_a_rule_that_can_not_work_is_refused(string filter, TileFilter rule)
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();
        var definition = new DashboardDefinition("Tests.Wrong", "Wrong",
            [new("Tests.Probe", "Tile", 0, 0, 4, 3) { Filters = new Dictionary<string, TileFilter> { [filter] = rule } }]);

        await Assert.ThrowsAnyAsync<ArgumentException>(() => scope.ServiceProvider.GetRequiredService<DashboardProvisioner>().Ensure(definition, CancellationToken.None));
    }
}
