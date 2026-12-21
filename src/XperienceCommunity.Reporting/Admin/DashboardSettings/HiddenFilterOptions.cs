using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>Offers the filters the edited dashboard can hide in its settings' Hidden filters field, by name.</summary>
/// <param name="activeDashboard">The edited dashboard's hideable filters.</param>
internal sealed class HiddenFilterOptions(ActiveDashboardContext activeDashboard) : IGeneralSelectorDataProvider
{
    /// <inheritdoc />
    public Task<PagedSelectListItems<string>> GetItemsAsync(string searchTerm, int pageIndex, CancellationToken cancellationToken) =>
        Task.FromResult(new PagedSelectListItems<string>
        {
            // The list is short, so every match fits on the first page.
            Items = pageIndex > 0 ? [] : activeDashboard.HideableFilters
                .Where(filter => string.IsNullOrEmpty(searchTerm) || filter.DisplayName.Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase))
                .OrderBy(filter => filter.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .Select(filter => new ObjectSelectorListItem<string> { Value = filter.Identifier, Text = filter.DisplayName, IsValid = true }),
            NextPageAvailable = false,
        });

    /// <inheritdoc />
    public Task<IEnumerable<ObjectSelectorListItem<string>>> GetSelectedItemsAsync(IEnumerable<string> selectedValues, CancellationToken cancellationToken) =>
        Task.FromResult((selectedValues ?? []).Select(value =>
            activeDashboard.HideableFilters.FirstOrDefault(filter => string.Equals(filter.Identifier, value, StringComparison.OrdinalIgnoreCase)) is { } found
                ? new ObjectSelectorListItem<string> { Value = found.Identifier, Text = found.DisplayName, IsValid = true }

                // A filter that is no longer registered stays visible as invalid, so the editor sees what to remove.
                : new ObjectSelectorListItem<string> { Value = value, Text = value, IsValid = false }));
}
