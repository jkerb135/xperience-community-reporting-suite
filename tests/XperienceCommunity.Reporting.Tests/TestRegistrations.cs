using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.Tests;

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

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Controls what <see cref="ProbeWidget"/> returns and records what it received.</summary>
public sealed class WidgetProbe
{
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
public sealed class ProbeWidget(WidgetProbe probe) : ReportWidget<ProbeProperties>
{
    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(ProbeProperties properties, CancellationToken cancellationToken) =>
        Task.FromResult(probe.Workspaces(properties));

    /// <inheritdoc />
    public override Task<ReportResult> Load(ReportContext context, ProbeProperties properties, CancellationToken cancellationToken) =>
        probe.Record(context, properties, cancellationToken);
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
/// its country can be shown on a map, so a Map view also asks for the country code.
/// </summary>
/// <param name="probe">The test's probe.</param>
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
            .Measure("Unique", "Unique emails", ReportFormat.Number, additive: false)
            .Measure("Amount", "Amount", ReportFormat.SiteCurrency)
            .Rows();
    }

    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>([new("Email", "Email", ReportFormat.Text), new("Score", "Score", ReportFormat.Number)]);

    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(CancellationToken cancellationToken) => Task.FromResult(probe.Workspaces);

    /// <inheritdoc />
    public override Task<ReportRows> Query(ReportQuery query, CancellationToken cancellationToken) => probe.Record(query);
}

/// <summary>A filter with fixed channel options, plus "team" for a person who can view workspace <see cref="TeamWorkspace"/>.</summary>
public sealed class ChannelFilter : ReportFilter
{
    /// <summary>The workspace whose viewers get the "team" option.</summary>
    public const int TeamWorkspace = 9;

    /// <inheritdoc />
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        [new("web", "Website"), new("shop", "Shop"), new("secret-channel", "Secret"),
            .. await context.CanView(new ReportWorkspace(typeof(ChannelFilter), TeamWorkspace)) ? [new ReportFilterOption("team", "Team")] : Array.Empty<ReportFilterOption>()];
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
