using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Registers a report filter, a drop-down in the dashboard's filter bar, under an identifier that widgets name in
/// <see cref="RegisterReportWidgetAttribute{TWidget}.Filters"/>. Put it on an assembly marked <c>[assembly: AssemblyDiscoverable]</c>.
/// </summary>
/// <typeparam name="TFilter">The filter: a concrete <see cref="ReportFilter"/>.</typeparam>
/// <param name="identifier">Unique identifier, a valid code name, for example <c>Acme.Channel</c>.</param>
/// <param name="displayName">Label of the drop-down.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class RegisterReportFilterAttribute<TFilter>(string identifier, string displayName) : Attribute, IReportFilterAttribute
    where TFilter : ReportFilter
{
    /// <summary>Gets the filter's unique identifier.</summary>
    public string Identifier { get; } = identifier;

    /// <summary>Gets the label of the drop-down.</summary>
    public string DisplayName { get; } = displayName;

    /// <inheritdoc />
    Type IReportFilterAttribute.FilterType => typeof(TFilter);
}
