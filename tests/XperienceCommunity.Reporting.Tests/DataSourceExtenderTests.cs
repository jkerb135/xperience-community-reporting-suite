using System.Reflection;
using System.Reflection.Emit;

using CMS;
using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.Globalization;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>What an extender adds to a data source's description and queries, and the startup failures of one that doesn't fit.</summary>
public class DataSourceExtenderTests
{
    private static readonly DateOnly to = new(2026, 6, 14);

    /// <summary>Starts Kentico's services, which a query needs to write its text; no database connection is opened.</summary>
    public DataSourceExtenderTests() => KenticoText.Start();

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
        new(to.AddDays(-6), to, new Dictionary<string, IReadOnlyList<string>>(), false) { Extenders = extenders };

    // Bug: a site's fields don't reach the pickers, or come in another order after a restart, so a new tile starts with another measure.
    [Fact]
    public void Extenders_add_their_fields_and_filters_after_the_data_sources_own_in_a_fixed_order()
    {
        var registry = Register(
            (typeof(ScoreExtender), "Acme.B", 0, "ACME.contacts", []),
            (typeof(RegionExtender), "Acme.Z", -1, "Acme.Contacts", ["Tests.Region"]),
            (typeof(CityExtender), "Acme.A", 0, "Acme.Contacts", []));

        var source = registry.FindComponent("Acme.Contacts")!;

        Assert.Equal(["Created", "Country", "Contacts", "People", "Score", "AverageScore", "Region", "City", "Points"], source.Schema!.Fields.Select(field => field.Identifier));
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
    [InlineData(typeof(UndeclaredClassExtender), "Acme.Contacts", "StateInfo isn't declared")]
    [InlineData(typeof(UnsafeColumnExtender), "Acme.Contacts", "letters, digits and underscores")]
    [InlineData(typeof(RegionExtender), "Acme.Contacts", "FilterBy names the filter")]
    [InlineData(typeof(CityExtender), "Acme.Contacts", "nothing applies it", "Tests.Region")]
    [InlineData(typeof(CityExtender), "Acme.Contacts", "is not registered", "Acme.Unknown")]
    [InlineData(typeof(SqlReportDataSourceExtender), "Acme.Contacts", "not a concrete")]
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
            Extenders = [new NamedContactsExtender(), new CityConditionExtender()],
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

        var read = scope.ServiceProvider.GetRequiredService<TileFilters>().Of(harness.Registry.FindComponent("Tests.Particular")!, null);

        Assert.Equal(["Tests.Region"], read.Select(filter => filter.Identifier));
        Assert.NotNull(scope.ServiceProvider.GetService<RegionExtender>());
    }
}

/// <summary>Adds the city.</summary>
public sealed class CityExtender : SqlReportDataSourceExtender
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source.Dimension<ContactInfo>("City", "City", "ContactCity");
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
        .FilterBy("Tests.Region", source.Columns.Of<ContactInfo>("ContactRegion"));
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
