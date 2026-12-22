using CMS.DataEngine;
using CMS.Helpers;

using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>
/// Lists the pages of all website channels for the Pages setting, by the names the Page grouping shows. The local MCP server can offer them as
/// choices, which it can't with Kentico's page tree.
/// </summary>
internal sealed class ActivityPageOptions : IGeneralSelectorDataProvider
{
    /// <summary>The number of pages listed at a time.</summary>
    private const int PageSize = 50;

    /// <summary>Gives the pages with an address whose name contains the search term, by name. Reads the database.</summary>
    /// <param name="searchTerm">The text to find; empty for every page.</param>
    /// <param name="pageIndex">The part of the list, from 0.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The pages; each value is the page's GUID.</returns>
    public async Task<PagedSelectListItems<string>> GetItemsAsync(string searchTerm, int pageIndex, CancellationToken cancellationToken)
    {
        var items = await Read(query => query
            .WhereContains("PageLabel", searchTerm ?? string.Empty)
            .OrderBy("PageLabel")
            .Page(pageIndex, PageSize), cancellationToken);

        // After a full last part, the next one is empty.
        return new() { Items = items, NextPageAvailable = items.Count == PageSize };
    }

    /// <summary>Gives the chosen pages; one that was deleted is invalid and shows its GUID. Reads the database.</summary>
    /// <param name="selectedValues">The GUIDs.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>An item per GUID.</returns>
    public async Task<IEnumerable<ObjectSelectorListItem<string>>> GetSelectedItemsAsync(IEnumerable<string> selectedValues, CancellationToken cancellationToken)
    {
        var selected = (selectedValues ?? []).ToList();
        var guids = selected.Select(value => Guid.TryParse(value, out var guid) ? guid : Guid.Empty).ToList();
        var found = guids.Count == 0 ? [] : await Read(query => query.WhereIn("PageGUID", guids), cancellationToken);

        // The value goes back exactly as stored: Kentico refuses a tile whose GUID, written in code, differs only in its letter case.
        return selected.Zip(guids, (value, guid) => found.FirstOrDefault(page => page.Value == guid.ToString()) is { } page
            ? new ObjectSelectorListItem<string> { Value = value, Text = page.Text, IsValid = true }
            : new ObjectSelectorListItem<string> { Value = value, Text = value, IsValid = false });
    }

    /// <summary>Reads pages with the names the Page grouping shows. Reads the database.</summary>
    /// <param name="restrict">Adds the conditions and the order.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The pages as items.</returns>
    private static async Task<List<ObjectSelectorListItem<string>>> Read(Func<DataQuery, DataQuery> restrict, CancellationToken cancellationToken)
    {
        var query = new DataQuery { CustomQueryText = SqlHelper.GENERAL_SELECT }.From($"{ActivitiesSource.Pages} p").Columns("PageGUID", "PageLabel");
        return [.. (await restrict(query).GetDataContainerResultAsync(cancellationToken: cancellationToken))
            .Select(page => new ObjectSelectorListItem<string>
            {
                Value = ValidationHelper.GetGuid(page["PageGUID"], Guid.Empty).ToString(),
                Text = ValidationHelper.GetString(page["PageLabel"], string.Empty),
                IsValid = true,
            })];
    }
}
