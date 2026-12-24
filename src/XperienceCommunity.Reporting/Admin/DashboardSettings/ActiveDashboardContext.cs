using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>
/// The dashboard the settings form of the current request edits, for the form's selectors, which Kentico creates without the page.
/// Filled in by the settings page when it builds its form; empty on the create form.
/// </summary>
internal sealed class ActiveDashboardContext
{
    /// <summary>Gets or sets the filters the dashboard can hide: those its saved tiles read, and those it already hides.</summary>
    public IReadOnlyList<ReportFilterRegistration> HideableFilters { get; set; } = [];

    /// <summary>Gets or sets the filters that can be added to the dashboard: those its saved tiles offer, and those already added.</summary>
    public IReadOnlyList<ReportFilterRegistration> AddableFilters { get; set; } = [];
}
