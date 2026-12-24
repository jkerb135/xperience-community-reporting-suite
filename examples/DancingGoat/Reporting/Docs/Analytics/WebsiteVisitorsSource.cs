#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using DancingGoat.Reporting.Docs.Analytics;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting;

[assembly: RegisterReportDataSource<WebsiteVisitorsSource>(
    "DancingGoat.WebsiteVisitors",
    "Website visitors",
    Description = "This data source reports the unique visitors of each channel, as the web analytics service counts them.",
    IconName = Icons.Personalisation,
    CacheMinutes = 15)]

namespace DancingGoat.Reporting.Docs.Analytics;

// docs:start website-visitors-source
/// <summary>
/// Unique visitors from the analytics service. A person who comes back on another day counts once per week or month, so the numbers of
/// single days don't add up, and the service counts each tile's groups itself.
/// </summary>
/// <param name="analytics">Reads the service.</param>
public sealed class WebsiteVisitorsSource(AnalyticsClient analytics) : ReportDataSource
{
    /// <summary>Offers the date, the channel and the number of unique visitors. The identifiers are the service's own field names.</summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(ReportDataSourceBuilder source) => source
        .TimeDimension("date", "Date")
        .Dimension("channel", "Channel")
        .Measure("visitors", "Visitors", ReportFormat.Number, additive: false, zeroWhenEmpty: true);

    /// <summary>Passes a tile's grouping, order and limit on to the service. Calls the service once.</summary>
    /// <param name="query">What the tile shows.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The groups the service counted.</returns>
    public override async Task<ReportRows> Query(ReportQuery query, CancellationToken cancellationToken)
    {
        // Only a grouping by the date has a grain; the service names it "day", "week" or "month".
        var groups = await analytics.GetVisitors(
            query.Context.From,
            query.Context.To,
            query.GroupBy.Select(group => group.Grain?.ToString().ToLowerInvariant() ?? group.Identifier),
            query.Sort is { } sort ? $"{(sort.Descending ? "-" : string.Empty)}{sort.Identifier}" : null,
            query.Limit,
            cancellationToken);

        return new ReportRows(query.ResultColumns, [.. groups.Select(group => (IReadOnlyList<object?>)[.. query.ResultColumns.Select(column => Value(group, column))])]);
    }

    /// <summary>Reads a result column from a group.</summary>
    /// <param name="group">The group.</param>
    /// <param name="column">The column: one of the described fields.</param>
    /// <returns>The value.</returns>
    private static object? Value(VisitorGroup group, string column) => column switch
    {
        "date" => group.Date,
        "channel" => group.Channel,
        _ => group.Visitors,
    };
}
// docs:end website-visitors-source
