using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>Offers the filters the edited dashboard can have: first those its tiles use, each group by name.</summary>
/// <param name="activeDashboard">The edited dashboard.</param>
internal sealed class FilterOptions(ActiveDashboardContext activeDashboard) : IGeneralSelectorDataProvider
{
    /// <inheritdoc />
    public Task<PagedSelectListItems<string>> GetItemsAsync(string searchTerm, int pageIndex, CancellationToken cancellationToken) =>
        Task.FromResult(new PagedSelectListItems<string>
        {
            // The list is short, so every match fits on the first page.
            Items = pageIndex > 0 ? [] : activeDashboard.Filters
                .Where(filter => string.IsNullOrEmpty(searchTerm) || filter.DisplayName.Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase))
                .OrderByDescending(filter => filter.IsUsed)
                .ThenBy(filter => filter.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .Select(filter => new ObjectSelectorListItem<string> { Value = filter.Identifier, Text = filter.Text, IsValid = true }),
            NextPageAvailable = false,
        });

    /// <inheritdoc />
    public Task<IEnumerable<ObjectSelectorListItem<string>>> GetSelectedItemsAsync(IEnumerable<string> selectedValues, CancellationToken cancellationToken) =>
        Task.FromResult((selectedValues ?? []).Select(value =>
            activeDashboard.Filters.FirstOrDefault(filter => string.Equals(filter.Identifier, value, StringComparison.OrdinalIgnoreCase)) is { } found
                ? new ObjectSelectorListItem<string> { Value = found.Identifier, Text = found.Text, IsValid = true }

                // A filter that no longer exists stays visible as invalid, so the editor sees what to remove.
                : new ObjectSelectorListItem<string> { Value = value, Text = value, IsValid = false }));
}
