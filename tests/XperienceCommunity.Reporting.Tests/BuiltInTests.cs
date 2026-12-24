using CMS.Activities;
using CMS.Websites;

using Kentico.Xperience.Admin.Base.Forms;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Views;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The data sources and the dashboard that come with the library, without a database.</summary>
public class BuiltInTests
{
    // Bug: the first dashboard names a measure, view or size its data sources don't have, so a new installation starts without it.
    [Fact]
    public async Task The_first_dashboard_can_be_created_and_every_tile_needs_the_marketing_data_permission()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();

        var dashboard = FirstDashboard.Define(customerDataPlatform: false);
        var result = await scope.ServiceProvider.GetRequiredService<DashboardProvisioner>().Ensure(dashboard, CancellationToken.None);

        Assert.True(result.Created);
        var registry = scope.ServiceProvider.GetRequiredService<ReportRegistry>();
        Assert.All(dashboard.Tiles, tile => Assert.Equal(ReportingPermissions.MarketingData, registry.FindComponent(tile.ComponentIdentifier)!.Permission));
    }

    // Bug: a site counts contacts as profiles, or profiles as contacts, because a source ignores Customer Data Platform.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void People_are_read_through_their_profile_only_with_Customer_Data_Platform(bool isEnabled)
    {
        _ = KenticoForms.Provider;
        using var harness = new LoaderHarness { CustomerDataPlatform = isEnabled };
        var detector = harness.Services.GetRequiredService<CustomerDataPlatformDetector>();
        var context = new ReportContext(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 14), new Dictionary<string, IReadOnlyList<string>>(), isEnabled);
        ReportQuery Count(string measure) => new(context, ReportQueryKind.Aggregate, [], [measure], [], null, 10);

        string contacts = new ContactsSource(detector).BuildQuery(Count("NewContacts"), new ContactsSettings()).ToString(false);
        string activities = new ActivitiesSource(detector, Domains()).BuildQuery(Count("Contacts"), new ActivitiesSettings()).ToString(false);

        Assert.Equal(isEnabled, contacts.Contains("OM_ProfileReference", StringComparison.Ordinal));
        Assert.Equal(isEnabled, activities.Contains("OM_ProfileReference", StringComparison.Ordinal));
    }

    // Bugs: a line of new contacts, unique contacts or customers leaves out the days without any; a line of average order values or open rates drops to 0.
    [Theory]
    [InlineData(ContactsSource.Identifier, "NewContacts", "5|0")]
    [InlineData(ActivitiesSource.Identifier, "Contacts", "5|0")]
    [InlineData(OrdersSource.Identifier, "Customers", "5|0")]
    [InlineData(ProductsSoldSource.Identifier, "Orders", "5|0")]
    [InlineData(OrdersSource.Identifier, "AverageOrderValue", "5")]
    [InlineData(EmailsSource.Identifier, "OpenRate", "5")]
    public async Task An_empty_day_is_zero_for_built_in_distinct_counts_and_a_gap_for_averages_and_rates(string source, string measure, string expected)
    {
        using var harness = new LoaderHarness();
        var schema = harness.Services.GetRequiredService<ReportRegistry>().FindComponent(source)!.Schema!;
        var day = new DateOnly(2026, 6, 8);
        var probe = new SourceProbe();
        probe.AnswerWith([day, 5]);
        var view = new TileView { Kind = ReportViewKind.Line, Measures = [measure] };

        var result = await ReportViews.Run(new ProbeSource(probe), schema, view, null,
            new ReportContext(day, day.AddDays(1), new Dictionary<string, IReadOnlyList<string>>(), customerDataPlatform: false), CancellationToken.None);

        var points = Assert.Single(Assert.IsType<SeriesResult>(result).Series).Points;
        Assert.Equal(expected, string.Join("|", points.Select(point => point.Value)));
    }

    // Bug: chosen pages or forms are lost when the tile is stored, don't narrow the count, or empty a tile of another activity type.
    [Theory]
    [InlineData("pagevisit", true, false)]
    [InlineData("landingpage", true, false)]
    [InlineData("bizformsubmit", false, true)]
    [InlineData("emailclick", false, false)]
    [InlineData(null, false, false)]
    public void Chosen_pages_and_forms_narrow_only_the_activity_type_they_belong_to(string? activityType, bool byPage, bool byForm)
    {
        _ = KenticoForms.Provider;
        using var harness = new LoaderHarness();
        const string page = "4c3c5b1e-8a5d-4f61-9e43-1c2b3a4d5e6f";
        var chosen = new ActivitiesSettings { ActivityType = activityType, Pages = [page], Forms = ["ContactUs"] };
        Assert.True(TileSettingsJson.TryRead(TileSettingsJson.Write(chosen, typeof(ActivitiesSettings)), typeof(ActivitiesSettings), out object? stored));
        var context = new ReportContext(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 14), new Dictionary<string, IReadOnlyList<string>>(), false);

        string query = new ActivitiesSource(harness.Services.GetRequiredService<CustomerDataPlatformDetector>(), Domains())
            .BuildQuery(new(context, ReportQueryKind.Aggregate, [], ["Activities"], [], null, 10), (ActivitiesSettings)stored!)
            .ToString(true);

        Assert.Equal(byPage, query.Contains(page, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(byForm, query.Contains("ContactUs", StringComparison.Ordinal));
    }

    /// <summary>Gives the domains a site's configuration names for one channel.</summary>
    /// <param name="overrides">The main domain and its aliases; none when null.</param>
    /// <param name="french">The domains of the channel's French version; none when null.</param>
    /// <returns>The options.</returns>
    internal static IOptions<WebsiteChannelDomainOptions> Domains(string[]? overrides = null, string[]? french = null)
    {
        var options = new WebsiteChannelDomainOptions();
        if (overrides is not null)
        {
            options.DomainOverrides["Site"] = new WebsiteChannelDomains { Domains = overrides };
        }

        if (french is not null)
        {
            var languages = new WebsiteChannelLanguageDomains();
            languages.Domains["fr"] = french;
            options.LanguageDomains["Site"] = languages;
        }

        return Options.Create(options);
    }

    // Bug: visits from an alias or a language's own domain count as visits from another site, because only the configuration names it.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Domains_from_the_configuration_are_left_out_only_when_the_tile_says_so(bool leaveOut)
    {
        using var harness = new LoaderHarness();
        var context = new ReportContext(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 14), new Dictionary<string, IReadOnlyList<string>>(), false);

        string query = new ActivitiesSource(harness.Services.GetRequiredService<CustomerDataPlatformDetector>(), Domains(["alias.example:5000/site"], ["www.french.example"]))
            .BuildQuery(new(context, ReportQueryKind.Aggregate, [], ["Activities"], [], null, 10),
                new ActivitiesSettings { ActivityType = PredefinedActivityType.PAGE_VISIT, LeaveOutOwnSites = leaveOut })
            .ToString(true);

        Assert.Equal(leaveOut, query.Contains("'alias.example'", StringComparison.Ordinal));
        Assert.Equal(leaveOut, query.Contains("'french.example'", StringComparison.Ordinal));
    }

    // Bug: a tile says it follows a filter but ignores the value, so it shows the figures of every country or channel.
    [Theory]
    [InlineData(ContactsSource.Identifier, ReportingFilters.Country, ReportingFilters.State)]
    [InlineData(ActivitiesSource.Identifier, ReportingFilters.Country, ReportingFilters.State, ReportingFilters.Channel, ReportingFilters.Form)]
    [InlineData(FormSubmissionsSource.Identifier, ReportingFilters.Form)]
    [InlineData(OrdersSource.Identifier, ReportingFilters.Country)]
    [InlineData(ProductsSoldSource.Identifier, ReportingFilters.Country)]
    [InlineData(EmailsSource.Identifier, ReportingFilters.Channel)]
    public void Every_filter_a_source_declares_narrows_its_query(string source, params string[] filters)
    {
        _ = KenticoForms.Provider;
        using var harness = new LoaderHarness();
        var detector = harness.Services.GetRequiredService<CustomerDataPlatformDetector>();
        string Query(string? filter)
        {
            var values = filter is null ? [] : new Dictionary<string, IReadOnlyList<string>> { [filter] = ["731", "842"] };
            var context = new ReportContext(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 14), values, false);
            ReportQuery Count(string measure) => new(context, ReportQueryKind.Aggregate, [], [measure], [], null, 10);
            return source switch
            {
                ContactsSource.Identifier => new ContactsSource(detector).BuildQuery(Count("NewContacts"), new ContactsSettings()).ToString(true),
                OrdersSource.Identifier => new OrdersSource(Options.Create(new ReportingOptions())).BuildQuery(Count("Orders"), new OrdersSettings()).ToString(true),
                ProductsSoldSource.Identifier => new ProductsSoldSource(Options.Create(new ReportingOptions())).BuildQuery(Count("Orders"), new OrdersSettings()).ToString(true),
                EmailsSource.Identifier => new EmailsSource().BuildQuery(Count("EmailsSent"), new EmailsSettings()).ToString(true),

                // Its table list reads the database; the filter lives in its conditions alone.
                FormSubmissionsSource.Identifier => FormSubmissionsWhere(Count("Submissions")),
                _ => new ActivitiesSource(detector, Domains()).BuildQuery(Count("Activities"), new ActivitiesSettings()).ToString(true),
            };
        }

        // Without those the samples' extenders add.
        var component = harness.Registry.FindComponent(source)!;
        Assert.Equal(filters, component.Filters.Except(component.Extenders.SelectMany(extender => extender.Filters)).Select(filter => filter.Identifier));
        Assert.DoesNotContain("731", Query(null), StringComparison.Ordinal);
        Assert.All(filters, filter =>
        {
            string text = Query(filter);
            Assert.Contains("731", text, StringComparison.Ordinal);
            Assert.Contains("842", text, StringComparison.Ordinal);
        });
    }

    /// <summary>Gives the conditions the Form submissions source adds to a query.</summary>
    /// <param name="query">The query, with its filter values.</param>
    /// <returns>The conditions with their values written in.</returns>
    private static string FormSubmissionsWhere(ReportQuery query)
    {
        var source = new FormSubmissionsSource(null!, null!);
        var description = new ReportDataSourceBuilder();
        source.Describe(new SqlReportDataSourceBuilder(description));
        return source.Conditions(description.Build([])!, query, new FormSubmissionsSettings()).ToString(true);
    }

    // Bug: picking a form narrows a page visits tile to nothing, or a form submissions tile ignores the form and says nothing.
    [Theory]
    [InlineData(PredefinedActivityType.BIZFORM_SUBMIT, true)]
    [InlineData(PredefinedActivityType.PAGE_VISIT, false)]
    [InlineData(null, false)]
    public void An_activities_tile_reads_the_form_filter_only_when_it_counts_form_submissions(string? activityType, bool readsForm)
    {
        using var harness = new LoaderHarness();
        var activities = harness.Registry.FindComponent(ActivitiesSource.Identifier)!;
        string settings = TileSettingsJson.Write(new ActivitiesSettings { ActivityType = activityType }, typeof(ActivitiesSettings));

        using var scope = harness.Services.CreateScope();
        var read = scope.ServiceProvider.GetRequiredService<TileFilters>().Of(activities, settings, null).Select(filter => filter.Identifier).ToList();

        Assert.Equal(readsForm, read.Contains(ReportingFilters.Form));
        Assert.Contains(ReportingFilters.Country, read);
    }

    // Bug: a tile set to paid orders also counts failed payments, in its totals or in its rows.
    [Fact]
    public void Only_orders_with_the_chosen_statuses_count()
    {
        _ = KenticoForms.Provider;
        using var harness = new LoaderHarness();
        var chosen = new OrdersSettings { OrderStatuses = ["PaymentReceived"] };
        var context = new ReportContext(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 14), new Dictionary<string, IReadOnlyList<string>>(), false);
        ReportQuery total = new(context, ReportQueryKind.Aggregate, [], ["Orders"], [], null, 10);
        ReportQuery rows = new(context, ReportQueryKind.Rows, [], [], ["OrderNumber"], null, 10);
        var orders = new OrdersSource(Options.Create(new ReportingOptions()));

        Assert.All(
            [orders.BuildQuery(total, chosen), orders.BuildQuery(rows, chosen), new ProductsSoldSource(Options.Create(new ReportingOptions())).BuildQuery(total, chosen)],
            query => Assert.Contains("PaymentReceived", query.ToString(true), StringComparison.Ordinal));
        Assert.DoesNotContain("PaymentReceived", orders.BuildQuery(total, new OrdersSettings()).ToString(true), StringComparison.Ordinal);
    }

    // Bug: a "waiting for approval" tile also counts items that wait for nothing, in its totals or in its rows.
    [Fact]
    public void Only_content_with_the_chosen_settings_counts()
    {
        _ = KenticoForms.Provider;
        var chosen = new ContentItemsSettings { Kind = "Reusable", ContentTypes = ["Tests.Cafe"], Statuses = ["Draft"], WorkflowSteps = ["Tests.Review"] };
        var context = new ReportContext(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 14), new Dictionary<string, IReadOnlyList<string>>(), false);
        ReportQuery total = new(context, ReportQueryKind.Aggregate, [], ["Items"], [], null, 10);
        ReportQuery rows = new(context, ReportQueryKind.Rows, [], [], ["ContentItemLanguageMetadataDisplayName"], null, 10);
        var content = new ContentItemsSource(null!);

        Assert.All(
            [content.BuildQuery(total, chosen).ToString(true), content.BuildQuery(rows, chosen).ToString(true)],
            query => Assert.All(["Reusable", "Tests.Cafe", "Tests.Review"], value => Assert.Contains(value, query, StringComparison.Ordinal)));
        Assert.DoesNotContain("Reusable", content.BuildQuery(total, new ContentItemsSettings()).ToString(true), StringComparison.Ordinal);
    }

    // Bugs: an edited old item shows as new, or the tiles of content as it is now start to leave out what is older than the range.
    [Theory]
    [InlineData("Created", "ContentItemLanguageMetadataCreatedWhen", "ContentItemLanguageMetadataModifiedWhen")]
    [InlineData("Modified", "ContentItemLanguageMetadataModifiedWhen", "ContentItemLanguageMetadataCreatedWhen")]
    [InlineData(null, null, "2026")]
    public void Content_counts_in_the_range_only_by_the_date_a_tile_follows(string? date, string? read, string notRead)
    {
        var context = new ReportContext(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 14), new Dictionary<string, IReadOnlyList<string>>(), false) { Date = date };
        ReportQuery query = new(context, ReportQueryKind.Aggregate, date is null ? [] : [new(date, ReportGrain.Week)], ["Items"], [], null, 10);

        string text = new ContentItemsSource(null!).BuildQuery(query, new ContentItemsSettings()).ToString(true);

        Assert.Equal(read is not null, text.Contains("2026", StringComparison.Ordinal));
        Assert.True(read is null || text.Contains(read, StringComparison.Ordinal));
        Assert.DoesNotContain(notRead, text, StringComparison.Ordinal);
    }

    // Bug: every list of content items fails, because a table holds no more columns than its limit.
    [Fact]
    public async Task The_rows_of_content_items_fit_a_table() =>
        Assert.InRange((await new ContentItemsSource(null!).GetRowColumns(new ContentItemsSettings(), CancellationToken.None)).Count, 1, TableResult.MaxColumns);

    // Bug: a typing mistake in the currency breaks every store tile instead of stopping the site with a message.
    [Theory]
    [InlineData("EURO")]
    [InlineData("E1R")]
    [InlineData("")]
    public void The_site_does_not_start_with_a_wrong_currency(string currencyCode)
    {
        using var harness = new LoaderHarness(options => options.IncludeDigitalCommerce(currencyCode));

        var failure = Assert.Throws<ArgumentException>(() => harness.Services.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("three letters", failure.Message, StringComparison.Ordinal);
    }

    // Bug: the properties dialog offers pages for form submissions, or hides the choice for the type it belongs to.
    [Theory]
    [InlineData("pagevisit", "ActivityType", "Pages", "LeaveOutOwnSites")]
    [InlineData("landingpage", "ActivityType", "Pages", "LeaveOutOwnSites")]
    [InlineData("bizformsubmit", "ActivityType", "Forms")]
    [InlineData("emailclick", "ActivityType")]
    [InlineData(null, "ActivityType")]
    public async Task The_properties_dialog_offers_only_the_choices_of_the_activity_type(string? activityType, params string[] expected)
    {
        var items = await KenticoForms.Provider.GetFormItems(new ActivitiesSettings { ActivityType = activityType }, CancellationToken.None);

        Assert.Equal(expected, items.OnlyVisible().OfType<IFormComponent>().Select(field => field.Name));
    }
}
