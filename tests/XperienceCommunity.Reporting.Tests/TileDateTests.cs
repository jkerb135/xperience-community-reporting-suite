using System.Text.Json;

using CMS.Core;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Forms;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.Admin.TileProperties;
using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Tests;
using XperienceCommunity.Reporting.Views;

[assembly: RegisterReportDataSource<OneDateSource>("Tests.OneDate", "One date", Permission = "Tests.Secret")]
[assembly: RegisterReportDataSource<TwoDatesSource>("Tests.TwoDates", "Two dates", Permission = "Tests.Secret")]

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Tiles that follow another date than their data source's own, or none.</summary>
public class TileDateTests
{
    private static readonly DateOnly today = LoaderHarness.Today;

    /// <summary>Describes a source with the dates Created, its own unless told otherwise, and Changed.</summary>
    /// <param name="isSql">Whether it is an SQL source.</param>
    /// <param name="hasOwnDate">Whether Created is the source's own date instead of an additional one.</param>
    /// <returns>The description.</returns>
    private static ReportSourceSchema Schema(bool isSql = true, bool hasOwnDate = true)
    {
        var description = new ReportDataSourceBuilder();
        if (isSql)
        {
            var sql = new SqlReportDataSourceBuilder(description).From("OM_Contact c").AdditionalDate("Changed", "Last change", "c.ContactLastModified");
            _ = hasOwnDate ? sql.TimeDimension("Created", "Created", "c.ContactCreated") : sql.AdditionalDate("Created", "Created", "c.ContactCreated");
            sql.Dimension("Country", "Country", "c.ContactCountryID").Count("Count", "Contacts");
        }
        else
        {
            description.AdditionalDate("Changed", "Last change");
            _ = hasOwnDate ? description.TimeDimension("Created", "Created") : description.AdditionalDate("Created", "Created");
            description.Dimension("Country", "Country").Measure("Count", "Contacts", ReportFormat.Number);
        }

        var problems = new List<string>();
        var schema = description.Build(problems);
        Assert.Empty(problems);
        return schema;
    }

    /// <summary>Writes the query of a grouping by a date.</summary>
    /// <param name="source">The source.</param>
    /// <param name="date">The date the tile follows; null for the source's own.</param>
    /// <param name="groupBy">The date to group by; null for none.</param>
    /// <returns>The query text.</returns>
    private static string Sql(SqlReportDataSource<ContactSettings> source, string? date, string? groupBy) => source.BuildQuery(
        new ReportQuery(new ReportContext(today.AddDays(-6), today, new Dictionary<string, IReadOnlyList<string>>(), false) { Date = date },
            ReportQueryKind.Aggregate, groupBy is null ? [] : [new(groupBy, ReportGrain.Day)], ["Contacts"], [], null, 10), new ContactSettings()).ToString(true);

    // Bug: declaring one more date changes the numbers of the tiles that are already on dashboards.
    [Fact]
    public void A_date_added_to_a_source_changes_no_tile_that_does_not_pick_it() =>
        Assert.Equal(Sql(new ContactSource(), null, "Created"), Sql(new DatedContactSource(), null, "Created"));

    // Bug: the range filters on one date and the chart groups by the other, or a tile of all dates still leaves out old rows.
    [Theory]
    [InlineData("Changed", "Changed", true, false)]
    [InlineData("changed", null, true, false)]
    [InlineData(ReportContext.AllDates, null, false, false)]
    [InlineData(null, "Created", false, true)]
    public void An_SQL_query_reads_only_the_date_the_tile_follows(string? date, string? groupBy, bool readsChanged, bool readsCreated)
    {
        string text = Sql(new DatedContactSource(), date, groupBy);

        Assert.Equal(readsChanged, text.Contains("ContactLastModified", StringComparison.Ordinal));
        Assert.Equal(readsCreated, text.Contains("ContactCreated", StringComparison.Ordinal));
        Assert.Equal(date != ReportContext.AllDates, text.Contains("2026", StringComparison.Ordinal));
    }

    // Bug: a line by the shipping date counts what was sold in the range, or puts it on the day it was sold.
    [Fact]
    public async Task Rows_are_kept_and_grouped_by_the_date_the_tile_follows()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Line","measures":["Sales"],"date":"Shipped"}""", "Tests.Sales");
        var day = today.ToDateTime(TimeOnly.MinValue);
        harness.Sales.Sales =
        [
            new(day.AddDays(-90), null, Shipped: day),
            new(day, null, Shipped: day.AddDays(-90)),
            new(day, null),
        ];

        var outcome = await harness.Load();

        var points = Assert.Single(Assert.IsType<SeriesResult>(outcome.Result).Series).Points;
        Assert.Equal(1, points.Sum(point => point.Value));
        Assert.Equal(1, points[^1].Value);
    }

    // Bug: a tile of all dates, as an assistant writes it, fails on rows that have no date to filter by.
    [Fact]
    public async Task A_tile_of_all_dates_loads_from_rows_without_a_date()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Articles"],"date":""}""", "Tests.Articles");

        var outcome = await harness.Load();

        Assert.IsType<KpiResult>(outcome.Result);
    }

    // Bug: a source that answers queries itself isn't told which date to use, or only for one of the two periods of a comparison.
    [Fact]
    public async Task A_source_that_answers_itself_is_told_the_date_for_both_periods()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Count"],"compare":true,"date":"Changed"}""");
        harness.Source.AnswerWith([5]);

        await harness.Load();

        Assert.Equal(["Changed", "Changed"], harness.Source.Queries.Select(query => query.Context.Date));
    }

    // Bugs: a tile fails when it loads because its view needs a date it doesn't follow, or shows another date's numbers after its own was removed.
    [Theory]
    [InlineData("""{"kind":"Number","measures":["Count"],"date":""}""", true, true)]
    [InlineData("""{"kind":"Number","measures":["Count"],"date":""}""", false, false)]
    [InlineData("""{"kind":"Number","measures":["Count"],"date":"","compare":true}""", true, false)]
    [InlineData("""{"kind":"Line","measures":["Count"],"date":""}""", true, false)]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Created"],"date":""}""", true, false)]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Created"],"date":"Changed"}""", true, false)]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Changed"],"date":"Changed"}""", true, true)]
    [InlineData("""{"kind":"Number","measures":["Count"],"date":"Removed"}""", true, false)]
    [InlineData("""{"kind":"Number","measures":["Count"],"date":"Country"}""", true, false)]
    public void A_view_must_fit_the_date_it_follows(string stored, bool isSql, bool fits)
    {
        Assert.True(ReportViews.TryRead(stored, out var view));

        Assert.Equal(fits, ReportViews.FindProblem(view!, Schema(isSql)) is null);
    }

    // Bug: a tile whose date the developer removed shows an error or other numbers instead of asking the editor.
    [Fact]
    public async Task A_tile_whose_date_is_gone_asks_to_be_configured()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Count"],"date":"Removed"}""");

        Assert.Equal(TileState.NeedsConfiguration, (await harness.Load(canUpdate: true)).State);
        Assert.Empty(harness.Source.Queries);
    }

    // Bug: applying a tile's settings without a change makes it follow another date, or groups it by a date it doesn't follow.
    [Theory]
    [InlineData("""{"kind":"Number","measures":["Count"]}""", true)]
    [InlineData("""{"kind":"Number","measures":["Count"]}""", false)]
    [InlineData("""{"kind":"Number","measures":["Count"],"date":""}""", true)]
    [InlineData("""{"kind":"Number","measures":["Count"],"date":"Removed"}""", true)]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Created"]}""", true)]
    [InlineData("""{"kind":"Bar","measures":["Count"],"groupBy":["Created"],"date":"Created"}""", false)]
    [InlineData("""{"kind":"Table","measures":["Count"],"groupBy":["Changed","Country"],"sortBy":"Changed","date":"Changed"}""", true)]
    public void The_settings_form_gives_back_the_date_it_was_opened_with(string stored, bool hasOwnDate)
    {
        var schema = Schema(hasOwnDate: hasOwnDate);
        Assert.True(ReportViews.TryRead(stored, out var view));

        var given = TilePropertiesModel.From("Contacts", null, view, new Dictionary<string, TileFilterRule>(), schema).ToView(schema);

        Assert.Equal(ReportViews.Write(view!), ReportViews.Write(given!));
    }

    // Bug: after picking another date in the form, the tile still groups by the one it followed before, so it can't be saved.
    [Fact]
    public void Picking_another_date_in_the_form_also_groups_by_it()
    {
        var schema = Schema();
        Assert.True(ReportViews.TryRead("""{"kind":"Bar","measures":["Count"],"groupBy":["Created"]}""", out var view));
        var form = TilePropertiesModel.From("Contacts", null, view, new Dictionary<string, TileFilterRule>(), schema);

        form.TileDate = "Changed";
        var given = form.ToView(schema)!;

        Assert.Equal("Changed", given.Date);
        Assert.Equal(["Changed"], given.GroupBy);
        Assert.Null(ReportViews.FindProblem(given, schema));
    }

    // Bug: a dashboard an assistant copies, or a developer adds as code, follows other dates than the original.
    [Fact]
    public async Task An_assistant_and_the_generated_code_keep_the_date_of_each_tile()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();
        var functions = scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>();
        static AssistantTile Tile(string component, string measure, string? date) =>
            new() { Component = component, Title = "Tile", View = new AssistantView { Kind = "number", Measures = [measure], Date = date } };

        var saved = await functions.Save(new("Tests.Dates", "Dates", 30, null,
            [Tile("Tests.Source", "Count", null), Tile("Tests.Source", "Count", "Changed"), Tile("Tests.Particular", "Contacts", "all")]), replace: false, CancellationToken.None);
        var refused = await functions.Save(new("Tests.Refused", "Dates", 30, null, [Tile("Tests.Source", "Count", "Sent")]), replace: false, CancellationToken.None);
        var read = await functions.GetDashboard("Tests.Dates", CancellationToken.None);
        var code = await functions.GetCode("Tests.Dates", CancellationToken.None);

        Assert.Null(saved.Problems);
        Assert.Contains(refused.Problems!, problem => problem.Contains("Changed", StringComparison.Ordinal));
        Assert.Equal([null, "Changed", "all"], read!.Tiles!.Select(tile => tile.View!.Date));
        Assert.Contains("ReportView.Number(\"Count\").ByDate(\"Changed\")", code!.Code, StringComparison.Ordinal);
        Assert.Contains("ReportView.Number(\"Contacts\").ForAllDates()", code.Code, StringComparison.Ordinal);
    }

    // Bug: the hidden checkbox for comparing stays ticked, so the editor can't save the tile and sees nothing to correct.
    [Fact]
    public void Picking_all_dates_in_the_form_ends_the_comparison()
    {
        var schema = Schema();
        Assert.True(ReportViews.TryRead("""{"kind":"Number","measures":["Count"],"compare":true}""", out var view));
        var form = TilePropertiesModel.From("Contacts", null, view, new Dictionary<string, TileFilterRule>(), schema);

        form.TileDate = TilePropertiesModel.AllDates;

        Assert.Null(ReportViews.FindProblem(form.ToView(schema)!, schema));
    }

    // Bug: the properties panel of a tile whose data source has one date or none doesn't open, because comparing depends on the Date field it leaves out.
    [Theory]
    [InlineData("Tests.Placed", null, false, false)]
    [InlineData("Tests.OneDate", null, false, true)]
    [InlineData("Tests.TwoDates", null, true, true)]
    [InlineData("Tests.TwoDates", "Changed", true, true)]
    [InlineData("Tests.OneDate", "Removed", true, true)]
    public async Task The_properties_panel_offers_comparing_only_with_a_range(string source, string? date, bool picksDate, bool compares)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, JsonSerializer.Serialize(new { kind = "Number", measures = new[] { "Items" }, date }), source);
        using var scope = harness.Services.CreateScope();
        var page = ActivatorUtilities.CreateInstance<TilePropertiesPage>(scope.ServiceProvider, Service.Resolve<IFormDataBinder>(), Service.Resolve<IPageLinkGenerator>());
        (page.DashboardId, page.TileId) = (1, 1);

        await page.ConfigurePage();
        var fields = (await page.ConfigureTemplateProperties(new EditTemplateClientProperties())).Items.OfType<IFormComponentClientProperties>().Select(field => field.Name).ToList();

        Assert.Equal(picksDate, fields.Contains(nameof(TilePropertiesModel.TileDate)));
        Assert.Equal(compares, fields.Contains(nameof(TilePropertiesModel.TileCompare)));
    }

    // Bug: a second time dimension is let through as if it were an additional date, or a source can't have more than one additional date.
    [Fact]
    public void A_source_has_one_time_dimension_and_any_number_of_additional_dates()
    {
        var problems = new List<string>();
        new ReportDataSourceBuilder().TimeDimension("A", "A").AdditionalDate("B", "B").AdditionalDate("C", "C").Measure("Count", "Count", ReportFormat.Number).Build(problems);
        Assert.Empty(problems);

        new ReportDataSourceBuilder().TimeDimension("A", "A").TimeDimension("B", "B").Measure("Count", "Count", ReportFormat.Number).Build(problems);
        Assert.Single(problems);
    }
}

/// <summary><see cref="ContactSource"/> with one more date.</summary>
public sealed class DatedContactSource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From("OM_Contact c")
        .TimeDimension("Created", "Created", "c.ContactCreated")
        .AdditionalDate("Changed", "Last change", "c.ContactLastModified")
        .Measure("Contacts", "Contacts", "COUNT(*)", ReportFormat.Number);

    /// <inheritdoc />
    public override void Where(CMS.DataEngine.WhereCondition where, ReportQuery query, ContactSettings settings) => where.WhereEquals("c.ContactSegment", settings.Segment);
}

/// <summary>Rows with one date and no filters.</summary>
public class OneDateSource : RowReportDataSource<DateTime>
{
    /// <inheritdoc />
    public override void Describe(RowReportDataSourceBuilder<DateTime> source) => source.TimeDimension("Created", "Created", row => row).Count("Items", "Items");

    /// <inheritdoc />
    public override Task<IEnumerable<DateTime>> Load(ReportContext context, NoReportSettings settings, CancellationToken cancellationToken) => Task.FromResult<IEnumerable<DateTime>>([]);
}

/// <summary>The same rows with a second date.</summary>
public sealed class TwoDatesSource : OneDateSource
{
    /// <inheritdoc />
    public override void Describe(RowReportDataSourceBuilder<DateTime> source)
    {
        base.Describe(source);
        source.AdditionalDate("Changed", "Changed", row => row);
    }
}
