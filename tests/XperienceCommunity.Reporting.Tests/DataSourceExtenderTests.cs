using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;

using CMS;
using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.Globalization;

using Kentico.Xperience.Admin.Base.FormAnnotations;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>What an extender adds to a data source's description and queries, and the startup failures of one that doesn't fit.</summary>
public class DataSourceExtenderTests
{
    private static readonly DateOnly to = new(2026, 6, 14);

    /// <summary>Builds an in-memory discoverable assembly with an extender, its filters, and a data source and a widget it can name.</summary>
    /// <param name="extenders">The extenders with their identifier, order, target and filters.</param>
    private static ReportRegistry Register(params (Type Type, string Identifier, int Order, string Target, string[] Filters)[] extenders)
    {
        CustomAttributeBuilder Extender((Type Type, string Identifier, int Order, string Target, string[] Filters) extender)
        {
            var type = typeof(RegisterReportDataSourceExtenderAttribute<>).MakeGenericType(extender.Type);
            return new(type.GetConstructor([typeof(string), typeof(string)])!, [extender.Identifier, extender.Target],
                [type.GetProperty("Order")!, type.GetProperty("Filters")!], [extender.Order, extender.Filters]);
        }

        CustomAttributeBuilder Named(Type attribute, string identifier) => new(attribute.GetConstructor([typeof(string), typeof(string)])!, [identifier, "Name"]);
        CustomAttributeBuilder[] attributes =
        [
            new(typeof(AssemblyDiscoverableAttribute).GetConstructor(Type.EmptyTypes)!, []),
            Named(typeof(RegisterReportFilterAttribute<RegionFilter>), "Tests.Region"),
            Named(typeof(RegisterReportDataSourceAttribute<TypedCountrySource>), "Acme.Contacts"),
            Named(typeof(RegisterReportDataSourceAttribute<ListedContactsSource>), "Acme.Listed"),
            Named(typeof(RegisterReportFilterAttribute<ChannelFilter>), "Tests.Channel"),
            new(typeof(RegisterReportDataSourceAttribute<ProbeSource>).GetConstructor([typeof(string), typeof(string)])!, ["Acme.Plain", "Name"],
                [typeof(RegisterReportDataSourceAttribute<ProbeSource>).GetProperty("Filters")!], [new[] { "Tests.Channel" }]),
            Named(typeof(RegisterReportWidgetAttribute<ProbeWidget>), "Acme.Widget"),
            .. extenders.Select(Extender),
        ];
        return new ReportRegistry([AssemblyBuilder.DefineDynamicAssembly(new AssemblyName($"Dynamic{Guid.NewGuid():N}"), AssemblyBuilderAccess.Run, attributes)]);
    }

    /// <summary>Creates a context in which the given extenders run.</summary>
    private static ReportContext Context(params SqlReportDataSourceExtender[] extenders) =>
        new(to.AddDays(-6), to, new Dictionary<string, IReadOnlyList<string>>(), false) { Extenders = [.. extenders.Select(extender => new AppliedExtender(extender))] };

    // Bug: a site's fields don't reach the pickers, or come in another order after a restart, so a new tile starts with another measure.
    [Fact]
    public void Extenders_add_their_fields_and_filters_after_the_data_sources_own_in_a_fixed_order()
    {
        var registry = Register(
            (typeof(ScoreExtender), "Acme.B", 0, "ACME.contacts", []),
            (typeof(RegionExtender), "Acme.Z", -1, "Acme.Contacts", ["Tests.Region"]),
            (typeof(CityExtender), "Acme.A", 0, "Acme.Contacts", []));

        var source = registry.FindComponent("Acme.Contacts")!;

        Assert.Equal(["Created", "Country", "Contacts", "People", "Score", "AverageScore", "Region", "Town", "City", "Points"], source.Schema!.Fields.Select(field => field.Identifier));
        Assert.Equal(["Tests.Region"], source.Filters.Select(filter => filter.Identifier));
    }

    // Bug: an extender that doesn't fit breaks tiles one by one while people use them, or silently changes what the data source declared.
    [Theory]
    [InlineData(typeof(CityExtender), "Acme.Missing", "Acme.Missing")]
    [InlineData(typeof(CityExtender), "Acme.Widget", "Acme.Widget")]
    [InlineData(typeof(CityExtender), "Acme.Plain", "not an SQL data source")]
    [InlineData(typeof(DuplicateFieldExtender), "Acme.Contacts", "'Country'")]
    [InlineData(typeof(SecondTimeExtender), "Acme.Contacts", "time dimension")]
    [InlineData(typeof(OtherTableExtender), "Acme.Contacts", "From")]
    [InlineData(typeof(RowsExtender), "Acme.Contacts", "Rows")]
    [InlineData(typeof(RelinkingExtender), "Acme.Contacts", "must follow the Dimension")]
    [InlineData(typeof(MisplacedLowerIsBetterExtender), "Acme.Contacts", "must follow the measure")]
    [InlineData(typeof(RejudgingExtender), "Acme.Contacts", "must follow the measure")]
    [InlineData(typeof(UndeclaredClassExtender), "Acme.Contacts", "StateInfo isn't declared")]
    [InlineData(typeof(UnsafeColumnExtender), "Acme.Contacts", "letters, digits and underscores")]
    [InlineData(typeof(RegionExtender), "Acme.Contacts", "FilterBy names the filter")]
    [InlineData(typeof(OfferingExtender), "Acme.Contacts", "offers the filter 'Tests.Region', which is registered already")]
    [InlineData(typeof(OddlyOfferingExtender), "Acme.Contacts", "not a valid code name")]
    [InlineData(typeof(LinkedOfferingExtender), "Acme.Contacts", "stands for the filter 'Tests.Region' already")]
    [InlineData(typeof(TwiceOfferingExtender), "Acme.Contacts", "OffersFilter counts too")]
    [InlineData(typeof(CityExtender), "Acme.Contacts", "nothing applies it", "Tests.Region")]
    [InlineData(typeof(CityExtender), "Acme.Contacts", "is not registered", "Acme.Unknown")]
    [InlineData(typeof(SqlReportDataSourceExtender), "Acme.Contacts", "not a concrete")]
    [InlineData(typeof(TeamColumnExtender), "Acme.Contacts", "without detail rows")]
    [InlineData(typeof(ManyColumnsExtender), "Acme.Listed", "at most 5 row columns")]
    [InlineData(typeof(EmptyColumnExtender), "Acme.Listed", "empty identifier")]
    public void An_extender_that_does_not_fit_stops_the_site_with_a_clear_message(Type extender, string target, string problem, params string[] filters)
    {
        var failure = Assert.Throws<InvalidOperationException>(() => Register((extender, "Acme.Extender", 0, target, filters)));

        Assert.Contains(problem, failure.Message, StringComparison.Ordinal);
    }

    // Bug: two packages use one identifier and one of them silently does nothing.
    [Fact]
    public void An_extender_identifier_registered_twice_stops_the_site() =>
        Assert.Contains("more than once", Assert.Throws<InvalidOperationException>(() => Register(
            (typeof(CityExtender), "Acme.One", 0, "Acme.Contacts", []),
            (typeof(ScoreExtender), "acme.one", 0, "Acme.Contacts", []))).Message, StringComparison.Ordinal);

    // Bug: an extender's column is missing from the records, comes before the data source's own, or shows an amount without the site's currency.
    [Fact]
    public async Task Row_columns_of_extenders_follow_the_data_sources_own()
    {
        var schema = Register((typeof(TeamColumnExtender), "Acme.Team", 0, "Acme.Listed", [])).FindComponent("Acme.Listed")!.Schema!.InCurrency("EUR");

        var columns = await schema.ReadRowColumns(new ListedContactsSource(), null, CancellationToken.None);

        Assert.Equal(["ContactEmail", "AcmeTeam", "AcmeSpent"], columns.Select(column => column.Identifier));
        Assert.Equal(ReportFormat.Currency("EUR"), columns[2].Format);
    }

    // Bug: two extenders, or an extender and the data source, give a column of one name, and the table shows the wrong one's values.
    [Fact]
    public async Task Two_row_columns_of_one_name_are_refused()
    {
        var twice = Assert.Throws<InvalidOperationException>(() => Register(
            (typeof(TeamColumnExtender), "Acme.One", 0, "Acme.Listed", []), (typeof(OtherTeamColumnExtender), "Acme.Two", 0, "Acme.Listed", [])));
        Assert.Contains("'acmeteam'", twice.Message, StringComparison.OrdinalIgnoreCase);

        // The data source's own columns can depend on the tile's settings, so this one shows only when a tile loads.
        var schema = Register((typeof(EmailColumnExtender), "Acme.Email", 0, "Acme.Listed", [])).FindComponent("Acme.Listed")!.Schema!;
        var clash = await Assert.ThrowsAsync<InvalidOperationException>(() => schema.ReadRowColumns(new ListedContactsSource(), null, CancellationToken.None));
        Assert.Contains("'contactemail'", clash.Message, StringComparison.Ordinal);
    }

    // Bug: a data source calls RowColumn, and its column shows nowhere or doesn't count toward the 10 a tile shows.
    [Fact]
    public void Only_an_extender_adds_row_columns() =>
        Assert.Throws<InvalidOperationException>(() => new SqlReportDataSourceBuilder(new ReportDataSourceBuilder()).From<ContactInfo>("c").RowColumn("Team", "Team", "1"));

    // Bug: the table an extender joins is missing from the query of a data source that picks its table by the tile's settings, so its tiles fail.
    [Theory]
    [InlineData("all", "OM_Contact c LEFT JOIN CMS_Country acmeCountry ON acmeCountry.CountryID = c.ContactCountryID")]
    [InlineData("archive", "Archive c LEFT JOIN CMS_Country acmeCountry ON acmeCountry.CountryID = c.ContactCountryID")]
    public void An_extenders_join_follows_whatever_the_data_source_reads(string segment, string from)
    {
        var query = new ReportQuery(Context(new CountryCodeExtender()), ReportQueryKind.Aggregate, [new("CountryCode", null)], ["Contacts"], [], null, 10);

        string text = new SwitchingSource().BuildQuery(query, new ContactSettings { Segment = segment }).ToString(true);

        Assert.Contains(from, text, StringComparison.Ordinal);
        Assert.Contains("acmeCountry.CountryTwoLetterCode", text, StringComparison.Ordinal);
    }

    // Bug: an OR in one condition lets in rows that the filters, the data source or another extender leave out, so people see more than they may.
    [Fact]
    public void An_OR_in_one_condition_never_widens_the_others()
    {
        var context = new ReportContext(to.AddDays(-6), to, new Dictionary<string, IReadOnlyList<string>> { ["Tests.Channel"] = ["web"] }, false)
        {
            Extenders = [new(new NamedContactsExtender()), new(new CityConditionExtender())],
        };

        string text = new EitherSource().BuildQuery(new(context, ReportQueryKind.Aggregate, [], ["Contacts"], [], null, 10), new ContactSettings()).ToString(true);
        string where = string.Join(' ', text[text.IndexOf("WHERE", StringComparison.Ordinal)..].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        Assert.Contains("(c.ContactSegment = N'a' OR c.ContactSegment = N'b')", where, StringComparison.Ordinal);
        Assert.Contains("(c.ContactEmail IS NULL OR c.ContactLastName IS NOT NULL)", where, StringComparison.Ordinal);
        Assert.Contains("AND", where, StringComparison.Ordinal);
        Assert.Contains("c.ContactCity = N'Oslo'", where, StringComparison.Ordinal);
    }

    // Bug: a Number tile compares this period's narrowed figure with an earlier one that an extender's condition doesn't narrow.
    [Fact]
    public void The_previous_period_is_narrowed_by_the_same_extenders()
    {
        var context = Context(new CityConditionExtender());

        Assert.Equal(context.Extenders, context.ForPreviousPeriod().Extenders);
    }

    // Bug: a filter an extender adds is left out of tiles because the data source, which doesn't know it, says it doesn't read it.
    [Fact]
    public void Tiles_follow_a_filter_an_extender_adds()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();

        var read = scope.ServiceProvider.GetRequiredService<TileFilters>().Of(harness.Registry.FindComponent("Tests.Particular")!, null,
            new StoredDashboard(1, "Tests.Dashboard", "Dashboard", 30) { AddedFilters = ["Tests.Town"] });

        Assert.Equal(["Tests.Region", "Tests.Town"], read.Select(filter => filter.Identifier));
    }

    // Bug: the panel saves an extender's setting but its condition runs with the default, or tiles saved before the extender existed stop loading.
    [Theory]
    [InlineData("""{"segment":"vip","city":"Bergen"}""", "Bergen")]
    [InlineData("""{"segment":"vip"}""", "Oslo")]
    [InlineData(null, "Oslo")]
    public async Task An_extender_gets_the_tiles_settings_and_its_defaults_for_the_rest(string? stored, string city)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, View, "Tests.Particular", stored);

        // There is no database to query, so the load ends in an error, after the conditions were asked for.
        await harness.Load();

        Assert.Equal(city, harness.Source.LastCityLimit?.City);
    }

    // Bug: a rule on an extender's setting is checked in the panel only, so a tile written in code shows figures for a setting nobody allowed.
    [Theory]
    [InlineData("""{"city":""}""")]
    [InlineData("""{"smallest":"many"}""")]
    public async Task A_tile_with_an_extender_setting_that_is_refused_asks_to_be_configured(string stored)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.AddSource(1, View, "Tests.Particular", stored);

        Assert.Equal(TileState.NeedsConfiguration, (await harness.Load()).State);
        Assert.Null(harness.Source.LastCityLimit);
    }

    // Bug: two classes have a setting of the same name, so changing one in the panel silently changes the other.
    [Fact]
    public void Two_settings_of_one_name_stop_the_site() =>
        Assert.Contains("the setting 'segment' of", Assert.Throws<InvalidOperationException>(() =>
            Register((typeof(SegmentExtender), "Acme.Extender", 0, "Acme.Contacts", []))).Message, StringComparison.OrdinalIgnoreCase);

    // Bug: an assistant doesn't see an extender's settings, or its value, or the data source's own, is lost on the way to the tile or to the code.
    [Fact]
    public async Task An_assistant_reads_and_writes_the_settings_of_a_data_source_and_its_extenders_together()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();
        var functions = scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>();
        static AssistantDashboard Dashboard(string settings) => new("Tests.Extended", "Extended", 30, null,
            [new AssistantTile { Component = "Tests.Particular", Title = "Contacts", View = new AssistantView { Kind = "number", Measures = ["Contacts"] }, Settings = JsonElement.Parse(settings) }]);

        var described = await functions.GetSettings("Tests.Particular", CancellationToken.None);
        var refused = await functions.Save(Dashboard("""{"town":"Bergen"}"""), replace: false, CancellationToken.None);
        var saved = await functions.Save(Dashboard("""{"segment":"vip","city":"Bergen"}"""), replace: false, CancellationToken.None);
        var read = await functions.GetDashboard("Tests.Extended", CancellationToken.None);
        var code = await functions.GetCode("Tests.Extended", CancellationToken.None);

        Assert.Equal(["segment", "city", "smallest"], described!.Select(setting => setting.Name));
        Assert.Contains("town", Assert.Single(refused.Problems!), StringComparison.Ordinal);
        Assert.Null(saved.Problems);
        Assert.Equal("""{"segment":"vip","city":"Bergen","smallest":0}""", read!.Tiles![0].Settings!.Value.GetRawText());
        Assert.Contains("Segment = \"vip\"", code!.Code, StringComparison.Ordinal);
        Assert.Contains("new CityLimitSettings", code.Code, StringComparison.Ordinal);
        Assert.Contains("City = \"Bergen\"", code.Code, StringComparison.Ordinal);
    }

    // Bug: a tile written in code holds settings no extender reads, and the mistake shows only as wrong figures.
    [Fact]
    public void Settings_of_no_extender_of_the_data_source_are_refused()
    {
        using var harness = new LoaderHarness();
        static TileDefinition Tile(params object[] settings) => new("Tests.Particular", "Contacts", 0, 0, 4, 3) { ExtenderProperties = settings };

        Assert.Null(DashboardProvisioner.FindProblem(Tile(new CityLimitSettings()), harness.Registry));
        Assert.NotNull(DashboardProvisioner.FindProblem(Tile(new CityLimitSettings(), new CityLimitSettings()), harness.Registry));
        Assert.NotNull(DashboardProvisioner.FindProblem(Tile(new ProbeProperties()), harness.Registry));
        Assert.NotNull(DashboardProvisioner.FindProblem(Tile(new ContactSettings()), harness.Registry));
    }

    /// <summary>A view of the test data source.</summary>
    private const string View = """{"kind":"Number","measures":["Contacts"]}""";
}

/// <summary>Settings of <see cref="CityLimitExtender"/>.</summary>
public sealed class CityLimitSettings : IReportSettings
{
    /// <summary>Gets or sets the city kept.</summary>
    [RequiredValidationRule]
    [TextInputComponent(Label = "City", Order = 1)]
    public string City { get; set; } = "Oslo";

    /// <summary>Gets or sets a number.</summary>
    [NumberInputComponent(Label = "Smallest", Order = 2)]
    public int Smallest { get; set; }
}

/// <summary>Keeps contacts of the chosen city, and records the settings.</summary>
/// <param name="probe">The test's probe.</param>
public sealed class CityLimitExtender(SourceProbe probe) : SqlReportDataSourceExtender<CityLimitSettings>
{
    /// <inheritdoc />
    public override void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query, CityLimitSettings settings)
    {
        probe.LastCityLimit = settings;
        where.WhereEquals(columns.Of<ContactInfo>(c => c.ContactCity), settings.City);
    }
}

/// <summary>Settings with the name of a setting of <see cref="ContactSettings"/>.</summary>
public sealed class SegmentSettings : IReportSettings
{
    /// <summary>Gets or sets a text.</summary>
    public string Segment { get; set; } = string.Empty;
}

/// <summary>Has a setting the data source has too.</summary>
public sealed class SegmentExtender : SqlReportDataSourceExtender<SegmentSettings>
{
}

/// <summary>Adds the city.</summary>
public sealed class CityExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Dimension<ContactInfo>("City", "City", "ContactCity");
}

/// <summary>Contacts that can be listed.</summary>
public sealed class ListedContactsSource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.From<ContactInfo>("c").Count("Contacts", "Contacts").RecordsOnly();

    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(ContactSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>([new("ContactEmail", "Email", ReportFormat.Text)]);
}

/// <summary>Adds a text and an amount to the detail rows.</summary>
public sealed class TeamColumnExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .RowColumn("AcmeTeam", "Team", "'East'")
        .RowColumn("AcmeSpent", "Spent", "12.5", ReportFormat.SiteCurrency);
}

/// <summary>Adds a column <see cref="TeamColumnExtender"/> has, in another letter case.</summary>
public sealed class OtherTeamColumnExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.RowColumn("acmeteam", "Team", "'West'");
}

/// <summary>Adds a column the data source has, in another letter case.</summary>
public sealed class EmailColumnExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.RowColumn<ContactInfo>("contactemail", "Email", contact => contact.ContactEmail);
}

/// <summary>Adds more columns than extenders may.</summary>
public sealed class ManyColumnsExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source)
    {
        for (int index = 0; index < 6; index++)
        {
            source.RowColumn($"Acme{index}", "Column", "1");
        }
    }
}

/// <summary>Adds a column without an identifier.</summary>
public sealed class EmptyColumnExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.RowColumn("", "Column", "1");
}

/// <summary>Adds a measure.</summary>
public sealed class ScoreExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Measure("Points", "Points", $"SUM({source.Columns.Of<ContactInfo>("ContactPoints")})", ReportFormat.Number);
}

/// <summary>Adds a region that follows a filter.</summary>
public sealed class RegionExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .Dimension<ContactInfo>("Region", "Region", "ContactRegion")
        .LinksTo("Tests.Region", source.Columns.Of<ContactInfo>("ContactRegion"))
        .FilterBy("Tests.Region", source.Columns.Of<ContactInfo>("ContactRegion"))
        .Dimension<ContactInfo>("Town", "Town", "ContactCity").OffersFilter<ContactInfo>("Tests.Town", c => c.ContactCity);
}

/// <summary>Offers the identifier of a registered filter.</summary>
public sealed class OfferingExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Dimension<ContactInfo>("City", "City", "ContactCity").OffersFilter<ContactInfo>("Tests.Region", c => c.ContactCity);
}

/// <summary>Offers a filter whose identifier isn't a code name.</summary>
public sealed class OddlyOfferingExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Dimension<ContactInfo>("City", "City", "ContactCity").OffersFilter<ContactInfo>("The city!", c => c.ContactCity);
}

/// <summary>Offers a filter with a dimension that is linked to another.</summary>
public sealed class LinkedOfferingExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Dimension<ContactInfo>("City", "City", "ContactCity")
        .LinksTo<ContactInfo>("Tests.Region", c => c.ContactCity).OffersFilter<ContactInfo>("Acme.City", c => c.ContactCity);
}

/// <summary>Offers a filter and applies it too.</summary>
public sealed class TwiceOfferingExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Dimension<ContactInfo>("City", "City", "ContactCity")
        .OffersFilter<ContactInfo>("Acme.City", c => c.ContactCity).FilterBy<ContactInfo>("Acme.City", c => c.ContactCity);
}

/// <summary>Declares a field the data source has, in another letter case.</summary>
public sealed class DuplicateFieldExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Dimension<ContactInfo>("country", "Country", "ContactCity");
}

/// <summary>Declares a second date.</summary>
public sealed class SecondTimeExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.TimeDimension<ContactInfo>("Changed", "Changed", c => c.ContactLastModified);
}

/// <summary>Replaces the data source's table.</summary>
public sealed class OtherTableExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.From("CMS_User c");
}

/// <summary>Turns on the Rows view of a data source without row columns.</summary>
public sealed class RowsExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Rows();
}

/// <summary>Links the data source's own dimension to another filter.</summary>
public sealed class RelinkingExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.LinksTo("Tests.Region", "1");
}

/// <summary>Calls LowerIsBetter after a dimension.</summary>
public sealed class MisplacedLowerIsBetterExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Dimension("City", "City", "c.ContactCity").LowerIsBetter();
}

/// <summary>Calls LowerIsBetter for the data source's own last measure.</summary>
public sealed class RejudgingExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.LowerIsBetter();
}

/// <summary>Reads a class without joining it.</summary>
public sealed class UndeclaredClassExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Dimension<StateInfo>("State", "State", s => s.StateDisplayName);
}

/// <summary>Names a column with SQL in it.</summary>
public sealed class UnsafeColumnExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Dimension<ContactInfo>("Email", "Email", "ContactEmail, 1");
}

/// <summary>Joins the country and adds its code.</summary>
public sealed class CountryCodeExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .LeftJoin<ContactInfo, CountryInfo>("acmeCountry", c => c.ContactCountryID, country => country.CountryID)
        .Dimension<CountryInfo>("CountryCode", "Country code", country => country.CountryTwoLetterCode);
}

/// <summary>Keeps contacts without an email address or with a last name.</summary>
public sealed class NamedContactsExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query) =>
        where.WhereNull(columns.Of<ContactInfo>(c => c.ContactEmail)).Or().WhereNotNull(columns.Of<ContactInfo>(c => c.ContactLastName));
}

/// <summary>Keeps contacts of one city.</summary>
public sealed class CityConditionExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Where(WhereCondition where, SqlReportColumns columns, ReportQuery query) => where.WhereEquals(columns.Of<ContactInfo>(c => c.ContactCity), "Oslo");
}

/// <summary>Contacts from the table of the tile's settings, written as text.</summary>
public sealed class SwitchingSource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From("OM_Contact c")
        .Reads<ContactInfo>("c")
        .Count("Contacts", "Contacts");

    /// <inheritdoc />
    public override string? From(ContactSettings settings) => settings.Segment == "archive" ? "Archive c" : null;
}

/// <summary>Contacts of either of two segments, narrowed by a filter.</summary>
public sealed class EitherSource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From("OM_Contact c")
        .Reads<ContactInfo>("c")
        .FilterBy("Tests.Channel", "c.ContactChannel")
        .Count("Contacts", "Contacts");

    /// <inheritdoc />
    public override void Where(WhereCondition where, ReportQuery query, ContactSettings settings) =>
        where.WhereEquals("c.ContactSegment", "a").Or().WhereEquals("c.ContactSegment", "b");
}

/// <summary>A data source that says it reads only filters it knows.</summary>
public sealed class ParticularSource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.From<ContactInfo>("c").Count("Contacts", "Contacts");

    /// <inheritdoc />
    public override bool ReadsFilter(string filterIdentifier, ContactSettings settings) => false;
}
