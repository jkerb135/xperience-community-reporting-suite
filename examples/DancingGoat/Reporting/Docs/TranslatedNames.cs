#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Commerce;

using XperienceCommunity.Reporting;

namespace DancingGoat.Reporting.Docs;

/// <summary>Shows names taken from the site's resource files. It isn't registered, so no dashboard offers it.</summary>
public sealed class TranslatedNamesSource : RowReportDataSource<CustomerInfo>
{
    // docs:start translated-names
    /// <summary>Names the count with a key of the site's resource file, which the library reads in the reader's language.</summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(RowReportDataSourceBuilder<CustomerInfo> source) => source
        .TimeDimension("Created", "Created", customer => customer.CustomerCreatedWhen)
        .Count("Customers", "{$dancinggoat.reports.newcustomers$}");
    // docs:end translated-names

    /// <summary>Gives no rows.</summary>
    /// <param name="context">The range.</param>
    /// <param name="settings">The tile's settings; there are none.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>An empty list.</returns>
    public override Task<IEnumerable<CustomerInfo>> Load(ReportContext context, NoReportSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult(Enumerable.Empty<CustomerInfo>());
}
