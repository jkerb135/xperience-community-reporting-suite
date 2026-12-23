using CMS.ContentEngine;
using CMS.DataEngine;
using CMS.Membership;

using Kentico.Xperience.Admin.Base.UIPages;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The records behind a number: who may list them, and which ones they are.</summary>
public class RecordsTests
{
    private static readonly DateTime today = LoaderHarness.Today.ToDateTime(TimeOnly.MinValue);

    /// <summary>Everything the sales source asks for.</summary>
    internal static readonly string[] Allowed = [$"{MembersApplication.IDENTIFIER} {SystemPermissions.VIEW}", $"{UsersApplication.IDENTIFIER} {SystemPermissions.UPDATE}"];

    /// <summary>Gives a site with a tile of the sales source.</summary>
    /// <param name="view">The tile's view.</param>
    /// <param name="sales">The rows.</param>
    /// <returns>The site; the caller disposes it.</returns>
    private static LoaderHarness Site(string view, params Sale[] sales)
    {
        var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, view, "Tests.Sales");
        harness.Sales.Sales = sales;
        return harness;
    }

    /// <summary>Lists the buyers of a records answer.</summary>
    /// <param name="outcome">The answer.</param>
    /// <returns>The first column.</returns>
    private static IEnumerable<object?> Buyers(TileOutcome outcome) => outcome.Result is EmptyReportResult ? [] : Assert.IsType<TableResult>(outcome.Result).Rows.Select(row => row[0]);

    // Bugs: seeing a dashboard is enough to list names, one of two permissions is enough, or a person without them learns the keys from a result cached for someone else.
    [Fact]
    public async Task Only_who_has_every_permission_is_offered_and_given_the_records()
    {
        using var harness = Site("""{"kind":"Number","measures":["Sales"]}""", new Sale(today, "Tea", Buyer: "ann"));

        string? key = Assert.IsType<KpiResult>((await harness.Load(applications: Allowed)).Result).RecordsKey;
        Assert.NotNull(key);
        Assert.Equal(["ann"], Buyers(await harness.Load(applications: Allowed, recordsKey: key)));
        foreach (string[]? some in (string[]?[])[null, [], [Allowed[0]], [Allowed[1]]])
        {
            Assert.Null(Assert.IsType<KpiResult>((await harness.Load(applications: some)).Result).RecordsKey);
            var refused = await harness.Load(applications: some, recordsKey: key);
            Assert.Equal(TileState.InvalidRequest, refused.State);
            Assert.Null(refused.Result);
        }
    }

    // Bug: a data source with detail rows whose developer never thought of records lists them, to administrators or to everyone.
    [Fact]
    public async Task A_source_that_names_no_permission_offers_nobody_records()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, """{"kind":"Number","measures":["Articles"]}""", "Tests.Articles");

        var tile = await harness.Load(applications: Allowed);

        Assert.Null(Assert.IsType<KpiResult>(tile.Result).RecordsKey);
        Assert.Equal(TileState.InvalidRequest, (await harness.Load(applications: Allowed, recordsKey: "{}")).State);
    }

    // Bug: the tile's own permission stops counting once someone asks for the records instead of the tile.
    [Fact]
    public async Task Who_may_not_see_the_tile_gets_no_records()
    {
        using var harness = Site("""{"kind":"Number","measures":["Sales"]}""", new Sale(today, "Tea", Buyer: "ann"));

        Assert.Equal(TileState.NotFound, (await harness.Load(permitted: false, applications: Allowed, recordsKey: "{}")).State);
    }

    // Bugs: a bar lists everyone's records, "(none)" lists none or all, groups that differ in case lose records, or records outside the range or filter come along.
    [Fact]
    public async Task A_bar_lists_the_records_it_counts_newest_first()
    {
        using var harness = Site("""{"kind":"Bar","measures":["Sales"],"groupBy":["Channel"],"topN":5}""",
            new(today.AddDays(-2), "Tea", Buyer: "old", Channel: "web"), new(today, "Tea", Buyer: "new", Channel: "WEB"), new(today, "Tea", Buyer: "nobody"),
            new(today, "Tea", Buyer: "other", Channel: "shop"), new(today.AddDays(-30), "Tea", Buyer: "earlier", Channel: "web"));

        var rows = Assert.IsType<BreakdownResult>((await harness.Load(applications: Allowed)).Result).Rows;
        foreach (var row in rows)
        {
            Assert.Equal((int)row.Value, Buyers(await harness.Load(applications: Allowed, recordsKey: row.RecordsKey)).Count());
        }

        Assert.Equal(["nobody"], Buyers(await harness.Load(applications: Allowed, recordsKey: rows.Single(row => row.FilterValue is null).RecordsKey)));
        var filtered = await harness.Load(applications: Allowed, recordsKey: "{}", filters: new() { ["Tests.Channel"] = ["shop"] });
        Assert.Equal(["other"], Buyers(filtered));
    }

    // Bug: "Other" lists the records of one group, or all of them.
    [Fact]
    public async Task Other_offers_no_records()
    {
        using var harness = Site("""{"kind":"Bar","measures":["Sales"],"groupBy":["Product"],"topN":5,"other":true}""",
            [.. Enumerable.Range(0, 7).Select(index => new Sale(today, $"P{index}"))]);

        var rows = Assert.IsType<BreakdownResult>((await harness.Load(applications: Allowed)).Result).Rows;

        Assert.All(rows, row => Assert.Equal(row.IsOther, row.RecordsKey is null));
        Assert.Contains(rows, row => row.IsOther);
    }

    // Bug: "No country" on a map, which adds up several groups, lists only one of them.
    [Fact]
    public async Task No_country_on_a_map_lists_everything_it_adds_up()
    {
        using var harness = Site("""{"kind":"Map","measures":["Sales"],"groupBy":["Country"]}""", new Sale(today, "Tea", Buyer: "ann"), new Sale(today, "Tea", Buyer: "bob", Country: "DE"));

        var rows = Assert.IsType<BreakdownResult>((await harness.Load(applications: Allowed)).Result).Rows;

        Assert.Equal(["bob"], Buyers(await harness.Load(applications: Allowed, recordsKey: rows.Single(row => row.CountryCode == "DE").RecordsKey)));
        Assert.Equal(["ann"], Buyers(await harness.Load(applications: Allowed, recordsKey: rows.Single(row => row.CountryCode is null).RecordsKey)));
    }

    // Bug: a bar of a month lists only its first day, or days before the dashboard's range.
    [Fact]
    public async Task A_bar_of_a_month_lists_the_month_within_the_range()
    {
        using var harness = Site("""{"kind":"Bar","measures":["Sales"],"groupBy":["At"],"grain":"Month","topN":5}""",
            new Sale(today, "Tea", Buyer: "in"), new Sale(new DateTime(2026, 6, 1), "Tea", Buyer: "before the range"));

        var row = Assert.Single(Assert.IsType<BreakdownResult>((await harness.Load(applications: Allowed)).Result).Rows);

        Assert.Equal(["in"], Buyers(await harness.Load(applications: Allowed, recordsKey: row.RecordsKey)));
    }

    // Bug: a line split by a dimension lists the records of all its lines.
    [Fact]
    public async Task A_split_line_lists_its_own_records()
    {
        using var harness = Site("""{"kind":"Line","measures":["Sales"],"splitBy":"Channel"}""",
            new Sale(today, "Tea", Buyer: "ann", Channel: "web"), new Sale(today.AddDays(-1), "Tea", Buyer: "eve", Channel: "web"), new Sale(today, "Tea", Buyer: "bob", Channel: "shop"));

        string? key = Assert.IsType<SeriesResult>((await harness.Load(applications: Allowed)).Result).Series.Single(line => line.FilterValue == "web").RecordsKey;

        Assert.Equal(["ann", "eve"], Buyers(await harness.Load(applications: Allowed, recordsKey: key)));
        Assert.Equal(["ann"], Buyers(await harness.Load(applications: Allowed, recordsKey: key, from: LoaderHarness.Today)));
    }

    // Bug: a key changed in the browser reads a field the tile doesn't show, or fails the request with a server error.
    [Theory]
    [InlineData("""{"Country":"DE"}""")]
    [InlineData("not a key")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task A_key_the_tile_did_not_give_is_refused(string key)
    {
        using var harness = Site("""{"kind":"Bar","measures":["Sales"],"groupBy":["Product"],"topN":5}""", new Sale(today, "Tea"));

        Assert.Equal(TileState.InvalidRequest, (await harness.Load(applications: Allowed, recordsKey: key)).State);
    }

    // Bug: a list cut at 500 looks complete.
    [Fact]
    public async Task A_list_that_is_cut_has_one_row_more_to_tell()
    {
        using var harness = Site("""{"kind":"Number","measures":["Sales"]}""", [.. Enumerable.Range(0, 600).Select(_ => new Sale(today, "Tea"))]);

        Assert.Equal(TableResult.MaxRows + 1, Buyers(await harness.Load(applications: Allowed, recordsKey: "{}")).Count());
    }

    // Bugs: a widget gets other settings or another range than the tile's, or what it returned for one person is offered to another.
    [Fact]
    public async Task A_widget_is_asked_with_the_key_it_gave()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1, properties: """{"count":3}""");
        harness.Probe.Behavior = _ => Task.FromResult<ReportResult>(new KpiResult(1, null, ReportFormat.Number) { RecordsKey = "mine" });

        Assert.Equal("mine", Assert.IsType<KpiResult>((await harness.Load(applications: Allowed)).Result).RecordsKey);
        Assert.Null(Assert.IsType<KpiResult>((await harness.Load(applications: [])).Result).RecordsKey);
        var records = await harness.Load(applications: Allowed, recordsKey: "mine", from: LoaderHarness.Today);

        Assert.IsType<TableResult>(records.Result);
        var (context, recordsKey, properties) = harness.Probe.LastRecords!.Value;
        Assert.Equal(("mine", 3, LoaderHarness.Today), (recordsKey, properties.Count, context.From));
    }

    // Bugs: the attribute with only workspaces lets everyone in when there are none, one workspace of two is enough, an application nobody registered counts as granted, or the attribute for the other contact model does.
    [Theory]
    [InlineData(null, false, new int[0], false)]
    [InlineData(null, true, new[] { 5 }, false)]
    [InlineData(null, true, new[] { 5, 6 }, true)]
    [InlineData(MembersApplication.IDENTIFIER, false, new int[0], true)]
    [InlineData(MembersApplication.IDENTIFIER, true, new[] { 5 }, false)]
    [InlineData("Nobody.Registered.This", false, new int[0], false)]
    public async Task Workspaces_and_a_registered_application_are_needed(string? application, bool hasWorkspaces, int[] viewable, bool expected)
    {
        using var harness = new LoaderHarness();
        var access = harness.Services.CreateScope().ServiceProvider.GetRequiredService<RecordsAccess>();
        harness.Source.Workspaces = hasWorkspaces ? [new(typeof(FormsApplication), 5), new(typeof(FormsApplication), 6)] : [];
        var viewer = new ReportViewer(42, _ => Task.FromResult(true), workspace => Task.FromResult(viewable.Contains(workspace.WorkspaceId)), (_, _, _) => Task.FromResult(true));
        var permission = application is null ? new RecordsPermissionAttribute() : new RecordsPermissionAttribute(application);

        Task<bool> Ask(params RecordsPermissionAttribute[] permissions) =>
            access.IsAllowed(harness.Registry.FindComponent("Tests.Source")! with { Records = permissions }, new ProbeSource(harness.Source), null, viewer, CancellationToken.None);

        Assert.Equal(expected, await Ask(permission));
        Assert.False(await Ask(new RecordsPermissionAttribute(MembersApplication.IDENTIFIER) { Availability = ReportAvailability.WithCustomerDataPlatform }));
    }

    // Bug: Forms, whose permissions Kentico keeps per workspace, is asked for as a whole and so refuses everyone but administrators, or one form's workspace is enough for two.
    [Theory]
    [InlineData(new[] { 5 }, false)]
    [InlineData(new[] { 5, 6 }, true)]
    public async Task An_application_with_workspaces_is_checked_in_each_of_them(int[] viewable, bool expected)
    {
        var permissions = new FakePermissions();
        permissions.Viewable.UnionWith(viewable.Select(workspace => (typeof(FormsApplication), workspace)));
        permissions.Denied.Add(SystemPermissions.VIEW);
        var access = new WorkspaceAccess(permissions, new FakeChannels(), new FakeSignedIn(), permissions);

        Assert.Equal(expected, await access.HasPermission(FormsApplication.IDENTIFIER, SystemPermissions.VIEW, [new(typeof(FormsApplication), 5), new(typeof(FormsApplication), 6)]));
        Assert.False(await access.HasPermission(MembersApplication.IDENTIFIER, SystemPermissions.VIEW, []));
    }

    // Bugs: one email channel of two is enough, a site without any lets everyone in, or a website channel counts as one.
    [Theory]
    [InlineData(new int[0], new[] { 7, 8, 9 }, false)]
    [InlineData(new[] { 7, 8 }, new[] { 7, 9 }, false)]
    [InlineData(new[] { 7, 8 }, new[] { 7, 8 }, true)]
    public async Task An_application_of_channels_is_checked_in_every_channel_of_its_type(int[] emailChannels, int[] viewable, bool expected)
    {
        var channels = new FakeChannels { Channels = { (9, ChannelType.Website) } };
        channels.Channels.AddRange(emailChannels.Select(id => (id, ChannelType.Email)));
        var signedIn = new FakeSignedIn();
        int userId = (await signedIn.Get())!.UserID;
        channels.Viewable.UnionWith(viewable.Select(id => (userId, id)));
        var permissions = new FakePermissions();

        Assert.Equal(expected, await new WorkspaceAccess(permissions, channels, signedIn, permissions).HasPermission(EmailChannelApplication.IDENTIFIER, SystemPermissions.VIEW, []));
    }

    // Bug: the selected value becomes part of the SQL text, or records without a value are looked for with "= NULL", which finds none.
    [Fact]
    public void The_selected_value_is_a_parameter()
    {
        var context = new ReportContext(LoaderHarness.Today, LoaderHarness.Today, new Dictionary<string, IReadOnlyList<string>>(), false);
        DataQuery Build(string? value) => new ContactSource().BuildQuery(
            new ReportQuery(context, ReportQueryKind.Rows, [], [], ["ContactEmail"], null, 10) { Selection = [new("Country", value)], IsForRecords = true }, new ContactSettings());

        var data = Build("secret' OR 1=1--");

        Assert.DoesNotContain("secret", data.ToString(false), StringComparison.Ordinal);
        Assert.Contains("secret' OR 1=1--", data.Parameters.Select(parameter => parameter.Value));
        Assert.Contains("(c.ContactCountryID) IS NULL", Build(null).ToString(true), StringComparison.Ordinal);
    }

    // Bug: who did, bought or was sent what shows on dashboards, whose readers may not open those applications.
    [Theory]
    [InlineData("XperienceReporting.Members")]
    [InlineData("XperienceReporting.Contacts")]
    [InlineData("XperienceReporting.Activities")]
    [InlineData("XperienceReporting.ProductsSold")]
    [InlineData("XperienceReporting.Emails")]
    public void These_sources_list_single_rows_only_as_records(string source)
    {
        using var harness = new LoaderHarness(options => options.IncludeMembers());

        var component = harness.Registry.FindComponent(source)!;

        Assert.False(component.Schema!.HasRows);
        Assert.True(component.Schema.HasRecords);
        Assert.NotEmpty(component.Records);
    }

    // Bug: a mistyped identifier of an application stays unnoticed, or a right one is reported.
    [Fact]
    public void An_application_nobody_registered_is_found()
    {
        using var harness = new LoaderHarness();
        var sales = harness.Registry.FindComponent("Tests.Sales")!;

        Assert.Empty(RecordsAccess.FindUnregistered([sales, sales with { Records = [new(EmailChannelApplication.IDENTIFIER)] }]));
        Assert.Equal([(sales.Identifier, "Tests.Typo")], RecordsAccess.FindUnregistered([sales with { Records = [new("Tests.Typo")] }]).Select(found => (found.Component.Identifier, found.Application)));
    }
}
