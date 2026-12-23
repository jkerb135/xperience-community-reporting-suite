using Kentico.Xperience.Admin.Base.Authentication;
using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Admin.TileProperties;

/// <summary>
/// The values a tile of <typeparamref name="TComponent"/> can always use: those the signed-in user may choose in each dashboard filter it declares,
/// named with their filter, such as "Country: Germany". The form picks the closed type at run time.
/// </summary>
/// <typeparam name="TComponent">The type of the data source or widget; one that isn't registered offers nothing.</typeparam>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="choices">Reads the values.</param>
/// <param name="users">Gives the signed-in user.</param>
/// <param name="workspaces">Tells which workspaces the user may view.</param>
internal sealed class TileFilterValueOptions<TComponent>(ReportRegistry registry, FilterChoices choices, IAuthenticatedUserAccessor users, WorkspaceAccess workspaces)
    : IGeneralSelectorDataProvider
{
    /// <summary>How many values the list loads at a time; a filter can have hundreds.</summary>
    private const int PageSize = 50;

    /// <summary>The filters the data source or widget declares.</summary>
    private readonly IReadOnlyList<ReportFilterRegistration> filters = [.. registry.FiltersOf(typeof(TComponent))];

    /// <inheritdoc />
    public async Task<PagedSelectListItems<string>> GetItemsAsync(string searchTerm, int pageIndex, CancellationToken cancellationToken)
    {
        var found = (await List(cancellationToken))
            .Where(item => string.IsNullOrEmpty(searchTerm) || item.Text.Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
        return new PagedSelectListItems<string>
        {
            Items = found.Skip(pageIndex * PageSize).Take(PageSize),
            NextPageAvailable = found.Count > (pageIndex + 1) * PageSize,
        };
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ObjectSelectorListItem<string>>> GetSelectedItemsAsync(IEnumerable<string> selectedValues, CancellationToken cancellationToken)
    {
        var person = await Person();
        var items = new List<ObjectSelectorListItem<string>>();
        foreach (string selected in selectedValues ?? [])
        {
            // A stored value the user isn't offered stays in the field, so saving something else doesn't change what the tile shows. It has its
            // name when the user may see its data, as on the tile.
            string text = selected;
            if (filters.FirstOrDefault(filter => selected.StartsWith(TilePropertiesModel.FixedValue(filter.Identifier, string.Empty), StringComparison.OrdinalIgnoreCase)) is { } filter)
            {
                string value = selected[TilePropertiesModel.FixedValue(filter.Identifier, string.Empty).Length..];
                string? label = (await choices.Name(filter, [value], person, cancellationToken)).FirstOrDefault()?.Label;
                text = $"{filter.DisplayName}: {(label is null || label == FilterChoices.GoneLabel ? $"{value} {FilterChoices.GoneLabel}" : label)}";
            }

            // Never marked as invalid: the selector hides such an item, and applying the panel would drop it unseen.
            items.Add(new ObjectSelectorListItem<string> { Value = selected, Text = text, IsValid = true });
        }

        return items;
    }

    /// <summary>Lists every value of every filter the data source or widget declares.</summary>
    /// <param name="cancellationToken">Cancels reading the filters' options.</param>
    /// <returns>The values, filter by filter.</returns>
    private async Task<IReadOnlyList<ObjectSelectorListItem<string>>> List(CancellationToken cancellationToken)
    {
        var person = await Person();
        var items = new List<ObjectSelectorListItem<string>>();
        foreach (var filter in filters)
        {
            items.AddRange((await choices.List(filter, person, cancellationToken)).Select(option => new ObjectSelectorListItem<string>
            {
                Value = TilePropertiesModel.FixedValue(filter.Identifier, option.Value),
                Text = $"{filter.DisplayName}: {option.Label}",
                IsValid = true,
            }));
        }

        return items;
    }

    /// <summary>Gives the signed-in user.</summary>
    /// <returns>The user, whose filter choices are offered.</returns>
    private async Task<ReportFilterContext> Person() => new(await ReportViewer.SignedInId(users), workspaces.CanView);
}
