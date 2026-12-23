using CMS.Membership;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting;

/// <summary>
/// What <see cref="RegisterReportDataSourceAttribute{TSource}"/> and <see cref="RegisterReportWidgetAttribute{TWidget}"/> share. Put either on
/// an assembly marked <c>[assembly: AssemblyDiscoverable]</c>; invalid registrations stop the host at startup with a list of every problem.
/// Data sources and widgets share one set of identifiers.
/// </summary>
public abstract class RegisterReportComponentAttribute : Attribute
{
    /// <summary>Creates a registration; only this library's attributes derive from it.</summary>
    /// <param name="identifier">Unique identifier, a valid code name, for example <c>Acme.NewContacts</c>. Tiles store it.</param>
    /// <param name="displayName">Name shown in the picker, and the title of a new tile.</param>
    private protected RegisterReportComponentAttribute(string identifier, string displayName)
    {
        Identifier = identifier;
        DisplayName = displayName;
    }

    /// <summary>Gets the unique identifier.</summary>
    public string Identifier { get; }

    /// <summary>Gets the name shown in the picker while Customer Data Platform is off, or always when <see cref="CustomerDataPlatformDisplayName"/> is not set.</summary>
    public string DisplayName { get; }

    /// <summary>Gets or sets the name shown while Customer Data Platform is on, for example "Profiles" instead of "Contacts"; null to use <see cref="DisplayName"/>.</summary>
    public string? CustomerDataPlatformDisplayName { get; set; }

    /// <summary>Gets or sets the description shown in the picker; plain text.</summary>
    public string? Description { get; set; }

    /// <summary>Gets or sets the Kentico admin icon shown in the picker, for example a constant of <c>Icons</c>.</summary>
    public string? IconName { get; set; }

    /// <summary>
    /// Gets or sets the permission of the dashboards application a user needs to see the data, checked on every load;
    /// <see cref="SystemPermissions.VIEW"/> by default.
    /// </summary>
    public string Permission { get; set; } = SystemPermissions.VIEW;

    /// <summary>
    /// Gets or sets the identifiers of the registered filters it reads. Their selected values reach its <see cref="ReportContext"/>;
    /// values of other filters never do.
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

    /// <summary>
    /// Gets or sets which contact model it works with; <see cref="ReportAvailability.Always"/> by default. When unavailable it isn't offered,
    /// and its existing tiles load nothing.
    /// </summary>
    public ReportAvailability Availability { get; set; } = ReportAvailability.Always;

    /// <summary>
    /// Gets or sets whether an AI assistant in the administration, such as AIRA, may read its data; false by default. True lets the figures and
    /// the values of every field it can group by leave the site for the AI service, so keep it false when a field holds names, email addresses
    /// or text people typed. Single records are never read. Has no effect without an assistant package.
    /// </summary>
    public bool AllowAssistant { get; set; }

    /// <summary>Gets whether its tiles show the same whatever the range and filters are; false for a data source.</summary>
    internal virtual bool ShowsFixedContent => false;

    /// <summary>Gets whether this registers a data source or a widget.</summary>
    internal abstract ReportComponentKind Kind { get; }

    /// <summary>Gets the registered type.</summary>
    internal abstract Type ComponentType { get; }
}
