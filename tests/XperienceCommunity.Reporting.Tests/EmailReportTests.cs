using System.Net;

using CMS.Membership;

using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Tests;

[assembly: RegisterReportWidget<SignedInWidget>("Tests.SignedIn", "Signed in", Permission = "Tests.Secret")]
[assembly: RegisterReportWidget<UnfilteredWidget>("Tests.Unfiltered", "Unfiltered", Permission = "Tests.Secret")]

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Dashboards sent by email: who gets which figures, when, and what the email holds.</summary>
public class EmailReportTests
{
    private const string Bar = """{"kind":"Bar","measures":["Count"],"groupBy":["Country"]}""";

    private static readonly ReportSchedule EveryMorning = new(ReportFrequency.Daily, DayOfWeek.Sunday, 8);

    private static readonly DateTime LongAgo = new(2026, 1, 1);

    /// <summary>Dashboard 1, shared, and dashboard 2, in workspace 5, without tiles and subscribers.</summary>
    /// <param name="now">The time and time zone of the server; early afternoon of 15 June 2026 when null.</param>
    /// <param name="on">Whether the site sends dashboards by email.</param>
    /// <returns>The harness.</returns>
    private static LoaderHarness WithDashboards(DateTimeOffset? now = null, bool on = true)
    {
        var harness = new LoaderHarness(options => options.EmailReports = on, now);
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Shared", "Shared dashboard", 30));
        harness.Tiles.Dashboards.Add(new StoredDashboard(2, "Team", "Team dashboard", 30, 5));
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
    private static void Subscribe(LoaderHarness harness, int id, string[]? permissions = null, int[]? workspaces = null, int dashboardId = 1, ReportSchedule? schedule = null,
        Dictionary<string, string?>? filters = null)
    {
        harness.Audience.Add(id, $"User {id}", permissions ?? [SystemPermissions.VIEW, "Tests.Secret"], workspaces, email: Address(id));
        harness.Subscriptions.Items.Add(new Subscription(id, dashboardId, id, schedule ?? EveryMorning, filters ?? [], LongAgo));
    }

    /// <summary>Gives a subscriber's address.</summary>
    /// <param name="id">The user's ID.</param>
    /// <returns>The address.</returns>
    private static string Address(int id) => $"user{id}@example.com";

    /// <summary>What the panel sends for an email on Mondays at 8.</summary>
    /// <param name="channel">The chosen channel; all when null.</param>
    /// <returns>The choice.</returns>
    private static SubscriptionChoice Weekly(string? channel = null) =>
        new() { Frequency = "Weekly", Weekday = 1, Hour = 8, Filters = { ["Tests.Channel"] = channel } };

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
        harness.Subscriptions.Items.Add(new Subscription(5, 1, 5, EveryMorning, new Dictionary<string, string?>(), LongAgo));

        await harness.SendDue();

        Assert.Equal([Address(1), Address(3)], harness.Emails.Queue.Select(email => email.Recipients).Order());
    }

    // Bug: the shared cache gives a subscriber the figures of someone with more access.
    [Fact]
    public async Task A_tile_the_subscriber_cannot_see_holds_no_figures_even_when_cached_for_someone_else()
    {
        using var harness = WithDashboards();
        harness.Probe.Workspaces = _ => [new(typeof(object), 5)];
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new KpiResult(731, null, ReportFormat.Number));
        harness.Tiles.Add(1);
        Subscribe(harness, 1, workspaces: [5]);
        Subscribe(harness, 2, permissions: [SystemPermissions.VIEW], workspaces: [5]);
        Subscribe(harness, 3, workspaces: []);

        await harness.SendDue();

        var bodies = harness.Emails.Queue.ToDictionary(email => email.Recipients, email => email.Body + email.PlainTextBody);
        Assert.Contains("731", bodies[Address(1)]);
        Assert.DoesNotContain("731", bodies[Address(2)]);
        Assert.DoesNotContain("731", bodies[Address(3)]);
        Assert.Contains(TileOutcome.NoPermission.Message!, bodies[Address(2)]);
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
        var runs = 0;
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
        Subscribe(before, 1, schedule: EveryMorning with { Hour = 1 });
        Subscribe(after, 1);

        await before.SendDue();
        after.Subscriptions.Items[0] = before.Subscriptions.Items[0];
        await after.SendDue();

        Assert.Single(before.Emails.Queue);
        Assert.Empty(after.Emails.Queue);
    }

    // Bug: a visitor's answer puts a link or script into an email to staff.
    [Fact]
    public async Task A_label_with_html_arrives_as_text()
    {
        const string Typed = "<a href=\"https://example.net\">Win & \"smile\"</a>";
        using var harness = WithDashboards();
        harness.Source.AnswerWith([Typed, 3]);
        harness.Tiles.AddSource(1, Bar);
        Subscribe(harness, 1);

        await harness.SendDue();

        var email = Assert.Single(harness.Emails.Queue);
        Assert.DoesNotContain("example.net\"", email.Body);
        Assert.Contains(Typed, WebUtility.HtmlDecode(email.Body));
        Assert.Contains(Typed, email.PlainTextBody);
    }

    // Bug: people's details end up in the email queue, which others can read. A widget doesn't say whether its table lists people.
    [Fact]
    public async Task Detail_rows_and_tables_of_widgets_stay_out_of_the_email()
    {
        const string Person = "person@example.org";
        using var harness = WithDashboards();
        harness.Source.AnswerWith([Person, 3]);
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new TableResult([new("Email", ReportFormat.Text)], [[Person]]));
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
        Subscribe(harness, 1, filters: new() { ["Tests.Channel"] = value });

        await harness.SendDue();

        var text = Assert.Single(harness.Emails.Queue).PlainTextBody;
        Assert.Contains(named, text);
        Assert.Equal(loads, text.Contains("731"));
        Assert.Equal(loads ? value : null, harness.Probe.LastContext?.Filters["Tests.Channel"]);
        Assert.Contains("Not filtered by Channel.", text);
    }

    // Bug: someone changes, stops or receives another person's emails.
    [Fact]
    public async Task A_user_changes_stops_and_receives_only_their_own_report()
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1);
        Subscribe(harness, 1);
        Subscribe(harness, 2);
        var other = harness.Subscriptions.Items.Single(item => item.UserId == 2);

        Assert.Null(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 1, Weekly(), CancellationToken.None)));
        Assert.Null(await harness.OnSubscriptions(subscriptions => subscriptions.SendNow(1, 1, Weekly(), CancellationToken.None)));
        Assert.Equal(ReportFrequency.Weekly, harness.Subscriptions.Items.Single(item => item.UserId == 1).Schedule.Frequency);
        Assert.Equal(Address(1), Assert.Single(harness.Emails.Queue).Recipients);

        await harness.OnSubscriptions(async subscriptions =>
        {
            await subscriptions.Stop(1, 1, CancellationToken.None);
            return null;
        });
        Assert.Same(other, Assert.Single(harness.Subscriptions.Items));
    }

    // Bug: subscribing sends a report about a period before it, or changing a filter swallows the report that is due.
    [Fact]
    public async Task Subscribing_waits_for_the_next_report_and_a_new_filter_keeps_the_one_that_is_due()
    {
        using var harness = WithDashboards();
        harness.Tiles.Add(1);
        Subscribe(harness, 1, schedule: new ReportSchedule(ReportFrequency.Weekly, DayOfWeek.Monday, 8));
        harness.Audience.Add(2, "User 2", [SystemPermissions.VIEW, "Tests.Secret"], email: Address(2));

        Assert.Null(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 1, Weekly("web"), CancellationToken.None)));
        Assert.Null(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 2, Weekly(), CancellationToken.None)));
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
        var choice = new SubscriptionChoice { Frequency = frequency, Weekday = weekday, Hour = hour, Filters = { [filter] = value } };

        Assert.NotNull(await harness.OnSubscriptions(subscriptions => subscriptions.Save(1, 1, choice, CancellationToken.None)));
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
        Assert.Equal(LongAgo, harness.Subscriptions.Items[0].LastDue);
        Assert.NotNull(await harness.OnSubscriptions(subscriptions => subscriptions.SendNow(1, 1, Weekly(), CancellationToken.None)));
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
