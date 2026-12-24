namespace XperienceCommunity.Reporting.Registration;

/// <summary>A validated filter registration.</summary>
/// <param name="Identifier">The identifier as registered.</param>
/// <param name="DisplayName">The label of its choices.</param>
/// <param name="FilterType">The concrete <see cref="ReportFilter"/> type, resolved from dependency injection; <see cref="Loading.FieldFilter"/> for one that dimensions offer.</param>
internal sealed record ReportFilterRegistration(string Identifier, string DisplayName, Type FilterType)
{
    /// <summary>Gets the label of its choices, in the user's language.</summary>
    public string DisplayName { get => ReportingText.Resolve(field); init; } = DisplayName;

    /// <summary>Gets the dashboard whose tiles give the choices of a filter that a dimension offers; 0 for a registered filter.</summary>
    public int DashboardId { get; init; }
}
