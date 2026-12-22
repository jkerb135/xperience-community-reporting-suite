using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.Globalization;

using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The queries an SQL data source builds, read as text without a database, and the C# time buckets that match them.</summary>
public class SqlReportDataSourceTests
{
    /// <summary>Starts Kentico's services once, which DataQuery needs to write its text; no database connection is opened.</summary>
    private static readonly Lazy<bool> kentico = new(() =>
    {
        CMSApplication.PreInit(true);

        // Typed sources read table names from Kentico's classes, which live in the database.
        new ContactInfo().TypeInfo.ClassStructureInfo = new ClassStructureInfo(ContactInfo.OBJECT_TYPE, string.Empty, "OM_Contact");
        new CountryInfo().TypeInfo.ClassStructureInfo = new ClassStructureInfo(CountryInfo.OBJECT_TYPE, string.Empty, "CMS_Country");
        return true;
    });

    private static readonly DateOnly to = new(2026, 6, 14);

    /// <summary>Starts Kentico's services.</summary>
    public SqlReportDataSourceTests() => _ = kentico.Value;

    /// <summary>Builds a query of <see cref="ContactSource"/> with a channel filter value.</summary>
    private static (ContactSource Source, ReportQuery Query) Query(ReportQueryKind kind, IReadOnlyList<ReportGrouping> groupBy, IReadOnlyList<string> measures,
        IReadOnlyList<string>? columns = null, ReportSort? sort = null)
    {
        var source = new ContactSource();
        var context = new ReportContext(to.AddDays(-6), to, new Dictionary<string, IReadOnlyList<string>> { ["Tests.Channel"] = ["filter-secret' OR 1=1--"] }, false);
        return (source, new ReportQuery(context, kind, groupBy, measures, columns ?? [], sort, 10));
    }

    [Theory]
    [InlineData(ReportQueryKind.Aggregate)]
    [InlineData(ReportQueryKind.Rows)]
    public void Filter_setting_and_range_values_are_parameters_never_query_text(ReportQueryKind kind)
    {
        var (source, query) = kind == ReportQueryKind.Aggregate
            ? Query(kind, [new("Country", null)], ["Contacts"], sort: new("Contacts", true))
            : Query(kind, [], [], ["ContactEmail"], new("ContactEmail", false));

        var data = source.BuildQuery(query, new ContactSettings { Segment = "setting-secret" });
        string text = data.ToString(false);

        Assert.DoesNotContain("secret", text, StringComparison.Ordinal);
        Assert.DoesNotContain("2026", text, StringComparison.Ordinal);
        var values = data.Parameters.Select(parameter => parameter.Value).ToList();
        Assert.Contains("filter-secret' OR 1=1--", values);
        Assert.Contains("setting-secret", values);
        Assert.Contains(to.AddDays(-6).ToDateTime(TimeOnly.MinValue), values);
        Assert.Contains(to.AddDays(1).ToDateTime(TimeOnly.MinValue), values);
    }

    // Bug: only the first of several chosen values narrows the query, or a quote in one ends the SQL string.
    [Fact]
    public void Every_chosen_filter_value_reaches_the_query_as_an_escaped_text()
    {
        var context = new ReportContext(to.AddDays(-6), to, new Dictionary<string, IReadOnlyList<string>> { ["Tests.Channel"] = ["web", "x' OR 1=1--"] }, false);
        var query = new ReportQuery(context, ReportQueryKind.Aggregate, [], ["Contacts"], [], null, 10);

        string text = new ContactSource().BuildQuery(query, new ContactSettings()).ToString(true);

        Assert.Contains("c.ContactChannel", text, StringComparison.Ordinal);
        Assert.Contains("'web'", text, StringComparison.Ordinal);
        Assert.Contains("'x'' OR 1=1--'", text, StringComparison.Ordinal);
    }

    // Bug: a typed join or column comes out with the wrong table, alias or ON clause, so tiles count the wrong rows or fail to load.
    [Theory]
    [InlineData(ReportGrain.Day)]
    [InlineData(null)]
    public void A_typed_description_writes_the_same_query_as_its_SQL_text(ReportGrain? grain)
    {
        var context = new ReportContext(to.AddDays(-6), to, new Dictionary<string, IReadOnlyList<string>>(), false);
        IReadOnlyList<ReportGrouping> groupBy = grain is { } time ? [new("Created", time)] : [new("Country", null)];
        var query = new ReportQuery(context, ReportQueryKind.Aggregate, groupBy, ["Contacts", "People", "Score", "AverageScore"], [], null, 10);

        Assert.Equal(new TextCountrySource().BuildQuery(query, new ContactSettings()).ToString(true),
            new TypedCountrySource().BuildQuery(query, new ContactSettings()).ToString(true));
    }

    [Fact]
    public void The_query_uses_only_the_declared_expressions_never_the_identifiers()
    {
        var (source, query) = Query(ReportQueryKind.Aggregate, [new("Country", null)], ["Contacts"]);

        string text = source.BuildQuery(query, new ContactSettings()).ToString(false);

        Assert.Contains("c.ContactCountryID", text, StringComparison.Ordinal);
        Assert.Contains("COUNT(*)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Country]", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Contacts", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("group", "ContactEmail")]
    [InlineData("group", "Contacts")]
    [InlineData("measure", "Country")]
    [InlineData("measure", "COUNT(*)")]
    [InlineData("sort", "ContactEmail")]
    public void A_query_naming_anything_not_declared_for_that_role_is_refused(string role, string identifier)
    {
        var (source, query) = role switch
        {
            "group" => Query(ReportQueryKind.Aggregate, [new(identifier, null)], ["Contacts"]),
            "measure" => Query(ReportQueryKind.Aggregate, [], [identifier]),
            _ => Query(ReportQueryKind.Aggregate, [], ["Contacts"], sort: new(identifier, true)),
        };

        Assert.Throws<InvalidOperationException>(() => source.BuildQuery(query, new ContactSettings()));
    }

    [Theory]
    [InlineData(ReportGrain.Day)]
    [InlineData(ReportGrain.Week)]
    [InlineData(ReportGrain.Month)]
    public void A_time_grouping_selects_and_groups_by_the_same_bucket_expression(ReportGrain grain)
    {
        var (source, query) = Query(ReportQueryKind.Aggregate, [new("Created", grain)], ["Contacts"]);
        string bucket = ReportGrains.Sql("c.ContactCreated", grain);

        string text = source.BuildQuery(query, new ContactSettings()).ToString(false);

        Assert.Contains($"{bucket}) AS [g0]", text, StringComparison.Ordinal);
        Assert.Contains($"GROUP BY {bucket}", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2026-06-14", ReportGrain.Day, "2026-06-14")]
    [InlineData("2026-06-14", ReportGrain.Week, "2026-06-08")]
    [InlineData("2026-06-08", ReportGrain.Week, "2026-06-08")]
    [InlineData("2027-01-01", ReportGrain.Week, "2026-12-28")]
    [InlineData("2026-06-30", ReportGrain.Month, "2026-06-01")]
    public void A_day_falls_in_the_bucket_starting_on_its_Monday_or_first_of_the_month(string day, ReportGrain grain, string start) => Assert.Equal(DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
            ReportGrains.BucketStart(DateOnly.Parse(day, System.Globalization.CultureInfo.InvariantCulture), grain));
}

/// <summary>Settings of <see cref="ContactSource"/>.</summary>
public sealed class ContactSettings : IReportSettings
{
    /// <summary>Gets or sets a text setting that ends up in a condition.</summary>
    public string Segment { get; set; } = "all";
}

/// <summary>An SQL data source over contacts, used only to build query text.</summary>
public sealed class ContactSource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From("OM_Contact c")
        .TimeDimension("Created", "Created", "c.ContactCreated")
        .Dimension("Country", "Country", "c.ContactCountryID", ReportDimensionType.Number)
        .Measure("Contacts", "Contacts", "COUNT(*)", ReportFormat.Number)
        .FilterBy("Tests.Channel", "c.ContactChannel")
        .Rows();

    /// <inheritdoc />
    public override void Where(WhereCondition where, ReportQuery query, ContactSettings settings) => where.WhereEquals("c.ContactSegment", settings.Segment);
}

/// <summary>Contacts by country, declared as SQL text.</summary>
public sealed class TextCountrySource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From("OM_Contact c LEFT JOIN CMS_Country co ON co.CountryID = c.ContactCountryID")
        .TimeDimension("Created", "Created", "c.ContactCreated")
        .Dimension("Country", "Country", "co.CountryDisplayName")
        .Measure("Contacts", "Contacts", "COUNT(*)", ReportFormat.Number)
        .Measure("People", "People", "COUNT(DISTINCT c.ContactGUID)", ReportFormat.Number, additive: false)
        .Measure("Score", "Score", "SUM(c.ContactCountryID)", ReportFormat.Number)
        .Measure("AverageScore", "Average score", "AVG(CAST(c.ContactCountryID AS decimal(38, 6)))", ReportFormat.Number, additive: false);
}

/// <summary>The same contacts by country, declared through Info classes.</summary>
public sealed class TypedCountrySource : SqlReportDataSource<ContactSettings>
{
    /// <inheritdoc />
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From<ContactInfo>("c")
        .LeftJoin<ContactInfo, CountryInfo>("co", c => c.ContactCountryID, co => co.CountryID)
        .TimeDimension<ContactInfo>("Created", "Created", c => c.ContactCreated)
        .Dimension<CountryInfo>("Country", "Country", co => co.CountryDisplayName)
        .Count("Contacts", "Contacts")
        .CountDistinct<ContactInfo>("People", "People", c => c.ContactGUID)
        .Sum<ContactInfo>("Score", "Score", c => c.ContactCountryID, ReportFormat.Number)
        .Average<ContactInfo>("AverageScore", "Average score", c => c.ContactCountryID, ReportFormat.Number);
}
