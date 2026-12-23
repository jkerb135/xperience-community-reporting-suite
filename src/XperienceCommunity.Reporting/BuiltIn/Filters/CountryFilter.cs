using System.Globalization;

using CMS.DataEngine;
using CMS.Globalization;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportFilter<CountryFilter>(ReportingFilters.Country, "{$xperiencecommunity.reporting.filters.country.displayname$}")]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Narrows tiles to contacts of one country. Derive from it to limit what a person may see.</summary>
/// <param name="countries">Reads countries.</param>
public class CountryFilter(IInfoProvider<CountryInfo> countries) : ReportFilter
{
    /// <summary>Gives one choice per country. Reads the database.</summary>
    /// <param name="context">Not used: everyone gets the same choices.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The choices by display name; each value is the country's ID.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        [.. (await countries.Get()
                .Columns(nameof(CountryInfo.CountryID), nameof(CountryInfo.CountryDisplayName))
                .OrderBy(nameof(CountryInfo.CountryDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(country => new ReportFilterOption(country.CountryID.ToString(CultureInfo.InvariantCulture), country.CountryDisplayName))];
}
