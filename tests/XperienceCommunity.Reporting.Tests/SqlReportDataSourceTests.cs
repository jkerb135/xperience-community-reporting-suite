using CMS.DataEngine;

using XperienceCommunity.Reporting.Sources;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The queries an SQL data source builds, read as text without a database, and the C# time buckets that match them.</summary>
public class SqlReportDataSourceTests
{
    /// <summary>Starts Kentico's services once, which DataQuery needs to write its text; no database connection is opened.</summary>
    private static readonly Lazy<bool> Kentico = new(() =>
    {
        CMSApplication.PreInit(true);
        return true;
    });

    private static readonly DateOnly To = new(2026, 6, 14);

    /// <summary>Starts Kentico's services.</summary>
    public SqlReportDataSourceTests() => _ = Kentico.Value;

    /// <summary>Builds a query of <see cref="ContactSource"/> with a channel filter value.</summary>
    private static (ContactSource Source, ReportQuery Query) Query(ReportQueryKind kind, IReadOnlyList<ReportGrouping> groupBy, IReadOnlyList<string> measures,
        IReadOnlyList<string>? columns = null, ReportSort? sort = null)
    {
        var source = new ContactSource();
        var builder = new ReportDataSourceBuilder();
        source.Describe(builder);
        var problems = new List<string>();
        var schema = builder.Build(problems);
        Assert.Empty(problems);
        var context = new ReportContext(To.AddDays(-6), To, new Dictionary<string, string> { ["Tests.Channel"] = "filter-secret' OR 1=1--" }, false);
        return (source, new ReportQuery(context, kind, groupBy, measures, columns ?? [], sort, 10, schema));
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
        var text = data.ToString(false);

        Assert.DoesNotContain("secret", text, StringComparison.Ordinal);
        Assert.DoesNotContain("2026", text, StringComparison.Ordinal);
        var values = data.Parameters.Select(parameter => parameter.Value).ToList();
        Assert.Contains("filter-secret' OR 1=1--", values);
        Assert.Contains("setting-secret", values);
        Assert.Contains(To.AddDays(-6).ToDateTime(TimeOnly.MinValue), values);
        Assert.Contains(To.AddDays(1).ToDateTime(TimeOnly.MinValue), values);
    }

    [Fact]
    public void The_query_uses_only_the_declared_expressions_never_the_identifiers()
    {
        var (source, query) = Query(ReportQueryKind.Aggregate, [new("Country", null)], ["Contacts"]);

        var text = source.BuildQuery(query, new ContactSettings()).ToString(false);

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
        var bucket = ReportGrains.Sql("c.ContactCreated", grain);

        var text = source.BuildQuery(query, new ContactSettings()).ToString(false);

        Assert.Contains($"{bucket}) AS [g0]", text, StringComparison.Ordinal);
        Assert.Contains($"GROUP BY {bucket}", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2026-06-14", ReportGrain.Day, "2026-06-14")]
    [InlineData("2026-06-14", ReportGrain.Week, "2026-06-08")]
    [InlineData("2026-06-08", ReportGrain.Week, "2026-06-08")]
    [InlineData("2027-01-01", ReportGrain.Week, "2026-12-28")]
    [InlineData("2026-06-30", ReportGrain.Month, "2026-06-01")]
    public void A_day_falls_in_the_bucket_starting_on_its_Monday_or_first_of_the_month(string day, ReportGrain grain, string start)
    {
        Assert.Equal(DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
            ReportGrains.BucketStart(DateOnly.Parse(day, System.Globalization.CultureInfo.InvariantCulture), grain));
    }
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
        .Rows();

    /// <inheritdoc />
    public override void Where(WhereCondition where, ReportQuery query, ContactSettings settings)
    {
        where.WhereEquals("c.ContactSegment", settings.Segment);
        if (query.Context.Filters.TryGetValue("Tests.Channel", out var channel))
        {
            where.WhereEquals("c.ContactChannel", channel);
        }
    }
}
