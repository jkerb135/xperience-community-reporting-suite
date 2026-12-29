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

    // Bugs: orders without a status can't be found, or are counted with a status they don't have; or a chosen status is lost beside "(none)".
    [DatabaseTheory]
    [InlineData("Pending", 1)]
    [InlineData("", 2)]
    [InlineData("|Pending", 3)]
    [InlineData("Pending|Paid", 2)]
    public async Task An_offered_filter_finds_its_values_and_rows_without_one(string values, int expected)
    {
        var context = new ReportContext(from, to, new Dictionary<string, IReadOnlyList<string>> { [ReportingFilters.OrderStatus] = values.Split('|') }, false);
        string query = new OrdersSource(Options.Create(new ReportingOptions()))
            .BuildQuery(new(context, ReportQueryKind.Aggregate, [], ["Orders"], [], null, 10), new OrdersSettings())
            .ToString(true)
            .Replace("Commerce_Order o", "#Order o", StringComparison.Ordinal)
            .Replace("Commerce_OrderStatus s", "#Status s", StringComparison.Ordinal);

        await using var connection = new SqlConnection(DatabaseTheoryAttribute.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand($"""
            CREATE TABLE #Status (OrderStatusID int, OrderStatusName nvarchar(200) COLLATE DATABASE_DEFAULT);
            CREATE TABLE #Order (OrderID int, OrderOrderStatusID int, OrderCustomerID int, OrderCreatedWhen datetime2);
            INSERT #Status VALUES (1, 'Pending'), (2, 'Paid'), (3, '');
            INSERT #Order VALUES (1, 1, 1, '20260602'), (2, 2, 1, '20260602'), (3, 3, 1, '20260602'), (4, NULL, 1, '20260602');
            {query}
            """, connection);

        Assert.Equal(expected, await command.ExecuteScalarAsync());
    }

    // Bugs: a contact of another state, or without one, shows as the team's or is missing from the list, the sort by an extender's column fails, or a
    // team's view shows other people.
    [DatabaseTheory]
    [InlineData(null, null, "email", "none:Other|ohio:USA - PA, OH, VA|pa:USA - PA, OH, VA|texas:Other")]
    [InlineData(null, null, "team", "none:Other|texas:Other|ohio:USA - PA, OH, VA|pa:USA - PA, OH, VA")]
    [InlineData(ReportingFilters.State, "Pennsylvania|Ohio|Virginia", "email", "ohio:USA - PA, OH, VA|pa:USA - PA, OH, VA")]
    [InlineData(MarketingTeams.TeamFilter, "USA - PA, OH, VA", "email", "ohio:USA - PA, OH, VA|pa:USA - PA, OH, VA")]
    [InlineData(MarketingTeams.TeamFilter, "Other", "email", "none:Other|texas:Other")]
    public async Task The_team_sample_lists_each_contact_with_its_team(string? filter, string? values, string sortBy, string expected)
    {
        using var harness = new LoaderHarness();
        var context = new ReportContext(from, to, filter is null ? new Dictionary<string, IReadOnlyList<string>>() : new() { [filter] = values!.Split('|') }, false)
        {
            Extenders = [new AppliedExtender(new ContactTeamExtender())],
        };
        string query = new ContactsSource(harness.Services.GetRequiredService<CustomerDataPlatformDetector>())
            .BuildQuery(new(context, ReportQueryKind.Rows, [], [], ["ContactEmail", "DancingGoatTeam"],
                new(sortBy == "email" ? "ContactEmail" : "DancingGoatTeam", false), 10), new ContactsSettings())
            .ToString(true)
            .Replace("OM_Contact c", "#Contact c", StringComparison.Ordinal);

        await using var connection = new SqlConnection(DatabaseTheoryAttribute.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand($"""
            SELECT TOP 0 * INTO #Contact FROM OM_Contact UNION ALL SELECT TOP 0 * FROM OM_Contact;
            INSERT #Contact (ContactID, ContactGUID, ContactLastModified, ContactCreated, ContactEmail, ContactStateID)
            SELECT 1, NEWID(), GETDATE(), '20260602', person.Email, (SELECT StateID FROM CMS_State WHERE StateName = person.State)
            FROM (VALUES (N'pa', N'Pennsylvania'), (N'ohio', N'Ohio'), (N'texas', N'Texas'), (N'none', NULL)) person (Email, State);
            {query}
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            rows.Add($"{reader.GetString(0)}:{reader.GetString(1)}");
        }

        // SQL Server gives rows of one team in any order.
        Assert.Equal(sortBy == "team" ? expected.Split('|').Select(row => row.Split(':')[1]) : expected.Split('|'),
            sortBy == "team" ? rows.Select(row => row.Split(':')[1]) : rows);
    }

    // Bugs: a view locked to a country or channel shows another one after a deployment, because its ID differs there; or selecting a country or
    // channel in a chart filters the other tiles by a value they don't know.
    [DatabaseTheory]
    [InlineData(ContactsSource.Identifier, "NewContacts", "Country", "Germany")]
    [InlineData(ActivitiesSource.Identifier, "Activities", null, "Germany")]
    [InlineData(ActivitiesSource.Identifier, "Activities", "Channel", "Blog")]
    [InlineData(OrdersSource.Identifier, "Orders", "Country", "Germany")]
    [InlineData(ProductsSoldSource.Identifier, "Orders", "Country", "Germany")]
    [InlineData(EmailsSource.Identifier, "EmailsSent", "Channel", "Blog")]
    public async Task A_country_or_channel_is_the_same_choice_in_databases_with_other_IDs(string source, string measure, string? dimension, string value)
    {
        using var harness = new LoaderHarness();
        var detector = harness.Services.GetRequiredService<CustomerDataPlatformDetector>();
        string filter = value == "Blog" ? ReportingFilters.Channel : ReportingFilters.Country;

        // The two rows of Germany or Blog have ID 1 in one database and 2 in the other, where the single row of USA or Shop has 1.
        foreach (int id in (int[])[1, 2])
        {
            Assert.Equal(2, Convert.ToInt32(Assert.Single(await Ask(id, [], new() { [filter] = [value] }))[0], System.Globalization.CultureInfo.InvariantCulture));

            if (dimension is not null)
            {
                var field = harness.Registry.FindComponent(source)!.Schema!.Find(dimension)!;
                var rows = await Ask(id, [new(field.Identifier, null), new(field.Link()!.Identifier, null)], []);
                Assert.Equal(value, Assert.Single(rows, row => (string)row[0] == $"{value} name")[1]);
            }
        }

        async Task<List<object[]>> Ask(int id, IReadOnlyList<ReportGrouping> groups, Dictionary<string, IReadOnlyList<string>> filters)
        {
            var query = new ReportQuery(new ReportContext(from, to, filters, false), ReportQueryKind.Aggregate, groups, [measure], [], null, 10);
            string text = (source switch
            {
                ContactsSource.Identifier => new ContactsSource(detector).BuildQuery(query, new ContactsSettings()),
                ActivitiesSource.Identifier => new ActivitiesSource(detector, Options.Create(new WebsiteChannelDomainOptions())).BuildQuery(query, new ActivitiesSettings()),
                OrdersSource.Identifier => new OrdersSource(Options.Create(new ReportingOptions())).BuildQuery(query, new OrdersSettings()),
                ProductsSoldSource.Identifier => new ProductsSoldSource(Options.Create(new ReportingOptions())).BuildQuery(query, new OrdersSettings()),
                _ => new EmailsSource().BuildQuery(query, new EmailsSettings()),
            }).ToString(true);
            foreach (string table in (string[])["CMS_Country", "CMS_Channel", "OM_Contact", "OM_Activity", "Commerce_Order", "Commerce_OrderAddress", "Commerce_OrderItem",
                "EmailLibrary_EmailStatisticsHits", "EmailLibrary_EmailConfiguration", "EmailLibrary_EmailChannel"])
            {
                text = System.Text.RegularExpressions.Regex.Replace(text, $@"\b{table}\b", $"#{table}");
            }

            await using var connection = new SqlConnection(DatabaseTheoryAttribute.ConnectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand($"""
                CREATE TABLE #CMS_Country (CountryID int, CountryName nvarchar(200) COLLATE DATABASE_DEFAULT, CountryDisplayName nvarchar(200) COLLATE DATABASE_DEFAULT, CountryTwoLetterCode nvarchar(2) COLLATE DATABASE_DEFAULT);
                INSERT #CMS_Country VALUES ({id}, 'Germany', 'Germany name', 'DE'), ({3 - id}, 'USA', 'USA name', 'US');
                CREATE TABLE #CMS_Channel (ChannelID int, ChannelName nvarchar(200) COLLATE DATABASE_DEFAULT, ChannelDisplayName nvarchar(200) COLLATE DATABASE_DEFAULT);
                INSERT #CMS_Channel VALUES ({id}, 'Blog', 'Blog name'), ({3 - id}, 'Shop', 'Shop name');
                CREATE TABLE #Row (ID int, PlaceID int);
                INSERT #Row VALUES (1, {id}), (2, {id}), (3, {3 - id});
                SELECT TOP 0 * INTO #OM_Contact FROM OM_Contact UNION ALL SELECT TOP 0 * FROM OM_Contact;
                INSERT #OM_Contact (ContactID, ContactGUID, ContactLastModified, ContactCreated, ContactCountryID) SELECT ID, NEWID(), GETDATE(), '20260602', PlaceID FROM #Row;
                SELECT TOP 0 * INTO #OM_Activity FROM OM_Activity UNION ALL SELECT TOP 0 * FROM OM_Activity;
                INSERT #OM_Activity (ActivityID, ActivityContactID, ActivityCreated, ActivityType, ActivityChannelID) SELECT ID, ID, '20260602', 'pagevisit', PlaceID FROM #Row;
                CREATE TABLE #Commerce_Order (OrderID int, OrderOrderStatusID int, OrderCustomerID int, OrderCreatedWhen datetime2);
                INSERT #Commerce_Order SELECT ID, NULL, NULL, '20260602' FROM #Row;
                CREATE TABLE #Commerce_OrderAddress (OrderAddressID int, OrderAddressOrderID int, OrderAddressType nvarchar(50) COLLATE DATABASE_DEFAULT, OrderAddressCountryID int);
                INSERT #Commerce_OrderAddress SELECT ID, ID, 'billing', PlaceID FROM #Row;
                CREATE TABLE #Commerce_OrderItem (OrderItemID int, OrderItemOrderID int, OrderItemSKU nvarchar(50) COLLATE DATABASE_DEFAULT, OrderItemName nvarchar(50) COLLATE DATABASE_DEFAULT);
                INSERT #Commerce_OrderItem SELECT ID, ID, 'A', 'Coffee' FROM #Row;
                CREATE TABLE #EmailLibrary_EmailStatisticsHits (EmailStatisticsHitsEmailConfigurationID int, EmailStatisticsHitsMailoutGUID uniqueidentifier, EmailStatisticsHitsType int, EmailStatisticsHitsTime datetime2);
                INSERT #EmailLibrary_EmailStatisticsHits SELECT ID, NEWID(), 0, '20260602' FROM #Row;
                CREATE TABLE #EmailLibrary_EmailConfiguration (EmailConfigurationID int, EmailConfigurationName nvarchar(50) COLLATE DATABASE_DEFAULT, EmailConfigurationPurpose nvarchar(50) COLLATE DATABASE_DEFAULT, EmailConfigurationEmailChannelID int, EmailConfigurationContentItemID int);
                INSERT #EmailLibrary_EmailConfiguration SELECT ID, 'Email', 'Regular', PlaceID, 0 FROM #Row;
                CREATE TABLE #EmailLibrary_EmailChannel (EmailChannelID int, EmailChannelChannelID int, EmailChannelPrimaryContentLanguageID int);
                INSERT #EmailLibrary_EmailChannel VALUES (1, 1, 1), (2, 2, 1);
                {text}
                """, connection);
            await using var reader = await command.ExecuteReaderAsync();
            var rows = new List<object[]>();
            while (await reader.ReadAsync())
            {
                object[] row = new object[reader.FieldCount];
                reader.GetValues(row);
                rows.Add(row);
            }

            return rows;
        }
    }

    // Bugs: a contact without an email address counts as known; with Customer Data Platform an email address alone does; or a status chosen on a
    // dashboard shows other people in the contacts than in the activities. Each contact lives in a state of its own, which tells who was counted.
    [DatabaseTheory]
    [InlineData(ContactsSource.Identifier, false, "identified", "Ohio|Virginia")]
    [InlineData(ActivitiesSource.Identifier, false, "identified", "Ohio|Virginia")]
    [InlineData(ContactsSource.Identifier, false, "anonymous", "Pennsylvania|Texas")]
    [InlineData(ActivitiesSource.Identifier, false, "anonymous", "Pennsylvania|Texas")]
    [InlineData(ContactsSource.Identifier, true, "verified", "Texas|Virginia")]
    [InlineData(ActivitiesSource.Identifier, true, "verified", "Texas|Virginia")]
    [InlineData(ContactsSource.Identifier, true, "anonymous", "Ohio|Pennsylvania")]
    [InlineData(ActivitiesSource.Identifier, true, "anonymous", "Ohio|Pennsylvania")]
    public async Task A_contact_status_shows_the_same_people_in_contacts_and_activities(string source, bool customerDataPlatform, string status, string expected)
    {
        using var harness = new LoaderHarness { CustomerDataPlatform = customerDataPlatform };
        var detector = harness.Services.GetRequiredService<CustomerDataPlatformDetector>();
        var context = new ReportContext(from, to, new Dictionary<string, IReadOnlyList<string>> { [ReportingFilters.ContactStatus] = [status] }, customerDataPlatform);
        string measure = source == ContactsSource.Identifier ? "NewContacts" : "Contacts";
        var query = new ReportQuery(context, ReportQueryKind.Aggregate, [new("State", null)], [measure], [], null, 10);
        string text = (source == ContactsSource.Identifier
            ? new ContactsSource(detector).BuildQuery(query, new ContactsSettings())
            : new ActivitiesSource(detector, Options.Create(new WebsiteChannelDomainOptions())).BuildQuery(query, new ActivitiesSettings())).ToString(true);
        foreach (string table in (string[])["OM_Contact", "OM_Activity", "OM_Profile", "OM_ProfileReference"])
        {
            text = System.Text.RegularExpressions.Regex.Replace(text, $@"\b{table}\b", $"#{table}");
        }

        await using var connection = new SqlConnection(DatabaseTheoryAttribute.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand($"""
            CREATE TABLE #Person (ID int, State nvarchar(200) COLLATE DATABASE_DEFAULT, Email nvarchar(200) COLLATE DATABASE_DEFAULT, IsVerified bit);
            INSERT #Person VALUES (1, 'Ohio', 'ohio@example.com', 0), (2, 'Virginia', 'virginia@example.com', 1), (3, 'Texas', '', 1), (4, 'Pennsylvania', NULL, 0);
            SELECT TOP 0 * INTO #OM_Contact FROM OM_Contact UNION ALL SELECT TOP 0 * FROM OM_Contact;
            INSERT #OM_Contact (ContactID, ContactGUID, ContactLastModified, ContactCreated, ContactEmail, ContactStateID)
            SELECT ID, NEWID(), GETDATE(), '20260602', Email, (SELECT StateID FROM CMS_State WHERE StateName = State) FROM #Person;
            SELECT TOP 0 * INTO #OM_Activity FROM OM_Activity UNION ALL SELECT TOP 0 * FROM OM_Activity;
            INSERT #OM_Activity (ActivityID, ActivityContactID, ActivityCreated, ActivityType) SELECT ID, ID, '20260602', 'pagevisit' FROM #Person;
            CREATE TABLE #OM_Profile (ProfileID int, ProfileIsVerified bit);
            INSERT #OM_Profile SELECT ID + 10, IsVerified FROM #Person;
            CREATE TABLE #OM_ProfileReference (ProfileReferenceProfileID int, ProfileReferenceContactID int);
            INSERT #OM_ProfileReference SELECT ID + 10, ID FROM #Person;
            {text}
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var states = new List<string>();
        while (await reader.ReadAsync())
        {
            Assert.Equal(1, reader.GetInt32(1));
            states.Add(reader.GetString(0));
        }

        Assert.Equal(expected.Split('|'), states.Order(StringComparer.Ordinal));
    }

    // Bug: a table the team sample joins makes a field, filter or column of the data source ambiguous, so tiles or records that worked before fail.
    [DatabaseTheory]
    [InlineData(ActivitiesSource.Identifier, false)]
    [InlineData(ActivitiesSource.Identifier, true)]
    [InlineData(ContactsSource.Identifier, false)]
    [InlineData(ContactsSource.Identifier, true)]
    public async Task SQL_Server_accepts_the_team_sample_with_every_field(string source, bool customerDataPlatform)
    {
        using var harness = new LoaderHarness { CustomerDataPlatform = customerDataPlatform };
        var detector = harness.Services.GetRequiredService<CustomerDataPlatformDetector>();
        await (source == ActivitiesSource.Identifier
            ? RunAll(new ActivitiesSource(detector, Options.Create(new WebsiteChannelDomainOptions())), new ActivitiesSettings(), customerDataPlatform, new ActivityTeamExtender())
            : RunAll(new ContactsSource(detector), new ContactsSettings(), customerDataPlatform, new ContactTeamExtender()));
    }

    /// <summary>Runs one query for every measure, for every dimension and date bucket, and for the rows, and fails with the query SQL Server refused.</summary>
    /// <typeparam name="TSettings">The settings of the source.</typeparam>
    /// <param name="source">The data source.</param>
    /// <param name="settings">The settings to query with.</param>
    /// <param name="customerDataPlatform">Whether people are profiles.</param>
    /// <param name="extender">An extender of the source; null for none.</param>
    private static async Task RunAll<TSettings>(SqlReportDataSource<TSettings> source, TSettings settings, bool customerDataPlatform, SqlReportDataSourceExtender? extender = null)
        where TSettings : class, IReportSettings, new()
    {
        var description = new ReportDataSourceBuilder();
        source.Describe(new SqlReportDataSourceBuilder(description));
        if (extender is not null)
        {
            description.Sql!.Extend(extender);
        }

        IReadOnlyList<AppliedExtender> extenders = extender is null ? [] : [new(extender)];
        var schema = description.Build([]);
        var context = new ReportContext(from, to, new Dictionary<string, IReadOnlyList<string>>(), customerDataPlatform) { Extenders = extenders };
        string[] measures = [.. schema.Fields.Where(field => field.Kind == ReportFieldKind.Measure).Select(field => field.Identifier)];

        var queries = new List<ReportQuery> { new(context, ReportQueryKind.Aggregate, [], measures, [], null, 10) };
        foreach (var date in schema.Dates)
        {
            queries.AddRange(Enum.GetValues<ReportGrain>().Select(grain =>
                new ReportQuery(new ReportContext(from, to, context.Filters, customerDataPlatform) { Date = date.Identifier, Extenders = extenders }, ReportQueryKind.Aggregate, [new(date.Identifier, grain)], measures, [], null, 10)));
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
        // Every filter a dimension offers, by one value, by several, and by "no value" alone and with others.
        queries.AddRange(schema.Fields.Where(field => field.OfferedAs is not null).SelectMany(field => new string[][] { ["1"], ["1", "0"], [""], ["", "1"], ["", "1", "0"] }
            .Select(values => new ReportQuery(new ReportContext(from, to, new Dictionary<string, IReadOnlyList<string>> { [field.Filter!] = values }, customerDataPlatform) { Extenders = extenders },
                ReportQueryKind.Aggregate, [], measures, [], null, 10))));
        if (schema.HasRecords)
        {
            var columns = await schema.ReadRowColumns(source, settings, CancellationToken.None);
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
