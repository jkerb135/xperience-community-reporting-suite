using CMS.Activities;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin.TestTraffic;
using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Traffic;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The rule for test traffic: which activities SQL Server leaves out, what tiles show with it, and who may save it.</summary>
public class TestTrafficTests
{
    private const string Rule = """{"match":"any","groups":[{"match":"any","conditions":[{"field":"XperienceReporting.VisitedSite","operator":"is","values":["staging.example"]}]}]}""";

    // Each activity of the table below, by its ID: 1 staging, 2 live from Google, 3 live from a feedback tool, 4 the site's stored domain, 5 a configured
    // domain from staging, 6 an email click without an address, 7 a form with an empty address.
    // Bugs: test traffic counts; activities without an address vanish; the rule empties the dashboards of the site it names; a group combines the wrong
    // way; a % in a text matches everything; a field an extender adds does nothing; or a total and its records differ.
    [DatabaseTheory]
    [InlineData("any", "2,3,4,5,6,7", "any: VisitedSite is staging.example")]
    [InlineData("any", "2,3,5,6,7", "any: VisitedSite is staging.example;any: ActivityType is landingpage")]
    [InlineData("any", "2,3,4,5,6,7", "any: VisitedSite isNot www.live.example|live.example")]
    [InlineData("any", "1,2,3,4,5,6,7", "any: VisitedSite is stored.example|alias.example")]
    [InlineData("any", "2,3,4,5,6,7", "any: VisitedSite contains STAG")]
    [InlineData("any", "1,2,4,5,6,7", "any: ReferringSite startsWith FEEDBACK")]
    [InlineData("any", "2,4,5,6,7", "any: VisitedSite is staging.example, ReferringSite endsWith .net")]
    [InlineData("any", "1,2,4,5,6,7", "all: VisitedSite is live.example, ReferringSite is feedback.example.net")]
    [InlineData("all", "1,2,4,5,6,7", "any: VisitedSite is live.example;any: ReferringSite is feedback.example.net, VisitedSite is staging.example")]
    [InlineData("any", "1,3,4,5,6,7", "any: Tests.ActivityTitle contains 50%")]
    [InlineData("any", "1,2,4,5,6,7", "any: Tests.ActivityTitle startsWith a_[b]")]
    [InlineData("any", "1,2,3,4,5,6,7", "any: Tests.Gone isNot x")]
    public async Task Only_activities_the_rule_matches_are_left_out(string match, string kept, string groups)
    {
        using var harness = new LoaderHarness();
        var source = new ActivitiesSource(harness.Services.GetRequiredService<CustomerDataPlatformDetector>(), BuiltInTests.Domains(["alias.example:5000"], []));
        var context = new ReportContext(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 14), new Dictionary<string, IReadOnlyList<string>>(), false)
        {
            Extenders = [new AppliedExtender(new TitleExtender())],
            TestTraffic = Read(match, groups),
        };
        string Sql(ReportQuery query) => source.BuildQuery(query, new ActivitiesSettings()).ToString(true)
            .Replace("OM_Activity a", "#Activity a", StringComparison.Ordinal)
            .Replace("CMS_WebsiteChannel own", "#Channel own", StringComparison.Ordinal);

        await using var connection = new SqlConnection(DatabaseTheoryAttribute.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand($"""
            CREATE TABLE #Channel (WebsiteChannelDomain nvarchar(400) COLLATE DATABASE_DEFAULT);
            INSERT #Channel VALUES (N'www.stored.example:8080/path'), (N'');
            SELECT TOP 0 * INTO #Activity FROM OM_Activity UNION ALL SELECT TOP 0 * FROM OM_Activity;
            INSERT #Activity (ActivityID, ActivityContactID, ActivityCreated, ActivityType, ActivityURL, ActivityURLReferrer, ActivityTitle) VALUES
              (1, 1, '20260602', 'pagevisit', 'https://staging.example/a?b=https://live.example/', NULL, 'Staging'),
              (2, 1, '20260602', 'pagevisit', 'https://www.live.example:443/a', 'https://www.google.com/search?q=1', 'Sale 50% off'),
              (3, 1, '20260602', 'pagevisit', 'https://live.example', 'https://feedback.example.net/review/1', 'a_[b] 500'),
              (4, 1, '20260602', 'landingpage', 'https://stored.example/a', NULL, 'axb'),
              (5, 1, '20260602', 'pagevisit', 'http://alias.example/a', 'https://staging.example/a', NULL),
              (6, 1, '20260602', 'emailclick', NULL, NULL, NULL),
              (7, 1, '20260602', 'bizformsubmit', '', '', '');
            {Sql(new(context, ReportQueryKind.Aggregate, [], ["Activities"], [], null, 10))};
            {Sql(new(context, ReportQueryKind.Rows, [], [], [nameof(ActivityInfo.ActivityID)], null, 10))};
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        int total = reader.GetInt32(0);
        await reader.NextResultAsync();
        var records = new List<int>();
        while (await reader.ReadAsync())
        {
            records.Add(reader.GetInt32(0));
        }

        Assert.Equal(kept, string.Join(',', records.Order()));
        Assert.Equal(records.Count, total);
    }

    // Bug: the number leaves test traffic out, but the records behind it or its export still hold it, or the tile doesn't say so.
    [Fact]
    public async Task A_total_its_records_and_its_export_leave_out_the_same()
    {
        using var harness = WithVisits();
        harness.TrafficRule.Rule = Rule;

        var tile = await harness.Load();
        var records = await harness.Load(recordsKey: ((KpiResult)tile.Result!).RecordsKey);

        Assert.Equal(2m, ((KpiResult)tile.Result!).Value);
        Assert.True(tile.LeavesOutTestTraffic);
        Assert.Equal(["ann", "bob"], ((TableResult)records.Result!).Rows.Select(row => row[0]!.ToString()!).Order());
        Assert.Contains("\n2\r\n", (await harness.Export("Tests.Secret", ReportingPermissions.Export)).Content, StringComparison.Ordinal);
    }

    // Bug: people save a rule and still see the old number until the cache expires.
    [Fact]
    public async Task A_tile_loaded_before_the_rule_changed_shows_the_new_number()
    {
        using var harness = WithVisits();

        Assert.Equal(3m, ((KpiResult)(await harness.Load()).Result!).Value);
        harness.TrafficRule.Rule = Rule;
        Assert.Equal(2m, ((KpiResult)(await harness.Load()).Result!).Value);
        harness.TrafficRule.Rule = string.Empty;
        Assert.Equal(3m, ((KpiResult)(await harness.Load()).Result!).Value);
    }

    // Bug: a rule that was damaged, or written by a newer version, is skipped, and numbers with test traffic in them look right.
    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("""{"match":"any","groups":[null]}""")]
    [InlineData("""{"match":"any","groups":[{"match":"any","conditions":[]}]}""")]
    [InlineData("""{"match":"any","groups":[{"match":"any","conditions":[{"field":"F","operator":"isNot","values":[]}]}]}""")]
    [InlineData("""{"match":"any","groups":[{"match":"any","conditions":[{"field":"F","operator":"matches","values":["x"]}]}]}""")]
    [InlineData("""{"match":"any","except":true,"groups":[]}""")]
    public async Task A_rule_that_cannot_be_read_gives_an_error_instead_of_a_number(string rule)
    {
        using var harness = WithVisits();
        harness.TrafficRule.Rule = rule;

        var outcome = await harness.Load();

        Assert.Equal(TileState.Error, outcome.State);
        Assert.Null(outcome.Result);
    }

    // Bug: a request sent by hand changes everyone's numbers, or shows the site's data, without the permission.
    [Fact]
    public async Task Nobody_without_the_permission_can_change_the_rule_or_read_its_values()
    {
        using var harness = new LoaderHarness();
        harness.TrafficRule.Rule = Rule;
        harness.Permissions.Denied.Add(ReportingPermissions.ManageTestTraffic);
        using var scope = harness.Services.CreateScope();
        var page = new TestTrafficPage(scope.ServiceProvider.GetRequiredService<TrafficRules>(), harness.Permissions);

        var saved = await page.SaveRule(new(null), CancellationToken.None);
        var choices = await page.ListChoices(new(ReportingFilters.VisitedSite), CancellationToken.None);
        var effect = await page.CountEffect(new(Rule), CancellationToken.None);

        Assert.False(saved.Result.Saved);
        Assert.Equal(Rule, harness.TrafficRule.Rule);
        Assert.Null(choices.Result.Options);
        Assert.NotNull(effect.Result.Problem);
    }

    /// <summary>Builds a harness with a number tile of three visits, one of them by a tester.</summary>
    /// <returns>The harness.</returns>
    private static LoaderHarness WithVisits()
    {
        var harness = new LoaderHarness { Applications = RecordsTests.Allowed };
        harness.Sales.Sales = [.. new[] { "ann", "bob", "tester" }.Select(name => new Sale(LoaderHarness.Today.ToDateTime(TimeOnly.MinValue), null, Buyer: name))];
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Visits"]}""", "Tests.Visits");
        return harness;
    }

    /// <summary>Reads a rule from the short form of the test data.</summary>
    /// <param name="match">Any or all of the groups.</param>
    /// <param name="groups">The groups by semicolon, each as "any: field operator value|value, …".</param>
    /// <returns>The rule.</returns>
    private static TrafficRule Read(string match, string groups) => new(Enum.Parse<TrafficMatch>(match, true),
        [.. groups.Split(';').Select(group => group.Split(": ")).Select(group => new TrafficGroup(Enum.Parse<TrafficMatch>(group[0], true),
            [.. group[1].Split(", ").Select(condition => condition.Split(' ', 3)).Select(condition => new TrafficCondition(
                condition[0].StartsWith("Tests.", StringComparison.Ordinal) ? condition[0] : $"XperienceReporting.{condition[0]}",
                Enum.Parse<TrafficOperator>(condition[1], true), condition[2].Split('|')))]))]);

    /// <summary>Adds the activity's title as a dimension that offers a filter.</summary>
    private sealed class TitleExtender : SqlReportDataSourceExtender
    {
        /// <inheritdoc />
        public override void Describe(SqlReportDataSourceBuilder source) => source
            .Dimension("Title", "Title", "a.ActivityTitle").OffersFilter("Tests.ActivityTitle", "a.ActivityTitle");
    }
}
