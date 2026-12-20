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
    public override Task<ReportResult> Load(ReportContext context, ProbeProperties properties, CancellationToken cancellationToken) =>
        probe.Record(context, properties, cancellationToken);
}

/// <summary>A widget that can't be created, for registration tests.</summary>
public abstract class AbstractWidget : ReportWidget
{
}

/// <summary>A filter with fixed channel options.</summary>
public sealed class ChannelFilter : ReportFilter
{
    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportFilterOption>> GetOptions(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportFilterOption>>([new("web", "Website"), new("shop", "Shop"), new("secret-channel", "Secret")]);
}

/// <summary>A filter with fixed region options.</summary>
public sealed class RegionFilter : ReportFilter
{
    /// <inheritdoc />
    public override Task<IReadOnlyList<ReportFilterOption>> GetOptions(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportFilterOption>>([new("eu", "Europe"), new("us", "United States")]);
}

/// <summary>A filter that can't be created, for registration tests.</summary>
public abstract class AbstractFilter : ReportFilter
{
}
