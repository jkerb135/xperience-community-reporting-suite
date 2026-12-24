using CMS.Membership;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>What a view does with the dashboard's filters: which values its tiles get, and that nobody gets around a lock.</summary>
public class ViewFilterTests
{
    private const string Channel = "Tests.Channel";
    private const int Editor = 2;
    private const int Seller = 3;

    /// <summary>Dashboard 1 with tile 1, which reads the channel. Only the editor sees the whole of it; view 1 is for the seller, view 2 for user 9.</summary>
    /// <param name="rule">The rule of view 1 for the channel; null for none.</param>
    /// <param name="hidden">Whether nobody can filter the dashboard by the channel.</param>
    /// <returns>The harness, with the seller signed in.</returns>
    private static LoaderHarness WithView(ViewFilterRule? rule, bool hidden = false)
    {
        var harness = new LoaderHarness(options => options.EmailReports = true);
        harness.Tiles.Dashboards.Add(new(1, "Tests.Sales", "Sales", 30) { Audience = new SheetAudience(true, [], [Editor]), Filters = hidden ? [] : [Channel], FiltersByAnyItem = false });
        harness.Tiles.Add(1);
        harness.Tiles.Views[1] =
        [
            new(1, "Team", [new(1, 0, 0, 4, 3)], [], [Seller]) { Filters = rule is null ? new Dictionary<string, ViewFilterRule>() : new() { ["tests.channel"] = rule } },
            new(2, "Others", [new(1, 0, 0, 4, 3)], [], [9]),
        ];
        harness.SignedIn.UserId = Seller;
        return harness;
    }

    /// <summary>Splits values written in one text.</summary>
    /// <param name="values">The values with commas between them; empty for no value, null for nothing sent.</param>
    /// <returns>The filter values by filter.</returns>
    private static Dictionary<string, IReadOnlyList<string>> Sent(string? values) =>
        values is null ? [] : new() { [Channel] = values.Split(',', StringSplitOptions.RemoveEmptyEntries) };

    /// <summary>Runs a command of the dashboard's page as the signed-in user, in a scope of its own.</summary>
    /// <typeparam name="T">What the command gives.</typeparam>
    /// <param name="harness">The harness.</param>
    /// <param name="command">The command.</param>
    /// <returns>Its answer.</returns>
    private static async Task<T> OnPage<T>(LoaderHarness harness, Func<DashboardPage, Task<T>> command)
    {
        using var scope = harness.Services.CreateScope();
        var page = ActivatorUtilities.CreateInstance<DashboardPage>(scope.ServiceProvider);
        page.DashboardId = 1;
        return await command(page);
    }

    // Bugs: a crafted request opens a lock or narrows a view by a filter it doesn't have, "All" can't be chosen over a preset, a lock widens a person's limit, or a deleted value counts as "All".
    [Theory]
    [InlineData("Locked", "web", "shop", false, null, "web")]
    [InlineData("Locked", "web", "", false, null, "web")]
    [InlineData("Locked", "web", "shop", true, null, "web")]
    [InlineData("Locked", "deleted", null, false, null, "deleted")]
    [InlineData("Locked", "web,shop", null, false, "shop,secret-channel", "shop")]
    [InlineData("Preset", "web", null, false, null, "web")]
    [InlineData("Preset", "web", "", false, null, null)]
    [InlineData("Preset", "web", "shop", false, null, "shop")]
    [InlineData("Preset", "web", null, true, null, null)]
    [InlineData("Preset", "team,web", "team", false, null, "team")]
    [InlineData("Preset", "web", "", false, "shop", "shop")]
    [InlineData("Excluded", "", "shop", false, null, null)]
    [InlineData("Excluded", "", "shop", false, "web,shop", "shop,web")]
    public async Task A_tile_gets_the_values_its_view_leaves(string mode, string values, string? sent, bool hidden, string? limit, string? expected)
    {
        using var harness = WithView(new(Enum.Parse<ViewFilterMode>(mode), values.Split(',', StringSplitOptions.RemoveEmptyEntries)), hidden);
        harness.Limits.Channels = _ => limit?.Split(',');

        var outcome = await harness.Load(filters: Sent(sent), viewId: 1);

        Assert.Equal(TileState.Loaded, outcome.State);
        string? got = harness.Probe.LastContext!.Filters.TryGetValue(Channel, out var used) ? string.Join(",", used) : null;
        Assert.Equal(expected, got);
    }

    // Bug: a lock on values the person may not see falls back to everything, or to their own values.
    [Fact]
    public async Task A_lock_outside_a_persons_limit_gives_no_data_and_nothing_is_queried()
    {
        using var harness = WithView(new(ViewFilterMode.Locked, ["web"]));
        harness.Limits.Channels = _ => ["shop"];

        var outcome = await harness.Load(viewId: 1);

        Assert.IsType<EmptyReportResult>(outcome.Result);
        Assert.Equal(0, harness.Probe.Calls);
    }

    // Bug: someone who sees only a locked view opens the lock by asking for the whole dashboard, another view, or no view.
    [Theory]
    [InlineData(0, null)]
    [InlineData(2, null)]
    [InlineData(99, null)]
    [InlineData(null, "web")]
    public async Task A_lock_cannot_be_avoided_by_naming_another_view(int? viewId, string? expected)
    {
        using var harness = WithView(new(ViewFilterMode.Locked, ["web"]));

        var outcome = await harness.Load(viewId: viewId);

        Assert.Equal(expected is null ? TileState.NotFound : TileState.Loaded, outcome.State);
        Assert.Equal(expected, harness.Probe.LastContext?.Filters[Channel].Single());
    }

    // Bug: a chart in a view that locks or leaves out its filter still looks clickable, and a click changes nothing.
    [Theory]
    [InlineData("Locked", null)]
    [InlineData("Excluded", null)]
    [InlineData("Preset", Channel)]
    public async Task A_chart_offers_its_filter_only_where_it_can_be_changed(string mode, string? expected)
    {
        using var harness = WithView(new(Enum.Parse<ViewFilterMode>(mode), ["web"]));
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new BreakdownResult([new ReportBreakdownRow("Web", 3, "web")], ReportFormat.Number) { Filter = Channel });

        var outcome = await harness.Load(viewId: 1);

        Assert.Equal(expected, Assert.IsType<BreakdownResult>(outcome.Result).Filter);
    }

    // Bug: the view opens with a value the person isn't offered, and the chart item that stands for it can't be selected to go back to it.
    [Fact]
    public async Task A_chart_item_links_to_a_value_the_view_opens_with()
    {
        using var harness = WithView(new(ViewFilterMode.Preset, ["team"]));
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new BreakdownResult([new ReportBreakdownRow("Team", 3, "team")], ReportFormat.Number) { Filter = Channel });

        var outcome = await harness.Load(viewId: 1);

        Assert.Equal("team", Assert.IsType<BreakdownResult>(outcome.Result).Rows.Single().FilterValue);
    }

    // Bugs: the editor's preview, an export or the readers' page ignores the lock; or the page keeps a tile's unlocked numbers when the view changes.
    [Fact]
    public async Task A_lock_set_in_the_panel_applies_to_the_draft_then_to_the_saved_view_and_its_exports()
    {
        using var harness = WithView(null);
        harness.SignedIn.UserId = Editor;
        async Task<string?> Values(bool draft, bool export = false)
        {
            var arguments = new ExportTileArguments { TileId = 1, ViewId = 1, From = "2026-06-01", To = "2026-06-15", Draft = draft };
            int before = harness.Probe.Calls;
            _ = export
                ? (object)await OnPage(harness, page => page.ExportTile(arguments, CancellationToken.None))
                : await OnPage(harness, page => page.LoadTile(arguments, CancellationToken.None));
            Assert.Equal(before + 1, harness.Probe.Calls);
            return harness.Probe.LastContext!.Filters.TryGetValue(Channel, out var used) ? string.Join(",", used) : null;
        }

        async Task<string> Version(int viewId) =>
            Assert.Single((await OnPage(harness, page => page.ListTiles(new DraftArguments { ViewId = viewId }, CancellationToken.None))).Result.Tiles).Version;

        Assert.Equal(await Version(0), await Version(1));
        Assert.Null((await OnPage(harness, page => page.SaveView(new SaveViewArguments { ViewId = 1, Filters = new() { [Channel] = new() { Mode = "Locked", Values = ["web"] } } }, CancellationToken.None))).Result.Message);
        Assert.Equal("web", await Values(draft: true));
        Assert.Null(await Values(draft: false));

        // A change of something else keeps the lock.
        Assert.Null((await OnPage(harness, page => page.SaveView(new SaveViewArguments { ViewId = 1, Name = "Renamed" }, CancellationToken.None))).Result.Message);
        Assert.True((await OnPage(harness, page => page.SaveDraft(new SaveDraftArguments(), CancellationToken.None))).Result.Saved);
        Assert.NotEqual(await Version(0), await Version(1));

        harness.SignedIn.UserId = Seller;
        Assert.Equal("web", await Values(draft: false, export: true));
        var shown = Assert.Single((await OnPage(harness, page => page.ListTiles(new DraftArguments(), CancellationToken.None))).Result.Filters);
        Assert.True(shown.Rule!.IsLocked);
        Assert.Equal("Website", Assert.Single(shown.Rule.Values).Label);
    }

    // Bug: a hidden filter's lock narrows the numbers and nothing on the page says so; or a preset, which has no effect there, is shown.
    [Theory]
    [InlineData("Locked", true)]
    [InlineData("Preset", false)]
    public async Task The_page_names_a_hidden_filter_only_when_the_view_locks_it(string mode, bool named)
    {
        using var harness = WithView(new(Enum.Parse<ViewFilterMode>(mode), ["web"]), hidden: true);

        var answer = await OnPage(harness, page => page.ListTiles(new DraftArguments(), CancellationToken.None));

        Assert.Equal(named, answer.Result.Filters.Any(filter => filter.Rule is { IsLocked: true }));
        Assert.Equal(named ? 1 : 0, answer.Result.Filters.Count);
    }

    // Bugs: a view is locked to a value that doesn't exist, or to nothing, so it never shows data; or a choice this version doesn't know is stored as another one.
    [Theory]
    [InlineData(Channel, "Locked", "nowhere")]
    [InlineData(Channel, "Locked", null)]
    [InlineData(Channel, null, "web")]
    [InlineData(Channel, "7", "web")]
    [InlineData("Tests.Gone", "Locked", "web")]
    public async Task A_rule_without_a_real_value_choice_or_filter_is_refused(string filter, string? mode, string? value)
    {
        using var harness = WithView(null);
        harness.SignedIn.UserId = Editor;

        var answer = await OnPage(harness, page => page.SaveView(
            new SaveViewArguments { ViewId = 1, Filters = new() { [filter] = new() { Mode = mode, Values = value is null ? [] : [value] } } }, CancellationToken.None));

        Assert.NotNull(answer.Result.Message);
        Assert.Empty(harness.Tiles.Views[1][0].Filters);
    }

    // Bugs: readers are still offered a filter the view leaves out, the page keeps the numbers filtered by it, or the editor can't find it to take it back.
    [Fact]
    public async Task A_filter_a_view_leaves_out_is_gone_for_readers_and_stays_for_the_editor()
    {
        using var harness = WithView(null);
        harness.SignedIn.UserId = Editor;
        Task<TileListResult> Listed(bool draft) => OnPage(harness, async page => (await page.ListTiles(new DraftArguments { ViewId = 1, Draft = draft }, CancellationToken.None)).Result);
        string version = Assert.Single((await Listed(draft: false)).Tiles).Version;

        Assert.Null((await OnPage(harness, page => page.SaveView(new SaveViewArguments { ViewId = 1, Filters = new() { [Channel] = new() { Mode = "Excluded", Values = ["web"] } } }, CancellationToken.None))).Result.Message);

        var edited = await Listed(draft: true);
        Assert.Empty(edited.Filters);
        Assert.NotEqual(version, Assert.Single(edited.Tiles).Version);
        Assert.Single((await Listed(draft: false)).Filters);
        var panel = (await OnPage(harness, page => page.ListViewFilters(new ViewArguments { ViewId = 1 }, CancellationToken.None))).Result;
        Assert.Equal(Channel, Assert.Single(panel.OfDashboard));
        var rule = Assert.Single(panel.Rules);
        Assert.Equal((Channel, "Excluded", 0), (rule.Key, rule.Value.Mode, rule.Value.Values.Count));
        Assert.NotEmpty(Assert.Single(panel.Filters).Options);
    }

    // Bugs: the panel finds no rule stored with other letters, hides one whose filter no tile reads or that no longer exists, or lists another view's.
    [Fact]
    public async Task The_panel_of_a_view_lists_every_rule_the_view_has()
    {
        using var harness = WithView(new(ViewFilterMode.Locked, ["web"]));
        harness.SignedIn.UserId = Editor;
        var team = harness.Tiles.Views[1][0];
        harness.Tiles.Views[1] =
        [
            team with { Filters = new Dictionary<string, ViewFilterRule>(team.Filters) { ["Tests.Country"] = new(ViewFilterMode.Excluded, []), ["Tests.Gone"] = new(ViewFilterMode.Preset, ["x"]) } },
            harness.Tiles.Views[1][1],
        ];

        var panel = (await OnPage(harness, page => page.ListViewFilters(new ViewArguments { ViewId = 1 }, CancellationToken.None))).Result;

        Assert.Equal([Channel, "Tests.Country", "Tests.Gone"], panel.Rules.Keys.Order());
        Assert.Equal(panel.Rules.Keys.Order(), panel.Filters.Select(filter => filter.Identifier).Order());
        Assert.Empty((await OnPage(harness, page => page.ListViewFilters(new ViewArguments { ViewId = 2 }, CancellationToken.None))).Result.Rules);

        // What the panel sends back unchanged is accepted.
        Assert.Null((await OnPage(harness, page => page.SaveView(new SaveViewArguments { ViewId = 1, Filters = new(panel.Rules) }, CancellationToken.None))).Result.Message);
    }

    // Bug: a new view made from a locked one is refused, because the editor isn't offered the value, and nothing in the panel can be changed to go on.
    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(0, false)]
    public async Task A_new_view_can_take_over_the_values_of_the_view_it_starts_from(int startedFrom, bool accepted)
    {
        using var harness = WithView(new(ViewFilterMode.Locked, ["team"]));
        harness.SignedIn.UserId = Editor;

        var answer = await OnPage(harness, page => page.SaveView(new SaveViewArguments
        {
            Name = "Copy",
            TileIds = [1],
            Filters = new() { [Channel] = new() { Mode = "Locked", Values = ["team"] } },
            StartedFrom = startedFrom,
        }, CancellationToken.None));

        Assert.Equal(accepted, answer.Result.Message is null);
    }

    // Bug: an email applies, or names, a value its reader saved before the view left the filter out.
    [Fact]
    public async Task An_email_leaves_out_a_filter_its_readers_view_does_not_have()
    {
        using var harness = WithView(new(ViewFilterMode.Excluded, []));
        harness.Probe.Behavior = _ => Task.FromResult(ReportResult.Empty($"Got: {string.Join(",", harness.Probe.LastContext!.Filters.GetValueOrDefault(Channel) ?? ["all"])}"));
        harness.Audience.Add(Seller, "Seller", [SystemPermissions.VIEW, "Tests.Secret"], email: "seller@example.com");
        harness.Subscriptions.Items.Add(new Subscription(1, 1, Seller, new ReportSchedule(ReportFrequency.Daily, DayOfWeek.Sunday, 8), Sent("shop"), new DateTime(2026, 1, 1)));

        await harness.SendDue();

        string text = Assert.Single(harness.Emails.Queue).PlainTextBody;
        Assert.Contains("Got: all", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Channel:", text, StringComparison.Ordinal);
    }

    // Bug: an email shows all data, or doesn't say that its numbers are only of the view's part.
    [Theory]
    [InlineData("Locked", "shop", "Channel: Website", "Got: web")]
    [InlineData("Preset", null, "Channel: Website", "Got: web")]
    [InlineData("Preset", "shop", "Channel: Shop", "Got: shop")]
    public async Task An_email_applies_and_names_the_filters_of_its_readers_view(string mode, string? chosen, string named, string got)
    {
        using var harness = WithView(new(Enum.Parse<ViewFilterMode>(mode), ["web"]));
        harness.Probe.Behavior = _ => Task.FromResult(ReportResult.Empty($"Got: {string.Join(",", harness.Probe.LastContext!.Filters.GetValueOrDefault(Channel) ?? ["all"])}"));
        harness.Audience.Add(Seller, "Seller", [SystemPermissions.VIEW, "Tests.Secret"], email: "seller@example.com");
        harness.Subscriptions.Items.Add(new Subscription(1, 1, Seller, new ReportSchedule(ReportFrequency.Daily, DayOfWeek.Sunday, 8), Sent(chosen), new DateTime(2026, 1, 1)));

        await harness.SendDue();

        string text = Assert.Single(harness.Emails.Queue).PlainTextBody;
        Assert.Contains(named, text);
        Assert.Contains(got, text);
    }
}
