using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Registers a report filter, a list of choices in the dashboard's Filters panel, under an identifier that widgets name in
/// <see cref="RegisterReportComponentAttribute.Filters"/>. Put it on an assembly marked <c>[assembly: AssemblyDiscoverable]</c>.
/// A class derived from the filter already registered under the identifier, such as one of the library, replaces it.
/// </summary>
/// <typeparam name="TFilter">The filter: a concrete <see cref="ReportFilter"/>.</typeparam>
/// <param name="identifier">Unique identifier, a valid code name, for example <c>Acme.Channel</c>.</param>
/// <param name="displayName">Label of its choices.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class RegisterReportFilterAttribute<TFilter>(string identifier, string displayName) : Attribute, IReportFilterAttribute
    where TFilter : ReportFilter
{
    /// <summary>Gets the filter's unique identifier.</summary>
    public string Identifier { get; } = identifier;

    /// <summary>Gets the label of its choices.</summary>
    public string DisplayName { get; } = displayName;

    /// <inheritdoc />
    Type IReportFilterAttribute.FilterType => typeof(TFilter);
}
