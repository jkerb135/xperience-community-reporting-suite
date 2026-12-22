using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads what a person may choose in a filter, and which of its values they are limited to.</summary>
/// <param name="services">Creates the filters.</param>
internal sealed class FilterChoices(IServiceProvider services)
{
    /// <summary>Lists the options a person may choose: those the filter offers them, less the values they may not see.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="context">The person.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The options in display order, without "All".</returns>
    public async Task<IReadOnlyList<ReportFilterOption>> List(ReportFilterRegistration filter, ReportFilterContext context, CancellationToken cancellationToken)
    {
        var allowed = await FindAllowed(filter, context, cancellationToken);
        var options = await Create(filter).GetOptions(context, cancellationToken);
        return allowed is null ? options : [.. options.Where(option => allowed.Contains(option.Value))];
    }

    /// <summary>Finds the values a person is limited to.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="context">The person.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The values, sorted and once each; empty when they may see none, null when they aren't limited.</returns>
    public async Task<IReadOnlyList<string>?> FindAllowed(ReportFilterRegistration filter, ReportFilterContext context, CancellationToken cancellationToken) =>
        await Create(filter).GetAllowedValues(context, cancellationToken) is { } allowed ? InOrder(allowed) : null;

    /// <summary>Sorts values and keeps each once, so the same choice always finds the same cached result.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The sorted values.</returns>
    public static IReadOnlyList<string> InOrder(IEnumerable<string> values) => [.. values.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    /// <summary>Creates a filter.</summary>
    /// <param name="filter">Its registration.</param>
    /// <returns>The filter, scoped to the request.</returns>
    private ReportFilter Create(ReportFilterRegistration filter) => (ReportFilter)services.GetRequiredService(filter.FilterType);
}
