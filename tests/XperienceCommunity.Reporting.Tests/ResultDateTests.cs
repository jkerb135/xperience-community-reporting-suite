using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Dates in tables: stored in the server's time zone, sent to each user as moments, and days that belong to no time zone.</summary>
public class ResultDateTests
{
    /// <summary>The permissions of someone who may export the tile.</summary>
    private static readonly string[] exporter = ["Tests.Secret", ReportingPermissions.Export];

    /// <summary>A server six hours behind UTC with a tile that lists the given values.</summary>
    /// <param name="values">The values of the text column.</param>
    /// <returns>The harness.</returns>
    private static LoaderHarness WithRows(params object?[] values)
    {
        var harness = new LoaderHarness(now: new DateTimeOffset(LoaderHarness.Today, new TimeOnly(13, 30), TimeSpan.FromHours(-6))) { Applications = RecordsTests.Allowed };
        harness.Tiles.Dashboards.Add(new StoredDashboard(1, "Tests.Sales", "Sales", 30));
        harness.Tiles.AddSource(1, """{"kind":"Rows"}""");
        harness.Source.AnswerWith([.. values.Select(value => new[] { value, 1 })]);
        return harness;
    }

    /// <summary>Loads the tile as the dashboard page does.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The first column's cells as JSON, with a bar between them.</returns>
    private static async Task<string> Cells(LoaderHarness harness)
    {
        using var scope = harness.Services.CreateScope();
        var page = ActivatorUtilities.CreateInstance<DashboardPage>(scope.ServiceProvider);
        page.DashboardId = 1;
        var answer = await page.LoadTile(new LoadTileArguments { TileId = 1, From = "2026-06-09", To = "2026-06-15" }, CancellationToken.None);
        return string.Join("|", JsonDocument.Parse(answer.Result.Result!).RootElement.GetProperty("rows").EnumerateArray().Select(row => row[0].GetRawText()));
    }

    // Bug: on a day the clocks change, an open page asks for the new day an hour early or late, or it takes the day from UTC.
    [Theory]
    [InlineData("2026-12-20T22:30:00Z", "2026-12-20", 1800)]
    [InlineData("2026-12-20T23:30:00Z", "2026-12-21", 84600)]
    [InlineData("2026-03-28T23:00:00Z", "2026-03-29", 82800)]
    [InlineData("2026-10-24T22:00:00Z", "2026-10-25", 90000)]
    public void The_server_day_ends_at_its_own_midnight(string now, string today, int secondsLeft) =>
        Assert.Equal(new ServerDay(today, secondsLeft), ServerDay.Now(new ZonedClock(DateTimeOffset.Parse(now, CultureInfo.InvariantCulture), TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague"))));

    /// <summary>A clock stopped at one instant on a server in a time zone.</summary>
    /// <param name="now">The instant.</param>
    /// <param name="zone">The server's time zone.</param>
    private sealed class ZonedClock(DateTimeOffset now, TimeZoneInfo zone) : TimeProvider
    {
        /// <inheritdoc />
        public override TimeZoneInfo LocalTimeZone => zone;

        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
    }

    // Bugs: a user sees the server's time as if it were their own, a day moves to the one before it, or a date that was never set shows as the year 1.
    [Fact]
    public async Task Times_reach_the_browser_as_moments_and_days_as_days()
    {
        using var times = WithRows(new DateTime(2026, 6, 9, 17, 41, 51), new DateTime(2026, 6, 10), DateTime.MinValue, null);
        using var days = WithRows(new DateTime(2026, 6, 9), new DateOnly(2026, 6, 10), DateTime.MinValue, "2026-06-11");

        Assert.Equal("""{"time":"2026-06-09T23:41:51Z"}|{"time":"2026-06-10T06:00:00Z"}|null|null""", await Cells(times));
        Assert.Equal("{\"day\":\"2026-06-09\"}|{\"day\":\"2026-06-10\"}|null|\"2026-06-11\"", await Cells(days));
    }

    // Bugs: the file has other times than the table, doesn't say whose they are, or a zone the server doesn't know stops the export.
    [Theory]
    [InlineData("Europe/Prague", "Email (Europe/Prague),Score\r\n2026-06-10 01:41:51,1\r\n")]
    [InlineData("Not/AZone", "Email (Tests),Score\r\n2026-06-09 17:41:51,1\r\n")]
    [InlineData(null, "Email (Tests),Score\r\n2026-06-09 17:41:51,1\r\n")]
    public async Task An_export_has_the_users_times_and_names_the_zone(string? timeZone, string expected)
    {
        using var harness = WithRows(new DateTime(2026, 6, 9, 17, 41, 51));

        Assert.Equal($"\uFEFF{expected}", (await harness.ExportIn(timeZone, exporter)).Content);
    }
}
