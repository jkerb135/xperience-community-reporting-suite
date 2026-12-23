using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Registers a custom report widget under an identifier, so admin users can add it to dashboards. Use it for visuals that dimensions and
/// measures can't express; register a <see cref="RegisterReportDataSourceAttribute{TSource}"/> for everything else.
/// </summary>
/// <typeparam name="TWidget">The widget: a concrete <see cref="ReportWidget"/> or <see cref="ReportWidget{TProperties}"/>.</typeparam>
/// <param name="identifier">Unique identifier, a valid code name, for example <c>Acme.Funnel</c>. Tiles store it.</param>
/// <param name="displayName">Name shown in the picker, and the title of a new tile.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class RegisterReportWidgetAttribute<TWidget>(string identifier, string displayName) : RegisterReportComponentAttribute(identifier, displayName)
    where TWidget : ReportWidget
{
    /// <summary>
    /// Gets or sets whether its tiles show the same whatever the range and filters are, such as a text or a list of links; false by default. Such a
    /// tile doesn't say which filters in use it ignores. The host doesn't start when it also names <see cref="RegisterReportComponentAttribute.Filters"/>.
    /// </summary>
    public bool IsStatic { get; set; }

    /// <inheritdoc />
    internal override bool ShowsFixedContent => IsStatic;

    /// <inheritdoc />
    internal override ReportComponentKind Kind => ReportComponentKind.Widget;

    /// <inheritdoc />
    internal override Type ComponentType => typeof(TWidget);
}
