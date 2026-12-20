using CMS.Membership;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Registers a report widget under an identifier, so admin users can add it to dashboards. Put it on an assembly marked
/// <c>[assembly: AssemblyDiscoverable]</c>. Invalid registrations stop the host at startup with a list of every problem.
/// </summary>
/// <typeparam name="TWidget">The widget: a concrete <see cref="ReportWidget"/> or <see cref="ReportWidget{TProperties}"/>.</typeparam>
/// <param name="identifier">Unique identifier, a valid code name, for example <c>Acme.NewContacts</c>. Tiles store it.</param>
/// <param name="displayName">Name shown in the widget picker, and the title of a new tile.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class RegisterReportWidgetAttribute<TWidget>(string identifier, string displayName) : Attribute, IReportWidgetAttribute
    where TWidget : ReportWidget
{
    /// <summary>Gets the widget's unique identifier.</summary>
    public string Identifier { get; } = identifier;

    /// <summary>Gets the name shown in the widget picker.</summary>
    public string DisplayName { get; } = displayName;

    /// <summary>Gets or sets the description shown in the widget picker; plain text.</summary>
    public string? Description { get; set; }

    /// <summary>Gets or sets the Kentico admin icon shown in the widget picker, for example a constant of <c>Icons</c>.</summary>
    public string? IconName { get; set; }

    /// <summary>
    /// Gets or sets the permission of the reports application a user needs to see the widget's data, checked on every load;
    /// <see cref="SystemPermissions.VIEW"/> by default.
    /// </summary>
    public string Permission { get; set; } = SystemPermissions.VIEW;

    /// <summary>
    /// Gets or sets the identifiers of the registered filters the widget reads. Their selected values reach the widget's
    /// <see cref="ReportContext"/>; values of other filters never do.
    /// </summary>
    public string[] Filters { get; set; } = [];

    /// <summary>Gets or sets how many minutes a result stays cached; 5 by default, 0 to turn caching off.</summary>
    public int CacheMinutes { get; set; } = 5;

    /// <summary>Gets or sets the smallest width of a tile in grid columns; 2 by default.</summary>
    public int MinWidth { get; set; } = 2;

    /// <summary>Gets or sets the smallest height of a tile in grid rows; 2 by default.</summary>
    public int MinHeight { get; set; } = 2;

    /// <summary>Gets or sets the width of a new tile in grid columns, at most 12; 4 by default.</summary>
    public int DefaultWidth { get; set; } = 4;

    /// <summary>Gets or sets the height of a new tile in grid rows, at most 24; 3 by default.</summary>
    public int DefaultHeight { get; set; } = 3;

    /// <inheritdoc />
    Type IReportWidgetAttribute.WidgetType => typeof(TWidget);
}
