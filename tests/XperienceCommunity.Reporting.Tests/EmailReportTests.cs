using System.Net;
using System.Text.Json;

using CMS.Membership;

using Kentico.Xperience.Admin.Base.FormAnnotations;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Tests;

[assembly: RegisterReportWidget<SignedInWidget>("Tests.SignedIn", "Signed in", Permission = "Tests.Secret")]
[assembly: RegisterReportWidget<SignedInWidget>("Tests.FormMarketing", "Form marketing", Permission = ReportingPermissions.MarketingData)]
[assembly: RegisterReportWidget<UnfilteredWidget>("Tests.Unfiltered", "Unfiltered", Permission = "Tests.Secret")]
[assembly: RegisterReportWidget<UnfilteredWidget>("Tests.Open", "Open")]

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Dashboards sent by email: who gets which figures, when, and what the email holds.</summary>
public class EmailReportTests
{
    private const string Bar = """{"kind":"Bar","measures":["Count"],"groupBy":["Country"]}""";

    private static readonly ReportSchedule everyMorning = new(ReportFrequency.Daily, DayOfWeek.Sunday, 8);

    private static readonly DateTime longAgo = new(2026, 1, 1);

    /// <summary>Dashboard 1, shared, and dashboard 2, in workspace 5, without tiles and subscribers.</summary>
    /// <param name="now">The time and time zone of the server; early afternoon of 15 June 2026 when null.</param>
    /// <param name="on">Whether the site sends dashboards by email.</param>
    /// <param name="currencyCode">The currency of the site.</param>
    /// <returns>The harness.</returns>
    internal static LoaderHarness WithDashboards(DateTimeOffset? now = null, bool on = true, string currencyCode = "USD")
    {
        var harness = new LoaderHarness(options => options.IncludeDigitalCommerce(currencyCode).EmailReports = on, now);
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Shared", "Shared dashboard", 30) { Filters = ["Tests.Channel"] });
        harness.Tiles.Dashboards.Add(new StoredDashboard(2, "Team", "Team dashboard", 30, 5) { Filters = ["Tests.Channel"] });
        return harness;
    }

    /// <summary>Adds a user with an email address and a subscription whose last report was long ago.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="id">The ID of the user and the subscription; the address is made from it.</param>
    /// <param name="permissions">The user's permissions; all that dashboard and tiles need when null.</param>
    /// <param name="workspaces">The workspaces the user can view; none when null.</param>
    /// <param name="dashboardId">The dashboard.</param>
    /// <param name="schedule">The schedule; every morning when null.</param>
    /// <param name="filters">The saved filter values; none when null.</param>
    internal static void Subscribe(LoaderHarness harness, int id, string[]? permissions = null, int[]? workspaces = null, int dashboardId = 1, ReportSchedule? schedule = null,
        Dictionary<string, IReadOnlyList<string>>? filters = null)
    {
        harness.Audience.Add(id, $"User {id}", permissions ?? [SystemPermissions.VIEW, "Tests.Secret"], workspaces, email: Address(id));
        harness.Subscriptions.Items.Add(new Subscription(id, dashboardId, id, schedule ?? everyMorning, filters ?? [], longAgo));
    }

    /// <summary>Gives a subscriber's address.</summary>
    /// <param name="id">The user's ID.</param>
    /// <returns>The address.</returns>
    private static string Address(int id) => $"user{id}@example.com";

    /// <summary>What the panel sends to change to an email on Mondays at 8.</summary>
    /// <param name="recipients">The users who get it.</param>
    /// <returns>The request.</returns>
    private static SubscriptionRequest Weekly(params int[] recipients) =>
        new() { Recipients = [.. recipients], Frequency = "Weekly", Weekday = 1, Hour = 8 };

    // Bug: a report goes to someone who lost access to the dashboard.
    [Fact]
    public async Task A_dashboard_goes_only_to_subscribers_who_can_open_it()
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1, dashboardId: 1);
        harness.Tiles.Add(2, dashboardId: 2);
        Subscribe(harness, 1);
        Subscribe(harness, 2, permissions: ["Tests.Secret"]);
        Subscribe(harness, 3, workspaces: [5], dashboardId: 2);
        Subscribe(harness, 4, workspaces: [6], dashboardId: 2);

        // Disabled users and those without administration access aren't in the audience.
        harness.Subscriptions.Items.Add(new Subscription(5, 1, 5, everyMorning, new Dictionary<string, IReadOnlyList<string>>(), longAgo));

        await harness.SendDue();

        Assert.Equal([Address(1), Address(3)], harness.Emails.Queue.Select(email => email.Recipients).Order());
    }

    // Bug: the shared cache gives a subscriber the figures of someone with more access.
    [Fact]
    public async Task An_email_leaves_out_the_tiles_its_reader_may_not_see_and_isnt_sent_without_any()
    {
        using var harness = WithDashboards();
        harness.Probe.Workspaces = _ => [new(typeof(object), 5)];
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new KpiResult(731, null, ReportFormat.Number));
        harness.Tiles.Add(1);
        await harness.Tiles.SaveProperties(1, "Form totals", null, null, null);
        harness.Tiles.Add(2, widget: "Tests.Open");
        Subscribe(harness, 1, workspaces: [5]);
        Subscribe(harness, 2, permissions: [SystemPermissions.VIEW], workspaces: [5]);
        harness.Tiles.Add(3, dashboardId: 2);
        Subscribe(harness, 4, permissions: [SystemPermissions.VIEW], workspaces: [5], dashboardId: 2);

        await harness.SendDue();

        var bodies = harness.Emails.Queue.ToDictionary(email => email.Recipients, email => email.Body + email.PlainTextBody);
        Assert.Contains("731", bodies[Address(1)]);
        Assert.Contains("Form totals", bodies[Address(1)]);
        Assert.DoesNotContain("731", bodies[Address(2)]);
        Assert.DoesNotContain("Form totals", bodies[Address(2)]);
        Assert.DoesNotContain(Address(4), bodies.Keys);
    }

    // Bug: a tile that is empty because of the data source's own rule sends people looking for a longer range, on the dashboard or in the email.
    [Theory]
    [InlineData("""{"kind":"Table","measures":["Count"],"groupBy":["Country"]}""")]
    [InlineData("""{"kind":"Table","measures":["Count"],"groupBy":["Country"],"date":"Changed"}""")]
    public async Task An_empty_tile_gives_the_data_sources_own_advice_on_the_dashboard_and_in_the_email(string view)
    {
        using var harness = WithDashboards();
        harness.Tiles.AddSource(1, view);
        harness.Source.AnswerWith();
        Subscribe(harness, 1);

        var tile = await harness.Load();
        await harness.SendDue();

        Assert.Equal("Contacts show once they agree.", Assert.IsType<EmptyReportResult>(tile.Result).Hint);
        var email = Assert.Single(harness.Emails.Queue);
        Assert.Contains("Contacts show once they agree.", email.Body);
        Assert.Contains("Contacts show once they agree.", email.PlainTextBody);
    }

    // Bug: a store in euros sees its amounts in dollars, on the dashboard, in the exported file or in the email.
    [Fact]
    public async Task Amounts_show_the_currency_of_the_site_everywhere()
    {
        using var harness = WithDashboards(currencyCode: "eur");
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Amount"]}""");
        harness.Source.AnswerWith([731.5m]);
        Subscribe(harness, 1);

        var tile = await harness.Load();
        var export = await harness.Export("Tests.Secret", ReportingPermissions.Export);
        await harness.SendDue();

        Assert.Equal("EUR", Assert.IsType<KpiResult>(tile.Result).Format.CurrencyCode);
        Assert.Contains("(EUR)", export.Content);
        Assert.Contains("731.50 EUR", Assert.Single(harness.Emails.Queue).PlainTextBody);
    }

    // Bug: a report is sent although nobody could tell whether its reader may see it.
    [Theory]
    [InlineData(SystemPermissions.VIEW)]
    [InlineData("Tests.Secret")]
    public async Task Nothing_is_sent_when_a_permission_check_fails(string broken)
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1);
        Subscribe(harness, 1);
        harness.Audience.Broken = broken;

        await harness.SendDue();

        Assert.Empty(harness.Emails.Queue);
        Assert.Contains(harness.SenderLogger.Entries, entry => entry.Exception is not null);
    }

    // Bug: people get an email that holds only messages about tiles nobody configured.
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task No_email_is_sent_when_every_tile_needs_configuring(bool hasOther, int expected)
    {
        using var harness = WithDashboards();
        harness.Tiles.AddSource(1, view: null);
        if (hasOther)
        {
            harness.Tiles.Add(2);
        }

        Subscribe(harness, 1);

        await harness.SendDue();

        Assert.Equal(expected, harness.Emails.Queue.Count);
    }

    // Bug: every tile with a drop-down of a workspace's forms fails in the email, because its settings can only be checked for a signed-in user.
    [Fact]
    public async Task A_tile_whose_settings_rules_need_a_signed_in_user_loads_for_a_subscriber()
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1, properties: """{"form":"contact-us"}""", widget: "Tests.SignedIn");
        Subscribe(harness, 1);

        // The same tile on the dashboard, where the rules do run.
        Assert.Equal(TileState.Error, (await harness.Load()).State);

        await harness.SendDue();

        Assert.Contains("731", Assert.Single(harness.Emails.Queue).Body);
    }

    // Bug: two servers send the same report, or a site that was down for days sends one email per missed day.
    [Fact]
    public async Task Overlapping_runs_after_days_of_downtime_send_one_report()
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1);
        Subscribe(harness, 1);

        // Both runs find the report unsent before either records it.
        var bothRead = new TaskCompletionSource();
        int runs = 0;
        harness.Subscriptions.AfterList = () =>
        {
            if (++runs == 2)
            {
                bothRead.SetResult();
            }

            return bothRead.Task.WaitAsync(TimeSpan.FromSeconds(10));
        };

        await Task.WhenAll(harness.SendDue(), harness.SendDue());
        await harness.SendDue();

        Assert.Single(harness.Emails.Queue);
        Assert.Equal(new DateOnly(2026, 6, 14), harness.Probe.LastContext!.To);
    }

    // Bug: a report covers the wrong days, or today, which isn't over.
    [Theory]
    [InlineData(ReportFrequency.Daily, "2026-06-15T08:00", "2026-06-14", "2026-06-14")]
    [InlineData(ReportFrequency.Daily, "2026-06-15T07:59", "2026-06-13", "2026-06-13")]
    [InlineData(ReportFrequency.Daily, "2028-03-01T09:00", "2028-02-29", "2028-02-29")]
    [InlineData(ReportFrequency.Weekly, "2026-06-15T09:00", "2026-06-08", "2026-06-14")]
    [InlineData(ReportFrequency.Weekly, "2026-06-15T07:00", "2026-06-01", "2026-06-07")]
    [InlineData(ReportFrequency.Weekly, "2026-07-05T09:00", "2026-06-22", "2026-06-28")]
    [InlineData(ReportFrequency.Monthly, "2026-07-31T09:00", "2026-06-01", "2026-06-30")]
    [InlineData(ReportFrequency.Monthly, "2028-03-01T08:00", "2028-02-01", "2028-02-29")]
    [InlineData(ReportFrequency.Monthly, "2026-03-01T07:00", "2026-01-01", "2026-01-31")]
    [InlineData(ReportFrequency.Monthly, "2027-01-01T08:00", "2026-12-01", "2026-12-31")]
    public async Task A_report_covers_the_last_complete_period(object frequency, string now, string from, string to)
    {
        using var harness = WithDashboards(new DateTimeOffset(DateTime.Parse(now), TimeSpan.FromHours(-4)));
        harness.Tiles.Add(1);
        Subscribe(harness, 1, schedule: new ReportSchedule((ReportFrequency)frequency, DayOfWeek.Monday, 8));

        // Far enough back for the earliest case.
        harness.Subscriptions.Items[0] = harness.Subscriptions.Items[0] with { LastDue = new DateTime(2025, 1, 1) };

        await harness.SendDue();

        Assert.Equal((DateOnly.Parse(from), DateOnly.Parse(to)), (harness.Probe.LastContext!.From, harness.Probe.LastContext.To));
    }

    // Bug: the hour that repeats when clocks go back sends the report a second time.
    [Fact]
    public async Task The_repeated_hour_of_a_clock_change_sends_one_report()
    {
        using var before = WithDashboards(new DateTimeOffset(2026, 11, 1, 1, 30, 0, TimeSpan.FromHours(-4)));
        using var after = WithDashboards(new DateTimeOffset(2026, 11, 1, 1, 15, 0, TimeSpan.FromHours(-5)));
        before.Tiles.Add(1);
        after.Tiles.Add(1);
        Subscribe(before, 1, schedule: everyMorning with { Hour = 1 });
        Subscribe(after, 1);

        await before.SendDue();
        after.Subscriptions.Items[0] = before.Subscriptions.Items[0];
        await after.SendDue();

        Assert.Single(before.Emails.Queue);
        Assert.Empty(after.Emails.Queue);
    }

    // Bug: a visitor's answer puts a link or script into an email to staff.
    [Theory]
    [InlineData(Bar)]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Day"],"splitBy":"Country"}""")]
    public async Task A_label_with_html_arrives_as_text(string view)
    {
        const string Typed = "<a href=\"https://example.net\">Win & \"smile\"</a>";
        using var harness = WithDashboards();
        harness.Source.AnswerWith(view == Bar ? [Typed, 3] : [new DateOnly(2026, 5, 31), Typed, 3]);
        harness.Tiles.AddSource(1, view);
        Subscribe(harness, 1);

        await harness.SendDue();

        var email = Assert.Single(harness.Emails.Queue);
        Assert.DoesNotContain("example.net\"", email.Body);
        Assert.Contains(Typed, WebUtility.HtmlDecode(email.Body));
        Assert.Contains(Typed, email.PlainTextBody);
    }

    // Bug: a chart by date sends the oldest days and leaves out the newest, or a donut leaves out its largest slices.
    [Theory]
    [InlineData("Bar", "131", "952")]
    [InlineData("Column", "131", "952")]
    [InlineData("Donut", "952", "131")]
    [InlineData("Column", "131", "952", "Product")]
    public async Task Bars_and_columns_by_date_show_the_latest_periods(string kind, string shown, string missing, string? splitBy = null)
    {
        using var harness = WithDashboards();
        harness.Tiles.AddSource(1, $$"""{"kind":"{{kind}}","measures":["Average"],"groupBy":["At"],"splitBy":{{JsonSerializer.Serialize(splitBy)}},"grain":"Day","topN":50}""", "Tests.Sales");

        // The first day has the largest amount and the last day the smallest.
        harness.Sales.Sales = [.. Enumerable.Range(1, 31).Select(day => new Sale(new(2026, 5, day), null, day switch { 1 => 952, 31 => 131, _ => 300 + day }))];
        Subscribe(harness, 1, schedule: new ReportSchedule(ReportFrequency.Monthly, DayOfWeek.Monday, 8));

        await harness.SendDue();

        var email = Assert.Single(harness.Emails.Queue);
        Assert.Contains(shown, email.PlainTextBody);
        Assert.DoesNotContain(missing, email.PlainTextBody);
    }

    // Bug: people's details end up in the email queue, which others can read. A widget doesn't say whether its table lists people.
    [Fact]
    public async Task Detail_rows_and_tables_of_widgets_stay_out_of_the_email()
    {
        const string Person = "person@example.org";
        using var harness = WithDashboards();
        harness.Source.AnswerWith([Person, 3]);
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new TableResult([new("Email", ReportFormat.Text)], [[Person]]));
        harness.Applications = RecordsTests.Allowed;
        harness.Tiles.AddSource(1, """{"kind":"Rows"}""");
        harness.Tiles.Add(2);
        Subscribe(harness, 1);

        // The dashboard itself does show them.
        Assert.IsType<TableResult>((await harness.Load(1)).Result);

        await harness.SendDue();

        var email = Assert.Single(harness.Emails.Queue);
        Assert.DoesNotContain(Person, email.Body + email.PlainTextBody);
    }

    // Bug: one refused address silences everybody after it, or a tile that times out is waited for again for every subscriber.
    [Fact]
    public async Task One_failure_does_not_stop_the_other_reports()
    {
        using var harness = WithDashboards();
        harness.Probe.Behavior = _ => throw new TimeoutException();
        harness.Source.AnswerWith(["Spain", 731]);
        harness.Tiles.Add(1);
        harness.Tiles.AddSource(2, Bar);
        Subscribe(harness, 1);
        Subscribe(harness, 2);
        harness.Emails.Refused = Address(1);

        await harness.SendDue();

        var email = Assert.Single(harness.Emails.Queue);
        Assert.Equal(Address(2), email.Recipients);
        Assert.Contains("731", email.Body);
        Assert.Equal(1, harness.Probe.Calls);
        Assert.DoesNotContain(harness.SenderLogger.Entries, entry => entry.Message.Contains('@'));
    }

    // Bug: the email shows everyone's figures under the name of one channel, or silently widens to all when the channel is gone.
    [Theory]
    [InlineData("web", "Channel: Website", true)]
    [InlineData("deleted", "Channel: (no longer available)", false)]
    public async Task Saved_filters_apply_and_the_email_says_which_tiles_ignore_them(string value, string named, bool loads)
    {
        using var harness = WithDashboards();
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new KpiResult(731, null, ReportFormat.Number));
        harness.Tiles.Add(1);
        harness.Tiles.Add(2, widget: "Tests.Unfiltered");
        Subscribe(harness, 1, filters: new() { ["Tests.Channel"] = [value] });

        await harness.SendDue();

        string text = Assert.Single(harness.Emails.Queue).PlainTextBody;
        Assert.Contains(named, text);
        Assert.Equal(loads, text.Contains("731"));
        Assert.Equal(loads ? [value] : null, harness.Probe.LastContext?.Filters["Tests.Channel"]);
        Assert.Contains("Not filtered by Channel.", text);
    }

    // Bug: the email names a week at its top, and a figure of all time under it reads as that week's.
    [Theory]
    [InlineData("Tests.Articles", true)]
    [InlineData("Tests.Sales", false)]
    public async Task The_email_says_which_tiles_ignore_its_days(string source, bool says)
    {
        using var harness = WithDashboards();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["MEASURE"]}""".Replace("MEASURE", source == "Tests.Sales" ? "Sales" : "Articles"), source);
        Subscribe(harness, 1);

        await harness.SendDue();

        Assert.Equal(says, Assert.Single(harness.Emails.Queue).PlainTextBody.Contains("Not filtered by date.", StringComparison.Ordinal));
    }

    // Bug: subscriptions stored when a filter had one value stop sending, or send unfiltered figures.
    [Fact]
    public async Task A_subscription_stored_with_one_value_per_filter_still_sends_with_it()
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1);
        Subscribe(harness, 1, filters: SubscriptionStore.ReadFilters("""{"Tests.Channel":"web"}"""));

        await harness.SendDue();

        Assert.Contains("Channel: Website", Assert.Single(harness.Emails.Queue).PlainTextBody);
        Assert.Equal(["web"], harness.Probe.LastContext!.Filters["Tests.Channel"]);
    }

    // Bug: an email narrows to a choice its recipient isn't offered on screen, such as a form in a workspace they can't view.
    [Theory]
    [InlineData(true, "Channel: Team")]
    [InlineData(false, "Channel: (no longer available)")]
    public async Task A_saved_choice_the_recipient_is_not_offered_does_not_narrow_the_email(bool viewsTeam, string named)
    {
        using var harness = WithDashboards();
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new KpiResult(731, null, ReportFormat.Number));
        harness.Tiles.Add(1);
        Subscribe(harness, 1, workspaces: viewsTeam ? [ChannelFilter.TeamWorkspace] : null, filters: new() { ["Tests.Channel"] = ["team"] });

        await harness.SendDue();

        string text = Assert.Single(harness.Emails.Queue).PlainTextBody;
        Assert.Contains(named, text);
        Assert.Equal(viewsTeam, text.Contains("731"));
    }

    // Bug: an email has the figures of the person who is signed in, or of the first reader, instead of each reader's own; or the panel offers more than they may see.
    [Fact]
    public async Task Each_reader_gets_and_is_offered_only_the_values_they_are_limited_to()
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1);
        harness.Limits.Channels = user => user == 1 ? ["web"] : null;
        harness.Probe.Behavior = _ => Task.FromResult(ReportResult.Empty($"Channels: {string.Join(", ",
            harness.Probe.LastContext!.Filters.GetValueOrDefault("Tests.Channel") ?? ["every"])}"));
        Subscribe(harness, 1);
        Subscribe(harness, 2);

        await harness.SendDue();

        var bodies = harness.Emails.Queue.ToDictionary(email => email.Recipients, email => email.PlainTextBody);
        Assert.Contains("Channels: web", bodies[Address(1)]);
        Assert.Contains("Channels: every", bodies[Address(2)]);

        using var scope = harness.Services.CreateScope();
        var subscriptions = scope.ServiceProvider.GetRequiredService<EmailSubscriptions>();
        Assert.Equal(["web"], Assert.Single((await subscriptions.List(1, 1, canManage: false, CancellationToken.None)).Filters).Options.Select(option => option.Value));
        Assert.True(Assert.Single((await subscriptions.List(1, 2, canManage: false, CancellationToken.None)).Filters).Options.Count > 1);
    }

    // Bug: after a filter is taken off the dashboard, an old subscription still narrows the email to its saved value, or names a filter the dashboard doesn't have, also when a chart item could still set it.
    [Fact]
    public async Task A_filter_taken_off_the_dashboard_is_neither_applied_nor_named_but_stays_saved()
    {
        using var harness = WithDashboards();
        harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Filters = [] };
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new KpiResult(731, null, ReportFormat.Number));
        harness.Tiles.Add(1);
        Subscribe(harness, 1, filters: new() { ["Tests.Channel"] = ["web"] });

        await harness.SendDue();

        string text = Assert.Single(harness.Emails.Queue).PlainTextBody;
        Assert.Contains("731", text);
        Assert.DoesNotContain("Channel", text);
        Assert.False(harness.Probe.LastContext!.Filters.ContainsKey("Tests.Channel"));
        Assert.Equal(["web"], harness.Subscriptions.Items.Single().Filters["Tests.Channel"]);
    }

    // Bug: a subscription saved with a value for a filter that is no longer on the dashboard, or that every tile now ignores, can't be changed, since the form has no
    // choices to clear it.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_subscription_with_a_value_for_a_filter_no_longer_offered_can_still_be_changed_and_keeps_it(bool removed)
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1);
        if (removed)
        {
            harness.Tiles.Dashboards[0] = harness.Tiles.Dashboards[0] with { Filters = [] };
        }
        else
        {
            string? ignoring = FilterRules.Write(new Dictionary<string, TileFilterRule> { ["Tests.Channel"] = new(TileFilterMode.Ignore, []) });
            var tile = (await harness.Tiles.Find(1, CancellationToken.None))! with { Filters = ignoring };
            await harness.Tiles.ReplaceTiles(1, [tile], [], CancellationToken.None);
        }

        harness.Audience.Add(1, "User 1", [SystemPermissions.VIEW, "Tests.Secret"], email: Address(1));
        var choice = Weekly(1).New();
        choice.Filters["Tests.Channel"] = ["web"];

        Assert.Null(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 1, false, choice, CancellationToken.None)));

        Assert.Equal(["web"], harness.Subscriptions.Items.Single().Filters["Tests.Channel"]);
    }

    // Bug: someone without the permission sees, adds, changes or ends another person's subscription, also with a forged request.
    [Fact]
    public async Task Without_the_permission_a_user_reaches_only_their_own_subscription()
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1);
        Subscribe(harness, 1);
        Subscribe(harness, 2);
        harness.Audience.Add(3, "User 3", [SystemPermissions.VIEW], email: Address(3));
        var other = harness.Subscriptions.Items.Single(item => item.UserId == 2);

        Assert.NotNull(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 1, false, Weekly(2), CancellationToken.None)));
        Assert.NotNull(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 1, false, Weekly(1, 2), CancellationToken.None)));
        Assert.NotNull(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 1, false, Weekly(3).New(), CancellationToken.None)));
        Assert.NotNull(await harness.OnSubscriptions(subscriptions => subscriptions.Stop(1, 1, false, 2, CancellationToken.None)));
        Assert.Null(await harness.OnSubscriptions(subscriptions => subscriptions.SendNow(1, 1, Weekly(2), CancellationToken.None)));

        Assert.Same(other, harness.Subscriptions.Items.Single(item => item.UserId == 2));
        Assert.Equal(ReportFrequency.Daily, harness.Subscriptions.Items.Single(item => item.UserId == 1).Schedule.Frequency);
        Assert.Equal(Address(1), Assert.Single(harness.Emails.Queue).Recipients);
        await harness.OnSubscriptions(async subscriptions =>
        {
            var list = await subscriptions.List(1, 1, false, CancellationToken.None);
            Assert.Equal(1, Assert.Single(list.Rows).UserId);
            Assert.Empty(list.People);
            return null;
        });

        Assert.Null(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 1, false, Weekly(1), CancellationToken.None)));
        Assert.Equal(ReportFrequency.Weekly, harness.Subscriptions.Items.Single(item => item.UserId == 1).Schedule.Frequency);
        Assert.Null(await harness.OnSubscriptions(subscriptions => subscriptions.Stop(1, 1, false, 1, CancellationToken.None)));
        Assert.Same(other, Assert.Single(harness.Subscriptions.Items));
    }

    // Bug: a colleague is emailed figures that only the person who added them may see, or isn't told who added them.
    [Fact]
    public async Task An_added_colleague_gets_their_own_figures_and_is_told_who_added_them()
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1, properties: """{"form":"contact-us"}""", widget: "Tests.SignedIn");
        harness.Tiles.Add(2, widget: "Tests.Open");
        harness.Audience.Add(1, "Manager", [SystemPermissions.VIEW, "Tests.Secret"], email: Address(1));
        harness.Audience.Add(2, "Colleague", [SystemPermissions.VIEW], email: Address(2));

        Assert.Null(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 1, true, Weekly(1, 2).New(), CancellationToken.None)));
        harness.Subscriptions.Items.ForEach(item => Assert.Equal(item.UserId == 2 ? 1 : null, item.AddedBy));
        var due = harness.Subscriptions.Items.ConvertAll(item => item with { LastDue = longAgo });
        harness.Subscriptions.Items.Clear();
        harness.Subscriptions.Items.AddRange(due);
        await harness.SendDue();

        string manager = harness.Emails.Queue.Single(email => email.Recipients == Address(1)).PlainTextBody;
        string colleague = harness.Emails.Queue.Single(email => email.Recipients == Address(2)).PlainTextBody;
        Assert.Contains("731", manager);
        Assert.DoesNotContain("subscribed you", manager);
        Assert.DoesNotContain("731", colleague);
        Assert.Contains("Manager subscribed you", colleague);
    }

    // Bug: adding several people overwrites the schedule and filters one of them chose, or reaches someone who can't open the dashboard.
    [Fact]
    public async Task Adding_people_saves_nothing_when_one_is_subscribed_or_cannot_get_the_dashboard()
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1);
        Subscribe(harness, 1);
        var existing = harness.Subscriptions.Items[0];
        harness.Audience.Add(9, "Manager", [SystemPermissions.VIEW]);
        harness.Audience.Add(2, "Newcomer", [SystemPermissions.VIEW], email: Address(2));
        harness.Audience.Add(3, "Outsider", [], email: Address(3));
        harness.Audience.Add(4, "Unreachable", [SystemPermissions.VIEW]);

        Assert.Contains("User 1", await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 9, true, Weekly(2, 1).New(), CancellationToken.None)));
        Assert.Contains("Outsider", await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 9, true, Weekly(2, 3).New(), CancellationToken.None)));
        Assert.Contains("Unreachable", await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 9, true, Weekly(2, 4).New(), CancellationToken.None)));

        Assert.Same(existing, Assert.Single(harness.Subscriptions.Items));
    }

    // Bug: subscribing sends a report about a period before it, or changing a filter swallows the report that is due.
    [Fact]
    public async Task Subscribing_waits_for_the_next_report_and_a_new_filter_keeps_the_one_that_is_due()
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1);
        Subscribe(harness, 1, schedule: new ReportSchedule(ReportFrequency.Weekly, DayOfWeek.Monday, 8));
        harness.Audience.Add(2, "User 2", [SystemPermissions.VIEW, "Tests.Secret"], email: Address(2));
        var filtered = Weekly(1);
        filtered.Filters["Tests.Channel"] = ["web"];

        Assert.Null(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 1, false, filtered, CancellationToken.None)));
        Assert.Null(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 2, false, Weekly(2).New(), CancellationToken.None)));
        await harness.SendDue();

        Assert.Equal(Address(1), Assert.Single(harness.Emails.Queue).Recipients);
    }

    // Bug: a direct call stores a schedule that never comes due, or a filter that breaks every later report.
    [Theory]
    [InlineData("Hourly", 1, 8, "Tests.Channel", "web")]
    [InlineData("7", 1, 8, "Tests.Channel", "web")]
    [InlineData("Weekly", 7, 8, "Tests.Channel", "web")]
    [InlineData("Weekly", 1, 24, "Tests.Channel", "web")]
    [InlineData("Weekly", 1, 8, "Tests.Channel", "deleted")]
    [InlineData("Weekly", 1, 8, "Tests.Region", "eu")]
    public async Task A_choice_the_panel_does_not_offer_is_refused(string frequency, int weekday, int hour, string filter, string value)
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1);
        harness.Audience.Add(1, "User 1", [SystemPermissions.VIEW, "Tests.Secret"], email: Address(1));
        var choice = new SubscriptionRequest { Recipients = [1], IsNew = true, Frequency = frequency, Weekday = weekday, Hour = hour, Filters = { [filter] = [value] } };

        Assert.NotNull(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 1, false, choice, CancellationToken.None)));
        Assert.NotNull(await harness.OnSubscriptions(subscriptions => subscriptions.SendNow(1, 1, choice, CancellationToken.None)));

        Assert.Empty(harness.Subscriptions.Items);
        Assert.Empty(harness.Emails.Queue);
    }

    // Bug: a test server with a copy of the production database emails real people.
    [Fact]
    public async Task Nothing_is_sent_while_the_option_is_off()
    {
        using var harness = WithDashboards(on: false);
        harness.Tiles.Add(1);
        Subscribe(harness, 1);

        await harness.SendDue();

        Assert.Empty(harness.Emails.Queue);
        Assert.Equal(longAgo, harness.Subscriptions.Items[0].LastDue);
        Assert.NotNull(await harness.OnSubscriptions(subscriptions => subscriptions.SendNow(1, 1, Weekly(), CancellationToken.None)));
    }
}

/// <summary>Shortens what the panel sends.</summary>
internal static class SubscriptionRequestExtensions
{
    /// <summary>Makes a request add subscriptions instead of changing one.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The same request.</returns>
    public static SubscriptionRequest New(this SubscriptionRequest request)
    {
        request.IsNew = true;
        return request;
    }
}

/// <summary>A widget that reads no filter.</summary>
public sealed class UnfilteredWidget : ReportWidget
{
    /// <inheritdoc />
    public override Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken) =>
        Task.FromResult<ReportResult>(new KpiResult(1, null, ReportFormat.Number));
}

/// <summary>Settings whose drop-down lists what the signed-in user may pick, as a list of a workspace's forms does.</summary>
public sealed class SignedInProperties : IReportWidgetProperties
{
    /// <summary>Gets or sets the picked form.</summary>
    [DropDownComponent(Label = "Form", DataProviderType = typeof(SignedInOptions))]
    public string? Form { get; set; }
}

/// <summary>Options that can't be read when nobody is signed in.</summary>
public sealed class SignedInOptions : IDropDownOptionsProvider
{
    /// <inheritdoc />
    public Task<IEnumerable<DropDownOptionItem>> GetOptionItems() => throw new InvalidOperationException("Nobody is signed in.");
}

/// <summary>A widget with <see cref="SignedInProperties"/>.</summary>
public sealed class SignedInWidget : ReportWidget<SignedInProperties>
{
    /// <inheritdoc />
    public override Task<ReportResult> Load(ReportContext context, SignedInProperties properties, CancellationToken cancellationToken) =>
        Task.FromResult<ReportResult>(new KpiResult(731, null, ReportFormat.Number));
}
