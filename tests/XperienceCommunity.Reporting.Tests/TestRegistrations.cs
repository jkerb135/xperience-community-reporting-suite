using CMS.Membership;

using Kentico.Xperience.Admin.Base.UIPages;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using DancingGoat.Reporting.Docs;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.Tests;
using XperienceCommunity.Reporting.Traffic;

// The test assembly is discoverable (see the project file), so AddXperienceReporting finds these through Kentico's discovery.
[assembly: RegisterReportFilter<ChannelFilter>("Tests.Channel", "Channel")]
[assembly: RegisterReportFilter<RegionFilter>("Tests.Region", "Region")]
[assembly: RegisterReportWidget<ProbeWidget>(
    "Tests.Probe",
    "Probe",
    Permission = "Tests.Secret",
    Filters = ["Tests.Channel"],
    MinWidth = 3,
    MinHeight = 2)]
[assembly: RegisterReportWidget<ProbeWidget>("Tests.Marketing", "Marketing", Permission = ReportingPermissions.MarketingData)]
[assembly: RegisterReportWidget<ProbeWidget>("Tests.ProbeWithoutFilters", "Probe without filters", Permission = "Tests.Secret")]
[assembly: RegisterReportDataSource<ProbeSource>("Tests.Source", "Source", Permission = "Tests.Secret", Filters = ["Tests.Channel"])]
[assembly: RegisterReportDataSource<ProbeSource>("Tests.WithoutCdp", "Without Customer Data Platform", Permission = "Tests.Secret",
    Filters = ["Tests.Channel"], Availability = ReportAvailability.WithoutCustomerDataPlatform)]
[assembly: RegisterReportDataSource<ProbeSource>("Tests.WithCdp", "With Customer Data Platform", Permission = "Tests.Secret",
    Filters = ["Tests.Channel"], Availability = ReportAvailability.WithCustomerDataPlatform)]
[assembly: RegisterReportDataSource<SalesSource>("Tests.Sales", "Sales", Permission = "Tests.Secret", Filters = ["Tests.Channel"])]
[assembly: RegisterReportDataSource<ReturnsSource>("Tests.Returns", "Returns", Permission = "Tests.Returns", Filters = ["Tests.Channel"])]
[assembly: RegisterReportDataSource<ArticleSource>("Tests.Articles", "Articles", Permission = "Tests.Secret", Filters = ["Tests.Region"])]
[assembly: RegisterReportDataSource<PlacedSource>("Tests.Placed", "Placed", Permission = "Tests.Secret")]
[assembly: RegisterReportDataSource<VisitsSource>("Tests.Visits", "Visits", Permission = "Tests.Secret")]
[assembly: RegisterReportDataSource<ParticularSource>("Tests.Particular", "Particular", Permission = "Tests.Secret")]
[assembly: RegisterReportDataSourceExtender<RegionExtender>("Tests.RegionExtender", "Tests.Particular", Filters = ["Tests.Region"])]
[assembly: RegisterReportDataSourceExtender<CityLimitExtender>("Tests.CityLimit", "Tests.Particular")]
[assembly: RegisterSystemDashboard<BrokenSystemDashboard>("Tests.BrokenSystem")]
[assembly: RegisterSystemDashboard<ProbeSystemDashboard>("Tests.System")]

// The team sample is compiled into the tests with its registrations, which name this filter.
[assembly: RegisterReportFilter<RegionFilter>(MarketingTeams.TeamFilter, "Marketing team")]

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Controls what <see cref="ProbeWidget"/> returns and records what it received.</summary>
public sealed class WidgetProbe
{
    /// <summary>Gets or sets what the widget was last asked for the records with.</summary>
    public (ReportContext Context, string RecordsKey, ProbeProperties Properties)? LastRecords { get; set; }

    private int calls;

    /// <summary>Gets how many times the widget loaded.</summary>
    public int Calls => calls;

    /// <summary>Gets the context of the last load.</summary>
    public ReportContext? LastContext { get; private set; }

    /// <summary>Gets the settings of the last load.</summary>
    public ProbeProperties? LastProperties { get; private set; }

    /// <summary>Gets or sets the workspaces the widget names for its settings; none by default.</summary>
    public Func<ProbeProperties, IReadOnlyList<ReportWorkspace>> Workspaces { get; set; } = _ => [];

    /// <summary>Gets or sets what a load returns.</summary>
    public Func<CancellationToken, Task<ReportResult>> Behavior { get; set; } =
        _ => Task.FromResult<ReportResult>(new KpiResult(1, null, ReportFormat.Number));

    /// <summary>Records one load and runs <see cref="Behavior"/>.</summary>
    /// <param name="context">The load's context.</param>
    /// <param name="properties">The load's settings.</param>
    /// <param name="cancellationToken">The load's token.</param>
    /// <returns>The behavior's result.</returns>
    internal Task<ReportResult> Record(ReportContext context, ProbeProperties properties, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref calls);
        LastContext = context;
        LastProperties = properties;
        return Behavior(cancellationToken);
    }
}

/// <summary>Settings of <see cref="ProbeWidget"/>.</summary>
public sealed class ProbeProperties : IReportWidgetProperties
{
    /// <summary>Gets or sets a text setting.</summary>
    public string Name { get; set; } = "default";

    /// <summary>Gets or sets a number setting.</summary>
    public int Count { get; set; } = 7;
}

/// <summary>A widget whose behavior the test sets through <see cref="WidgetProbe"/>.</summary>
/// <param name="probe">The test's probe.</param>
[RecordsPermission(MembersApplication.IDENTIFIER)]
public sealed class ProbeWidget(WidgetProbe probe) : ReportWidget<ProbeProperties>
{
    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(ProbeProperties properties, CancellationToken cancellationToken) =>
        Task.FromResult(probe.Workspaces(properties));

    /// <inheritdoc />
    public override Task<ReportResult> Load(ReportContext context, ProbeProperties properties, CancellationToken cancellationToken) =>
        probe.Record(context, properties, cancellationToken);

    /// <inheritdoc />
    public override Task<TableResult> LoadRecords(ReportContext context, string recordsKey, ProbeProperties properties, CancellationToken cancellationToken)
    {
        probe.LastRecords = (context, recordsKey, properties);
        return Task.FromResult(new TableResult([new("Name", ReportFormat.Text)], [["Ann"]]));
    }
}

/// <summary>A widget that can't be created, for registration tests.</summary>
public abstract class AbstractWidget : ReportWidget
{
}

/// <summary>Controls what <see cref="ProbeSource"/> answers and records the queries it received.</summary>
public sealed class SourceProbe
{
    private readonly List<ReportQuery> queries = [];

    /// <summary>Gets the queries received, in order.</summary>
    public IReadOnlyList<ReportQuery> Queries
    {
        get
        {
            lock (queries)
            {
                return [.. queries];
            }
        }
    }

    /// <summary>Gets or sets the settings <see cref="CityLimitExtender"/> received last.</summary>
    public CityLimitSettings? LastCityLimit { get; set; }

    /// <summary>Gets or sets the workspaces the source names; none by default.</summary>
    public IReadOnlyList<ReportWorkspace> Workspaces { get; set; } = [];

    /// <summary>Gets or sets the answer to a query; by default no rows with the requested columns.</summary>
    public Func<ReportQuery, ReportRows> Behavior { get; set; } = query => new ReportRows(query.ResultColumns, []);

    /// <summary>Makes the source answer from a fixed table, as a database would: sorted as asked and cut at the query's limit.</summary>
    /// <param name="rows">The full answer, one value per result column.</param>
    public void AnswerWith(params object?[][] rows) => Behavior = query =>
    {
        int index = query.Sort is { } sort ? query.ResultColumns.ToList().FindIndex(column => column == sort.Identifier) : -1;
        object?[][] sorted = index < 0 ? rows : query.Sort!.Descending
            ? [.. rows.OrderByDescending(row => Convert.ToDecimal(row[index], System.Globalization.CultureInfo.InvariantCulture))]
            : rows.OrderBy(row => row[index]).ToArray();
        return new ReportRows(query.ResultColumns, [.. sorted.Take(query.Limit)]);
    };

    /// <summary>Records one query and runs <see cref="Behavior"/>.</summary>
    /// <param name="query">The query.</param>
    /// <returns>The behavior's answer.</returns>
    internal Task<ReportRows> Record(ReportQuery query)
    {
        lock (queries)
        {
            queries.Add(query);
        }

        return Task.FromResult(Behavior(query));
    }
}

/// <summary>
/// A data source of contacts by day, country and channel, with an additive count and a non-additive distinct count, whose answers the test
/// sets through <see cref="SourceProbe"/>. Its channel stands for the Tests.Channel filter, so a channel grouping also asks for the filter value;
/// its country can be shown on a map, so a Map view also asks for the country code. Fewer unique emails count as better, and a tile without data has a hint.
/// </summary>
/// <param name="probe">The test's probe.</param>
[RecordsPermission(MembersApplication.IDENTIFIER)]
public sealed class ProbeSource(SourceProbe probe) : ReportDataSource
{
    /// <inheritdoc />
    public override void Describe(ReportDataSourceBuilder source)
    {
        source.TimeDimension("Day", "Day")
            .Dimension("Country", "Country");
        source.MapLastDimension("CountryCode");
        source.Dimension("Channel", "Channel");
        source.LinkLastDimension("Tests.Channel", "ChannelCodeName");
        source.Measure("Count", "Contacts", ReportFormat.Number)
            .Measure("Unique", "Unique emails", ReportFormat.Number, additive: false);
        source.PreferLowerLastMeasure();
        source.EmptyHint = "Contacts show once they agree.";
        source.Measure("Amount", "Amount", ReportFormat.SiteCurrency)
            .AdditionalDate("Changed", "Last change")
            .Rows()
            .AppliesSelection();
    }

    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>([new("Email", "Email", ReportFormat.Text), new("Score", "Score", ReportFormat.Number)]);

    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(CancellationToken cancellationToken) => Task.FromResult(probe.Workspaces);

    /// <inheritdoc />
    public override Task<ReportRows> Query(ReportQuery query, CancellationToken cancellationToken) => probe.Record(query);
}

/// <summary>One row of <see cref="SalesSource"/>.</summary>
/// <param name="At">When it was sold; null when unknown.</param>
/// <param name="Product">The product, or null.</param>
/// <param name="Amount">The amount, or null.</param>
/// <param name="Buyer">The buyer's name.</param>
/// <param name="Channel">The channel's code name, or null.</param>
/// <param name="Country">The country's two-letter code, or null.</param>
/// <param name="Shipped">When it was shipped; null when it wasn't.</param>
public sealed record Sale(DateTime? At, string? Product, decimal? Amount = null, string Buyer = "", string? Channel = null, string? Country = null, DateTime? Shipped = null);

/// <summary>Holds the rows <see cref="SalesSource"/> loads and counts its loads.</summary>
public sealed class SalesProbe
{
    private int loads;

    /// <summary>Gets how many times the sources loaded rows.</summary>
    public int Loads => loads;

    /// <summary>Gets or sets every row the source returns, whatever the range and filters.</summary>
    public IReadOnlyList<Sale> Sales { get; set; } = [];

    /// <summary>Gets or sets every row <see cref="ReturnsSource"/> returns.</summary>
    public IReadOnlyList<Sale> Returns { get; set; } = [];

    /// <summary>Gets or sets whether the sources never answer.</summary>
    public bool Hangs { get; set; }

    /// <summary>Records one load.</summary>
    /// <param name="rows">What the source returns.</param>
    /// <returns>The rows.</returns>
    internal Task<IEnumerable<Sale>> Record(IReadOnlyList<Sale> rows)
    {
        Interlocked.Increment(ref loads);
        return Hangs ? new TaskCompletionSource<IEnumerable<Sale>>().Task : Task.FromResult<IEnumerable<Sale>>(rows);
    }
}

/// <summary>A row source with every kind of field, whose rows the test sets through <see cref="SalesProbe"/>.</summary>
/// <param name="probe">The test's probe.</param>
[RecordsPermission(MembersApplication.IDENTIFIER)]
[RecordsPermission(UsersApplication.IDENTIFIER, Permission = SystemPermissions.UPDATE)]
public sealed class SalesSource(SalesProbe probe) : RowReportDataSource<Sale, NoSettings>
{
    /// <inheritdoc />
    public override void Describe(RowReportDataSourceBuilder<Sale> source) => source
        .TimeDimension("At", "Sold", sale => sale.At)
        .AdditionalDate("Shipped", "Shipped", sale => sale.Shipped)
        .Dimension("Product", "Product", sale => sale.Product)
        .Dimension("Channel", "Channel", sale => sale.Channel == "web" ? "Website" : sale.Channel).LinksTo("Tests.Channel", sale => sale.Channel)
        .Dimension("Country", "Country", sale => sale.Country == "DE" ? "Germany" : sale.Country).OnMap(sale => sale.Country)
        .OffersFilter("Tests.Country", sale => sale.Country, "Sale country")
        .FilterBy("Tests.Channel", sale => sale.Channel)
        .Count("Sales", "Sales")
        .CountDistinct("Buyers", "Buyers", sale => sale.Buyer)
        .Sum("Revenue", "Revenue", sale => sale.Amount, ReportFormat.Number)
        .Average("Average", "Average sale", sale => sale.Amount, ReportFormat.Number)
        .Measure("PerBuyer", "Sales per buyer", sales => sales.Count == 0 ? null : (decimal)sales.Count / sales.Select(sale => sale.Buyer).Distinct().Count(), ReportFormat.Number, additive: false)
        .Column("Buyer", "Buyer", sale => sale.Buyer)
        .Column("Amount", "Amount", sale => sale.Amount, ReportFormat.Number);

    /// <inheritdoc />
    public override Task<IEnumerable<Sale>> Load(ReportContext context, NoSettings settings, CancellationToken cancellationToken) => probe.Record(probe.Sales);
}

/// <summary>
/// A second row source, which shares the country filter with <see cref="SalesSource"/>. The filter its products offer has the name of its country but an
/// identifier of its own.
/// </summary>
/// <param name="probe">The test's probe.</param>
public sealed class ReturnsSource(SalesProbe probe) : RowReportDataSource<Sale, NoSettings>
{
    /// <inheritdoc />
    public override void Describe(RowReportDataSourceBuilder<Sale> source) => source
        .Dimension("Country", "Country", sale => sale.Country).OffersFilter("tests.country", sale => sale.Country)
        .Dimension("Product", "Product", sale => sale.Product).OffersFilter("Tests.Product", sale => sale.Product, "Sale country")
        .FilterBy("Tests.Channel", sale => sale.Channel)
        .Count("Returns", "Returns");

    /// <inheritdoc />
    public override Task<IEnumerable<Sale>> Load(ReportContext context, NoSettings settings, CancellationToken cancellationToken) => probe.Record(probe.Returns);
}

/// <summary>A source the test traffic rule applies to: with a rule, whatever it says, the last of the sales is test traffic.</summary>
/// <param name="probe">The test's probe.</param>
[RecordsPermission(MembersApplication.IDENTIFIER)]
public sealed class VisitsSource(SalesProbe probe) : RowReportDataSource<Sale, NoSettings>, ILeavesOutTestTraffic
{
    /// <inheritdoc />
    public override void Describe(RowReportDataSourceBuilder<Sale> source) => source
        .TimeDimension("At", "At", sale => sale.At)
        .Count("Visits", "Visits")
        .Column("Buyer", "Buyer", sale => sale.Buyer);

    /// <inheritdoc />
    public override Task<IEnumerable<Sale>> Load(ReportContext context, NoSettings settings, CancellationToken cancellationToken) =>
        probe.Record(context.TestTraffic is null ? probe.Sales : [.. probe.Sales.SkipLast(1)]);

    /// <inheritdoc />
    void ILeavesOutTestTraffic.ExceptOwnSites(CMS.DataEngine.WhereCondition condition, string field) => throw new NotSupportedException();
}

/// <summary>One row of <see cref="PlacedSource"/>.</summary>
/// <param name="Name">The name.</param>
/// <param name="WorkspaceId">The Forms workspace it belongs to, or null.</param>
/// <param name="ChannelId">The channel it belongs to, or null.</param>
public sealed record Placed(string Name, int? WorkspaceId = null, int? ChannelId = null);

/// <summary>Holds the rows and the workspaces and channels of <see cref="PlacedSource"/>.</summary>
public sealed class PlacedProbe
{
    /// <summary>Gets or sets every row the source returns.</summary>
    public IReadOnlyList<Placed> Rows { get; set; } = [];

    /// <summary>Gets or sets the workspaces and channels it says it reads.</summary>
    public IReadOnlyList<ReportWorkspace> Workspaces { get; set; } = [];
}

/// <summary>A row source whose rows belong to a workspace or a channel.</summary>
/// <param name="probe">The test's probe.</param>
[RecordsPermission]
public sealed class PlacedSource(PlacedProbe probe) : RowReportDataSource<Placed, NoSettings>
{
    /// <inheritdoc />
    public override void Describe(RowReportDataSourceBuilder<Placed> source) => source
        .Count("Items", "Items")
        .InWorkspace(typeof(FormsApplication), item => item.WorkspaceId)
        .InChannel(item => item.ChannelId)
        .Column("Name", "Name", item => item.Name);

    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(NoSettings settings, CancellationToken cancellationToken) => Task.FromResult(probe.Workspaces);

    /// <inheritdoc />
    public override Task<IEnumerable<Placed>> Load(ReportContext context, NoSettings settings, CancellationToken cancellationToken) => Task.FromResult<IEnumerable<Placed>>(probe.Rows);
}

/// <summary>One row of <see cref="ArticleSource"/>.</summary>
/// <param name="Id">The article's ID; IDs 1 and 2 share the label "News".</param>
/// <param name="Author">The author's name.</param>
/// <param name="Regions">The regions it is tagged with.</param>
public sealed record Article(int Id, string Author, params string[] Regions);

/// <summary>Holds the rows <see cref="ArticleSource"/> loads.</summary>
public sealed class ArticleProbe
{
    /// <summary>Gets or sets every row the source returns.</summary>
    public IReadOnlyList<Article> Articles { get; set; } = [];
}

/// <summary>Settings of <see cref="ArticleSource"/>.</summary>
public sealed class ArticleSettings : IReportSettings
{
    /// <summary>Gets or sets whether the Rows view shows only the author.</summary>
    public bool OnlyAuthors { get; set; }
}

/// <summary>A row source that uses the extension points: labels, its own filter rule, its own row limit, and columns that depend on the settings.</summary>
/// <param name="probe">The test's probe.</param>
[RecordsPermission(MembersApplication.IDENTIFIER)]
public sealed class ArticleSource(ArticleProbe probe) : RowReportDataSource<Article, ArticleSettings>
{
    /// <summary>Gets a limit far below the default.</summary>
    public override int MaxRows => 3;

    /// <inheritdoc />
    public override void Describe(RowReportDataSourceBuilder<Article> source) => source
        .Dimension("Article", "Article", article => article.Id, ReportDimensionType.Number, id => id is 1 or 2 ? "News" : $"Article {id}")
        .FilterBy("Tests.Region", (article, regions) => article.Regions.Any(regions.Contains))
        .Count("Articles", "Articles")
        .Column("Id", "ID", article => article.Id, ReportFormat.Number)
        .Column("Author", "Author", article => article.Author);

    /// <inheritdoc />
    public override async Task<IReadOnlyList<ReportColumn>> GetRowColumns(ArticleSettings settings, CancellationToken cancellationToken) =>
        [.. (await base.GetRowColumns(settings, cancellationToken)).Where(column => !settings.OnlyAuthors || column.Identifier == "Author")];

    /// <inheritdoc />
    public override Task<IEnumerable<Article>> Load(ReportContext context, ArticleSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IEnumerable<Article>>(probe.Articles);
}

/// <summary>Holds the channels each person is limited to, and channels a test adds to the filter.</summary>
public sealed class LimitProbe
{
    /// <summary>Gets or sets what gives the allowed channels of a user ID; null for no limit.</summary>
    public Func<int, IReadOnlyList<string>?> Channels { get; set; } = _ => null;

    /// <summary>Gets or sets channels everyone is offered besides the fixed ones.</summary>
    public IReadOnlyList<string> MoreOptions { get; set; } = [];

    /// <summary>Gets the workspaces that channels belong to; none by default.</summary>
    public Dictionary<string, ReportWorkspace> Workspaces { get; } = [];
}

/// <summary>A filter with fixed channel options, plus "team" for a person who can view workspace <see cref="TeamWorkspace"/>.</summary>
/// <param name="limits">The test's limits.</param>
public class ChannelFilter(LimitProbe limits) : ReportFilter
{
    /// <summary>The workspace whose viewers get the "team" option.</summary>
    public const int TeamWorkspace = 9;

    /// <inheritdoc />
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        [new("web", "Website"), new("shop", "Shop"), new("secret-channel", "Secret"),
            .. limits.MoreOptions.Select(channel => new ReportFilterOption(channel, channel)),
            .. await context.CanView(new ReportWorkspace(typeof(ChannelFilter), TeamWorkspace)) ? [new ReportFilterOption("team", "Team")] : Array.Empty<ReportFilterOption>()];

    /// <inheritdoc />
    public override Task<IReadOnlyList<string>?> GetAllowedValues(ReportFilterContext context, CancellationToken cancellationToken) =>
        Task.FromResult(limits.Channels(context.UserId));

    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(IReadOnlyList<string> values, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportWorkspace>>([.. values.Where(limits.Workspaces.ContainsKey).Select(value => limits.Workspaces[value])]);
}

/// <summary>A site's own version of <see cref="ChannelFilter"/>.</summary>
/// <param name="limits">The test's limits.</param>
public sealed class DerivedChannelFilter(LimitProbe limits) : ChannelFilter(limits)
{
}

/// <summary>A filter with fixed region options.</summary>
public sealed class RegionFilter : ReportFilter
{
    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportFilterOption>>([new("eu", "Europe"), new("us", "United States")]);
}

/// <summary>A filter that can't be created, for registration tests.</summary>
public abstract class AbstractFilter : ReportFilter
{
}
