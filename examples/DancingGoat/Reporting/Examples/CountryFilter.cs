#nullable enable

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.DataEngine;
using CMS.Globalization;

using DancingGoat.Reporting.Examples;

using XperienceCommunity.Reporting;

[assembly: RegisterReportFilter<CountryFilter>(CountryFilter.Identifier, "Country")]

namespace DancingGoat.Reporting.Examples;

/// <summary>A Filters panel drop-down that narrows contact-based tiles to contacts of one country.</summary>
/// <param name="countries">Reads Kentico's countries.</param>
public sealed class CountryFilter(IInfoProvider<CountryInfo> countries) : ReportFilter
{
    /// <summary>The filter's identifier, named in a data source's or widget's <c>Filters</c>.</summary>
    public const string Identifier = "DancingGoat.Country";

    /// <summary>Gives one choice per country; the library adds "All". Reads the database.</summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The choices by display name; each value is the country's ID.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(CancellationToken cancellationToken) =>
        [.. (await countries.Get()
                .OrderBy(nameof(CountryInfo.CountryDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(country => new ReportFilterOption(country.CountryID.ToString(CultureInfo.InvariantCulture), country.CountryDisplayName))];
}
