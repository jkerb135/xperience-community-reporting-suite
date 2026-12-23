using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Sources;

namespace XperienceCommunity.Reporting.Admin.TileProperties;

/// <summary>The choices of a multi-select view field: fields of one data source's description, searchable by name.</summary>
/// <param name="registry">The registered data sources.</param>
/// <param name="sourceType">The data source's type; one that isn't registered offers nothing.</param>
/// <param name="isOffered">Tells which of its fields to offer.</param>
internal abstract class FieldOptions(ReportRegistry registry, Type sourceType, Func<ReportField, bool> isOffered)
    : FixedOptions((registry.Components.FirstOrDefault(component => component.ComponentType == sourceType)?.Schema?.ForForm().Fields ?? [])
        .Where(isOffered)
        .Select(field => (field.Identifier, field.DisplayName)));

/// <summary>The measures of the data source <typeparamref name="TSource"/>; the form picks the closed type at run time.</summary>
/// <typeparam name="TSource">The data source's type.</typeparam>
/// <param name="registry">The registered data sources.</param>
internal sealed class MeasureOptions<TSource>(ReportRegistry registry)
    : FieldOptions(registry, typeof(TSource), field => field.Kind == ReportFieldKind.Measure)
    where TSource : ReportDataSource;

/// <summary>The fields a Table view of the data source <typeparamref name="TSource"/> can group by: its time dimension and dimensions.</summary>
/// <typeparam name="TSource">The data source's type.</typeparam>
/// <param name="registry">The registered data sources.</param>
internal sealed class GroupingOptions<TSource>(ReportRegistry registry)
    : FieldOptions(registry, typeof(TSource), field => field.Kind != ReportFieldKind.Measure)
    where TSource : ReportDataSource;
