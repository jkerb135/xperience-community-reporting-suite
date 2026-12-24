#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using DancingGoat.Reporting.Docs.Analytics;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting;

// docs:start website-sessions-registration
[assembly: RegisterReportDataSource<WebsiteSessionsSource>(
    "DancingGoat.WebsiteSessions",
    "Website sessions",
    Description = "This data source reports sessions and page views by channel, from the web analytics service.",
    IconName = Icons.Graph,
    CacheMinutes = 15)]
// docs:end website-sessions-registration

namespace DancingGoat.Reporting.Docs.Analytics;

// docs:start website-sessions-source
/// <summary>Website sessions from the analytics service. The numbers of single days add up, so the library groups them.</summary>
/// <param name="analytics">Reads the service.</param>
public sealed class WebsiteSessionsSource(AnalyticsClient analytics) : RowReportDataSource<DailySessions>
{
    /// <summary>Offers the day, the channel, sessions, page views and pages per session.</summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(RowReportDataSourceBuilder<DailySessions> source) => source
        .TimeDimension("Date", "Date", row => row.Date)
        .Dimension("Channel", "Channel", row => row.Channel)
        .Sum("Sessions", "Sessions", row => row.Sessions, ReportFormat.Number)
        .Sum("PageViews", "Page views", row => row.PageViews, ReportFormat.Number)
        .Measure("PagesPerSession", "Pages per session",
            rows => rows.Sum(row => row.Sessions) is var sessions and > 0 ? (decimal)rows.Sum(row => row.PageViews) / sessions : null,
            ReportFormat.Number, additive: false);

    /// <summary>Loads every page of the range's sessions. Calls the service.</summary>
    /// <param name="context">The range.</param>
    /// <param name="settings">The tile's settings; there are none.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>One row per day and channel; more than the limit when there are too many, which the library refuses.</returns>
    public override async Task<IEnumerable<DailySessions>> Load(ReportContext context, NoReportSettings settings, CancellationToken cancellationToken) =>
        await analytics.GetSessions(context.From, context.To, MaxRows, cancellationToken);
}
// docs:end website-sessions-source
