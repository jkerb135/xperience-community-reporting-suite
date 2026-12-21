using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

namespace XperienceCommunity.Reporting.Admin.TileProperties;

/// <summary>A short list of choices of a multi-select field, searchable by name.</summary>
/// <param name="options">The stored value and the name of each choice, in the order to show them.</param>
internal abstract class FixedOptions(IEnumerable<(string Value, string Text)> options) : IGeneralSelectorDataProvider
{
    /// <summary>The choices offered.</summary>
    private readonly IReadOnlyList<(string Value, string Text)> offered = [.. options];

    /// <inheritdoc />
    public Task<PagedSelectListItems<string>> GetItemsAsync(string searchTerm, int pageIndex, CancellationToken cancellationToken) =>
        Task.FromResult(new PagedSelectListItems<string>
        {
            // The list is short, so every match fits on the first page.
            Items = pageIndex > 0 ? [] : offered
                .Where(option => string.IsNullOrEmpty(searchTerm) || option.Text.Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase))
                .Select(option => new ObjectSelectorListItem<string> { Value = option.Value, Text = option.Text, IsValid = true }),
            NextPageAvailable = false,
        });

    /// <inheritdoc />
    public Task<IEnumerable<ObjectSelectorListItem<string>>> GetSelectedItemsAsync(IEnumerable<string> selectedValues, CancellationToken cancellationToken) =>
        Task.FromResult((selectedValues ?? []).Select(value => offered.FirstOrDefault(option => string.Equals(option.Value, value, StringComparison.OrdinalIgnoreCase)) is { Value: not null } found
            ? new ObjectSelectorListItem<string> { Value = found.Value, Text = found.Text, IsValid = true }

            // A choice that no longer exists stays visible as invalid, so the editor sees what to replace.
            : new ObjectSelectorListItem<string> { Value = value, Text = value, IsValid = false }));
}
