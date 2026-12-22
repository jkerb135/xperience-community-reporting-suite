#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Commerce;
using CMS.DataEngine;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting;

namespace DancingGoat.Reporting.Docs;

// docs:start registrations-check
/// <summary>Checks the site's report registrations without starting the site.</summary>
public static class ReportRegistrationsCheck
{
    /// <summary>
    /// Reads every data source, widget and filter registration of the discoverable assemblies and runs each data source's
    /// <c>Describe</c>, exactly as the site does at startup. Needs no database.
    /// </summary>
    /// <exception cref="InvalidOperationException">When a registration or description is invalid; the message lists every problem.</exception>
    public static void Run() => new ServiceCollection().AddXperienceReporting();
}
// docs:end registrations-check

// docs:start query-check
/// <summary>Checks one answer of the New customers data source.</summary>
public static class NewCustomersSourceCheck
{
    /// <summary>Asks for January's new customers by week, as a Line view does. Reads the database.</summary>
    /// <param name="customers">Reads store customers.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <exception cref="InvalidOperationException">When a row isn't in the range, or the rows aren't in order.</exception>
    public static async Task Run(IInfoProvider<CustomerInfo> customers, CancellationToken cancellationToken)
    {
        var january = new ReportContext(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), new Dictionary<string, IReadOnlyList<string>>(), customerDataPlatform: false);
        var query = new ReportQuery(january, ReportQueryKind.Aggregate, [new ReportGrouping("Created", ReportGrain.Week)], ["Customers"], [],
            new ReportSort("Created", Descending: false), limit: 31);

        var answer = await new NewCustomersSource(customers).Query(query, cancellationToken);

        // January 1, 2026 is a Thursday, so the first week starts on December 29.
        var weeks = answer.Rows.Select(row => (DateOnly)row[0]!).ToList();
        if (weeks.Any(week => week < new DateOnly(2025, 12, 29) || week > january.To) || !weeks.SequenceEqual(weeks.Order()))
        {
            throw new InvalidOperationException("New customers answered with other weeks than January's, or out of order.");
        }
    }
}
// docs:end query-check
