using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting.Admin.TileProperties;

/// <summary>The choices of a multi-select view field: fields of one data source's description, searchable by name.</summary>
/// <param name="fields">The fields offered.</param>
internal abstract class FieldOptions(IEnumerable<ReportField> fields) : IGeneralSelectorDataProvider
{
    /// <summary>The fields offered, in the data source's order.</summary>
    private readonly IReadOnlyList<ReportField> offered = [.. fields];

    /// <inheritdoc />
    public Task<PagedSelectListItems<string>> GetItemsAsync(string searchTerm, int pageIndex, CancellationToken cancellationToken) =>
        Task.FromResult(new PagedSelectListItems<string>
        {
            // A description has few fields, so every match fits on the first page.
            Items = pageIndex > 0 ? [] : offered
                .Where(field => string.IsNullOrEmpty(searchTerm) || field.DisplayName.Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase))
                .Select(field => new ObjectSelectorListItem<string> { Value = field.Identifier, Text = field.DisplayName, IsValid = true }),
            NextPageAvailable = false,
        });

    /// <inheritdoc />
    public Task<IEnumerable<ObjectSelectorListItem<string>>> GetSelectedItemsAsync(IEnumerable<string> selectedValues, CancellationToken cancellationToken) =>
        Task.FromResult((selectedValues ?? []).Select(value => offered.FirstOrDefault(field => string.Equals(field.Identifier, value, StringComparison.OrdinalIgnoreCase)) is { } field
            ? new ObjectSelectorListItem<string> { Value = field.Identifier, Text = field.DisplayName, IsValid = true }

            // A field the developer removed stays visible as invalid, so the editor sees what to replace.
            : new ObjectSelectorListItem<string> { Value = value, Text = value, IsValid = false }));

    /// <summary>Finds the description of a data source by its type.</summary>
    /// <param name="registry">The registered data sources.</param>
    /// <param name="sourceType">The data source's type.</param>
    /// <returns>Its fields; none when it isn't registered.</returns>
    protected static IEnumerable<ReportField> Describe(ReportRegistry registry, Type sourceType) =>
        registry.Components.FirstOrDefault(component => component.ComponentType == sourceType)?.Schema?.Fields ?? [];
}

/// <summary>The measures of the data source <typeparamref name="TSource"/>; the form picks the closed type at run time.</summary>
/// <typeparam name="TSource">The data source's type.</typeparam>
/// <param name="registry">The registered data sources.</param>
internal sealed class MeasureOptions<TSource>(ReportRegistry registry)
    : FieldOptions(Describe(registry, typeof(TSource)).Where(field => field.Kind == ReportFieldKind.Measure))
    where TSource : ReportDataSource;

/// <summary>The fields a Table view of the data source <typeparamref name="TSource"/> can group by: its time dimension and dimensions.</summary>
/// <typeparam name="TSource">The data source's type.</typeparam>
/// <param name="registry">The registered data sources.</param>
internal sealed class GroupingOptions<TSource>(ReportRegistry registry)
    : FieldOptions(Describe(registry, typeof(TSource)).Where(field => field.Kind != ReportFieldKind.Measure))
    where TSource : ReportDataSource;
