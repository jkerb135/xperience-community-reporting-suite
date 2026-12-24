namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>
/// The dashboard the settings form of the current request edits, for the form's selector, which Kentico creates without the page.
/// Filled in by the settings page when it builds its form; empty on the create form.
/// </summary>
internal sealed class ActiveDashboardContext
{
    /// <summary>Gets or sets the filters the dashboard can have.</summary>
    public IReadOnlyList<SelectableFilter> Filters { get; set; } = [];
}

/// <summary>A filter a dashboard can have.</summary>
/// <param name="Identifier">The filter's identifier.</param>
/// <param name="DisplayName">Its name.</param>
/// <param name="IsUsed">Whether a saved tile of the dashboard reads it.</param>
internal sealed record SelectableFilter(string Identifier, string DisplayName, bool IsUsed)
{
    /// <summary>Gets what the form calls it: its name, and that no tile uses it when that is so.</summary>
    public string Text => IsUsed ? DisplayName : ReportingText.Get("settings.filters.unused", DisplayName);
}
