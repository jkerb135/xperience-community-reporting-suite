using CMS.DataEngine;

using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Lists Kentico objects for a setting to choose from, by display name; each value is a code name, the same on every environment. Derive from it and give the
/// class to a <c>GeneralSelectorComponent</c> attribute; its constructor can take services.
/// </summary>
/// <typeparam name="TInfo">The kind of object.</typeparam>
/// <param name="objects">Reads the objects.</param>
public abstract class CodeNameOptions<TInfo>(IInfoProvider<TInfo> objects) : IGeneralSelectorDataProvider
    where TInfo : AbstractInfoBase<TInfo>, IInfo, new()
{
    /// <summary>Gives the objects whose name contains the search term, by display name, all on the first page. Reads the database.</summary>
    /// <param name="searchTerm">The text to find; empty for every object.</param>
    /// <param name="pageIndex">The page, from 0.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The objects.</returns>
    public async Task<PagedSelectListItems<string>> GetItemsAsync(string searchTerm, int pageIndex, CancellationToken cancellationToken) => new()
    {
        Items = pageIndex > 0 ? [] : (await Offered(await Read(cancellationToken)))
            .Where(item => string.IsNullOrEmpty(searchTerm) || DisplayName(item).Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase))
            .OrderBy(DisplayName, StringComparer.CurrentCulture)
            .Select(item => new ObjectSelectorListItem<string> { Value = CodeName(item), Text = DisplayName(item), IsValid = true }),
        NextPageAvailable = false,
    };

    /// <summary>
    /// Gives the chosen objects, also those the user isn't offered, because a tile with an invalid choice shows an error. One that was deleted is
    /// invalid and shows its code name. Reads the database.
    /// </summary>
    /// <param name="selectedValues">The code names.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>An item per code name.</returns>
    public async Task<IEnumerable<ObjectSelectorListItem<string>>> GetSelectedItemsAsync(IEnumerable<string> selectedValues, CancellationToken cancellationToken)
    {
        var selected = (selectedValues ?? []).ToList();
        var all = selected.Count == 0 ? [] : await Read(cancellationToken);

        // The value goes back exactly as stored: Kentico refuses a tile whose code name, written in code, differs only in its letter case.
        return selected.Select(value => all.Find(item => string.Equals(CodeName(item), value, StringComparison.OrdinalIgnoreCase)) is { } found
            ? new ObjectSelectorListItem<string> { Value = value, Text = DisplayName(found), IsValid = true }
            : new ObjectSelectorListItem<string> { Value = value, Text = value, IsValid = false });
    }

    /// <summary>Picks the objects the user may choose; all of them by default.</summary>
    /// <param name="all">Every object.</param>
    /// <returns>The objects to offer.</returns>
    protected virtual Task<List<TInfo>> Offered(List<TInfo> all) => Task.FromResult(all);

    /// <summary>Reads every object. Reads the database.</summary>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The objects.</returns>
    private async Task<List<TInfo>> Read(CancellationToken cancellationToken) =>
        [.. await objects.Get().GetEnumerableTypedResultAsync(cancellationToken: cancellationToken)];

    /// <summary>Gives an object's code name.</summary>
    /// <param name="item">The object.</param>
    /// <returns>The code name.</returns>
    private static string CodeName(TInfo item) => item.Generalized.ObjectCodeName;

    /// <summary>Gives the name of an object that people see.</summary>
    /// <param name="item">The object.</param>
    /// <returns>The display name.</returns>
    protected virtual string DisplayName(TInfo item) => item.Generalized.ObjectDisplayName;
}
