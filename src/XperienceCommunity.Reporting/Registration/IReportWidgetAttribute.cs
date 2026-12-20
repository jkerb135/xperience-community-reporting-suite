namespace XperienceCommunity.Reporting.Registration;

/// <summary>Reads a <see cref="RegisterReportWidgetAttribute{TWidget}"/> without its type argument.</summary>
internal interface IReportWidgetAttribute
{
    /// <summary>Gets the widget's identifier.</summary>
    string Identifier { get; }

    /// <summary>Gets the name shown in the widget picker.</summary>
    string DisplayName { get; }

    /// <summary>Gets the description shown in the widget picker.</summary>
    string? Description { get; }

    /// <summary>Gets the icon shown in the widget picker.</summary>
    string? IconName { get; }

    /// <summary>Gets the permission that gates the widget's data.</summary>
    string Permission { get; }

    /// <summary>Gets the identifiers of the filters the widget reads.</summary>
    string[] Filters { get; }

    /// <summary>Gets the minutes a result stays cached; 0 for none.</summary>
    int CacheMinutes { get; }

    /// <summary>Gets the smallest tile width in grid columns.</summary>
    int MinWidth { get; }

    /// <summary>Gets the smallest tile height in grid rows.</summary>
    int MinHeight { get; }

    /// <summary>Gets the width of a new tile in grid columns.</summary>
    int DefaultWidth { get; }

    /// <summary>Gets the height of a new tile in grid rows.</summary>
    int DefaultHeight { get; }

    /// <summary>Gets the widget type.</summary>
    Type WidgetType { get; }
}
