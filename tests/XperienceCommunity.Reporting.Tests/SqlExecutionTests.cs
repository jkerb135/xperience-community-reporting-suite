using CMS.Activities;
using CMS.Websites;

using DancingGoat.Reporting.Docs;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>A theory that runs only where <see cref="ConnectionVariable"/> names an Xperience database; elsewhere it is skipped.</summary>
public sealed class DatabaseTheoryAttribute : TheoryAttribute
{
    /// <summary>The environment variable with the connection string.</summary>
    public const string ConnectionVariable = "REPORTING_TEST_DATABASE";

    /// <summary>Skips the test when there is no database.</summary>
    public DatabaseTheoryAttribute()
    {
        if (string.IsNullOrEmpty(ConnectionString))
        {
            Skip = $"Set {ConnectionVariable} to the connection string of an Xperience database.";
        }
    }

    /// <summary>Gets the connection string; null or empty without a database.</summary>
    public static string? ConnectionString => Environment.GetEnvironmentVariable(ConnectionVariable);
}

/// <summary>Runs the queries of the built-in data sources on SQL Server. They only read the database, or write to temporary tables.</summary>
public class SqlExecutionTests
{
    private static readonly DateOnly from = new(2026, 6, 1);
    private static readonly DateOnly to = new(2026, 6, 14);

    // Bug: a field, join or column that SQL Server refuses, or that a new Xperience version renamed, breaks a tile only on a live site.
    // Form submissions isn't here: Kentico looks its tables up over a connection of its own.
    [DatabaseTheory]
    [InlineData(ActivitiesSource.Identifier, false)]
    [InlineData(ActivitiesSource.Identifier, true)]
    [InlineData(ContactsSource.Identifier, false)]
    [InlineData(ContactsSource.Identifier, true)]
    [InlineData(ContentItemsSource.Identifier, false)]
    [InlineData(OrdersSource.Identifier, false)]
    [InlineData(ProductsSoldSource.Identifier, false)]
    [InlineData(EmailsSource.Identifier, false)]
    [InlineData(MembersSource.Identifier, false)]
    public async Task SQL_Server_accepts_every_field_and_row_column(string source, bool customerDataPlatform)
    {
        using var harness = new LoaderHarness { CustomerDataPlatform = customerDataPlatform };
        var detector = harness.Services.GetRequiredService<CustomerDataPlatformDetector>();
        await (source switch
        {
            ActivitiesSource.Identifier => RunAll(new ActivitiesSource(detector, Options.Create(new WebsiteChannelDomainOptions())),
                new ActivitiesSettings { ActivityType = PredefinedActivityType.PAGE_VISIT, LeaveOutOwnSites = true }, customerDataPlatform),
            ContactsSource.Identifier => RunAll(new ContactsSource(detector), new ContactsSettings(), customerDataPlatform),
            ContentItemsSource.Identifier => RunAll(new ContentItemsSource(null!), new ContentItemsSettings(), customerDataPlatform),
            OrdersSource.Identifier => RunAll(new OrdersSource(Options.Create(new ReportingOptions())), new OrdersSettings(), customerDataPlatform),
            ProductsSoldSource.Identifier => RunAll(new ProductsSoldSource(Options.Create(new ReportingOptions())), new OrdersSettings(), customerDataPlatform),
            EmailsSource.Identifier => RunAll(new EmailsSource(), new EmailsSettings(), customerDataPlatform),
            MembersSource.Identifier => RunAll(new MembersSource(), new NoReportSettings(), customerDataPlatform),
            _ => throw new ArgumentOutOfRangeException(nameof(source)),
        });
    }

    // Bugs: visits from the site's own pages count as visits from another site, or visits without a referrer are left out with them.
    [DatabaseTheory]
    [InlineData("https://www.google.com/search?q=1", true)]
    [InlineData("https://notstored.example/", true)]
    [InlineData(null, true)]
    [InlineData("https://stored.example/a", false)]
    [InlineData("https://www.stored.example:8080/path/a", false)]
    [InlineData("https://alias.example/", false)]
    [InlineData("https://www.french.example/a?b=c", false)]
    public async Task Only_visits_from_the_sites_own_domains_are_left_out(string? referrer, bool counts)
    {
        using var harness = new LoaderHarness();
        var source = new ActivitiesSource(harness.Services.GetRequiredService<CustomerDataPlatformDetector>(),
            BuiltInTests.Domains(["alias.example:5000/site"], ["www.French.example"]));
        var context = new ReportContext(from, to, new Dictionary<string, IReadOnlyList<string>>(), false);
        string query = source.BuildQuery(new(context, ReportQueryKind.Aggregate, [], ["Activities"], [], null, 10),
                new ActivitiesSettings { ActivityType = PredefinedActivityType.PAGE_VISIT, LeaveOutOwnSites = true })
            .ToString(true)
            .Replace("OM_Activity a", "#Activity a", StringComparison.Ordinal)
            .Replace("CMS_WebsiteChannel own", "#Channel own", StringComparison.Ordinal);

        await using var connection = new SqlConnection(DatabaseTheoryAttribute.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("""
            CREATE TABLE #Channel (WebsiteChannelDomain nvarchar(400) COLLATE DATABASE_DEFAULT);
            INSERT #Channel VALUES (N'www.stored.example:8080/path'), (N'');
            SELECT TOP 0 * INTO #Activity FROM OM_Activity UNION ALL SELECT TOP 0 * FROM OM_Activity;
            INSERT #Activity (ActivityID, ActivityContactID, ActivityCreated, ActivityType, ActivityURLReferrer) VALUES (1, 1, '20260602', 'pagevisit', @referrer);
            """, connection);
        command.Parameters.AddWithValue("@referrer", (object?)referrer ?? DBNull.Value);

        // One batch, because temporary tables made by a command with parameters end with it.
        command.CommandText += query;
        Assert.Equal(counts ? 1 : 0, await command.ExecuteScalarAsync());
    }

    // Bugs: the overdue orders sample misses orders older than the dashboard's range, or counts paid orders, or an order on the last day it is still in time.
    [DatabaseTheory]
    [InlineData("2024-01-10 09:00", "Pending", 14, true)]
    [InlineData("2026-05-31 23:59", "Pending", 14, true)]
    [InlineData("2026-06-01 00:00", "Pending", 14, false)]
    [InlineData("2024-01-10 09:00", "PaymentReceived", 14, false)]
    [InlineData("2026-06-14 09:00", "Pending", null, true)]
    public async Task Only_unpaid_orders_older_than_the_days_of_the_tile_are_overdue(string placed, string status, int? days, bool counts)
    {
        var extender = new OverdueOrdersExtender(new FixedClock(new DateTimeOffset(2026, 6, 15, 13, 30, 0, TimeSpan.Zero)));
        var context = new ReportContext(from, to, new Dictionary<string, IReadOnlyList<string>>(), false)
        {
            Date = ReportContext.AllDates,
            Extenders = [new AppliedExtender(extender, new OverdueOrdersSettings { OlderThanDays = days })],
        };
        string query = new OrdersSource(Options.Create(new ReportingOptions()))
            .BuildQuery(new(context, ReportQueryKind.Aggregate, [], ["Orders"], [], null, 10), new OrdersSettings { OrderStatuses = ["Pending"] })
            .ToString(true)
            .Replace("Commerce_Order o", "#Order o", StringComparison.Ordinal)
            .Replace("Commerce_OrderStatus s", "#Status s", StringComparison.Ordinal);

        await using var connection = new SqlConnection(DatabaseTheoryAttribute.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("""
            CREATE TABLE #Status (OrderStatusID int, OrderStatusName nvarchar(200) COLLATE DATABASE_DEFAULT);
            CREATE TABLE #Order (OrderID int, OrderOrderStatusID int, OrderCustomerID int, OrderCreatedWhen datetime2);
            INSERT #Status VALUES (1, @status);
            INSERT #Order VALUES (1, 1, 1, @placed);
            """, connection);
        command.Parameters.AddWithValue("@status", status);
        command.Parameters.AddWithValue("@placed", DateTime.Parse(placed, System.Globalization.CultureInfo.InvariantCulture));
        command.CommandText += query;

        Assert.Equal(counts ? 1 : 0, await command.ExecuteScalarAsync());
    }

    /// <summary>Runs one query for every measure, for every dimension and date bucket, and for the rows, and fails with the query SQL Server refused.</summary>
    /// <typeparam name="TSettings">The settings of the source.</typeparam>
    /// <param name="source">The data source.</param>
    /// <param name="settings">The settings to query with.</param>
    /// <param name="customerDataPlatform">Whether people are profiles.</param>
    private static async Task RunAll<TSettings>(SqlReportDataSource<TSettings> source, TSettings settings, bool customerDataPlatform)
        where TSettings : class, IReportSettings, new()
    {
        var description = new ReportDataSourceBuilder();
        source.Describe(new SqlReportDataSourceBuilder(description));
        var schema = description.Build([]);
        var context = new ReportContext(from, to, new Dictionary<string, IReadOnlyList<string>>(), customerDataPlatform);
        string[] measures = [.. schema.Fields.Where(field => field.Kind == ReportFieldKind.Measure).Select(field => field.Identifier)];

        var queries = new List<ReportQuery> { new(context, ReportQueryKind.Aggregate, [], measures, [], null, 10) };
        foreach (var date in schema.Dates)
        {
            queries.AddRange(Enum.GetValues<ReportGrain>().Select(grain =>
                new ReportQuery(new ReportContext(from, to, context.Filters, customerDataPlatform) { Date = date.Identifier }, ReportQueryKind.Aggregate, [new(date.Identifier, grain)], measures, [], null, 10)));
        }

        // With the hidden groupings a linked or mapped dimension adds.
        queries.AddRange(schema.Fields.Where(field => field.Kind == ReportFieldKind.Dimension).Select(field => new ReportQuery(context, ReportQueryKind.Aggregate,
            [.. new[] { field, field.Link(), field.Country() }.OfType<ReportField>().Select(group => new ReportGrouping(group.Identifier, null))],
            measures, [], new(measures[0], true), 10)));

        // The most fields a tile groups by: bars and their parts, each with the hidden grouping of its filter.
        queries.Add(new(context, ReportQueryKind.Aggregate,
            [.. schema.Fields.Where(field => field.Kind == ReportFieldKind.Dimension).OrderBy(field => field.Link() is null).Take(2)
                .SelectMany(field => new[] { field, field.Link() }).OfType<ReportField>().Select(group => new ReportGrouping(group.Identifier, null))],
            measures, [], null, 10));
        if (schema.HasRows)
        {
            var columns = await source.GetRowColumns(settings, CancellationToken.None);
            queries.Add(new(context, ReportQueryKind.Rows, [], [], [.. columns.Select(column => column.Identifier)], null, 10));

            // How many records there are behind a number.
            queries.Add(new(context, ReportQueryKind.Rows, [], [], [], null, 1) { IsForRecords = true, IsCount = true, IsForEveryone = true });
        }

        await using var connection = new SqlConnection(DatabaseTheoryAttribute.ConnectionString);
        await connection.OpenAsync();
        foreach (var query in queries)
        {
            string text = source.BuildQuery(query, settings).ToString(true);
            await using var command = new SqlCommand(text, connection);
            var refused = await Record.ExceptionAsync(() => command.ExecuteScalarAsync());
            Assert.True(refused is null, $"{refused?.Message}\n{text}");
        }
    }
}
