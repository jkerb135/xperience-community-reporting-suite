namespace XperienceCommunity.Reporting.Registration;

/// <summary>A validated widget registration.</summary>
/// <param name="Identifier">The identifier as registered.</param>
/// <param name="DisplayName">The name shown in the widget picker.</param>
/// <param name="Description">The description shown in the widget picker, or null.</param>
/// <param name="IconName">The icon shown in the widget picker, or null.</param>
/// <param name="Permission">The permission that gates the widget's data.</param>
/// <param name="Filters">The filters the widget reads, each once, in declaration order.</param>
/// <param name="CacheMinutes">The minutes a result stays cached; 0 for none.</param>
/// <param name="MinWidth">The smallest tile width in grid columns.</param>
/// <param name="MinHeight">The smallest tile height in grid rows.</param>
/// <param name="DefaultWidth">The width of a new tile in grid columns.</param>
/// <param name="DefaultHeight">The height of a new tile in grid rows.</param>
/// <param name="WidgetType">The concrete <see cref="ReportWidget"/> type, resolved from dependency injection.</param>
/// <param name="PropertiesType">The settings type of a <see cref="ReportWidget{TProperties}"/>; null for a widget without settings.</param>
internal sealed record ReportWidgetRegistration(
    string Identifier,
    string DisplayName,
    string? Description,
    string? IconName,
    string Permission,
    IReadOnlyList<ReportFilterRegistration> Filters,
    int CacheMinutes,
    int MinWidth,
    int MinHeight,
    int DefaultWidth,
    int DefaultHeight,
    Type WidgetType,
    Type? PropertiesType);
