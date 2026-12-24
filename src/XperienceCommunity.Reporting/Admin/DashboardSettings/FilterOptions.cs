using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>Offers filters in a field of a dashboard's settings, by name.</summary>
internal abstract class FilterOptions : IGeneralSelectorDataProvider
{
    /// <summary>Gets the filters the field offers.</summary>
    protected abstract IReadOnlyList<ReportFilterRegistration> Filters { get; }

    /// <inheritdoc />
    public Task<PagedSelectListItems<string>> GetItemsAsync(string searchTerm, int pageIndex, CancellationToken cancellationToken) =>
        Task.FromResult(new PagedSelectListItems<string>
        {
            // The list is short, so every match fits on the first page.
            Items = pageIndex > 0 ? [] : Filters
                .Where(filter => string.IsNullOrEmpty(searchTerm) || filter.DisplayName.Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase))
                .OrderBy(filter => filter.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .Select(filter => new ObjectSelectorListItem<string> { Value = filter.Identifier, Text = filter.DisplayName, IsValid = true }),
            NextPageAvailable = false,
        });

    /// <inheritdoc />
    public Task<IEnumerable<ObjectSelectorListItem<string>>> GetSelectedItemsAsync(IEnumerable<string> selectedValues, CancellationToken cancellationToken) =>
        Task.FromResult((selectedValues ?? []).Select(value =>
            Filters.FirstOrDefault(filter => string.Equals(filter.Identifier, value, StringComparison.OrdinalIgnoreCase)) is { } found
                ? new ObjectSelectorListItem<string> { Value = found.Identifier, Text = found.DisplayName, IsValid = true }

                // A filter that no longer exists stays visible as invalid, so the editor sees what to remove.
                : new ObjectSelectorListItem<string> { Value = value, Text = value, IsValid = false }));
}

/// <summary>Offers the filters the edited dashboard can hide.</summary>
/// <param name="activeDashboard">The edited dashboard.</param>
internal sealed class HiddenFilterOptions(ActiveDashboardContext activeDashboard) : FilterOptions
{
    /// <inheritdoc />
    protected override IReadOnlyList<ReportFilterRegistration> Filters => activeDashboard.HideableFilters;
}

/// <summary>Offers the filters that can be added to the edited dashboard.</summary>
/// <param name="activeDashboard">The edited dashboard.</param>
internal sealed class AddedFilterOptions(ActiveDashboardContext activeDashboard) : FilterOptions
{
    /// <inheritdoc />
    protected override IReadOnlyList<ReportFilterRegistration> Filters => activeDashboard.AddableFilters;
}
