#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;

using CMS.Activities;
using CMS.DataEngine;
using CMS.DataEngine.Query;

using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting;

// docs:start page-visits-registration
[assembly: RegisterReportWidget<PageVisitsWidget>(
    "DancingGoat.PageVisits",
    "Page visits without test traffic",
    Description = "This tile counts the page visits of the range without the site's test traffic.",
    IconName = Icons.Eye,
    Permission = ReportingPermissions.MarketingData,
    CacheMinutes = 0)]
// docs:end page-visits-registration

namespace DancingGoat.Reporting.Docs;

// docs:start page-visits
/// <summary>Counts the page visits of the range without test traffic.</summary>
/// <param name="testTraffic">Applies the site's test traffic rule.</param>
/// <param name="activities">Reads activities.</param>
public sealed class PageVisitsWidget(TestTraffic testTraffic, IInfoProvider<ActivityInfo> activities) : ReportWidget
{
    /// <summary>Counts the visits. Reads the database.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The number of visits.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken)
    {
        var where = new WhereCondition()
            .WhereEquals(nameof(ActivityInfo.ActivityType), PredefinedActivityType.PAGE_VISIT)
            .WhereGreaterOrEquals(nameof(ActivityInfo.ActivityCreated), context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(nameof(ActivityInfo.ActivityCreated), context.To.AddDays(1).ToDateTime(TimeOnly.MinValue));
        await testTraffic.LeaveOut(where, nameof(ActivityInfo.ActivityID), cancellationToken);

        int count = await activities.Get().Where(where).GetCountAsync(cancellationToken);

        return new KpiResult(count, previousValue: null, ReportFormat.Number);
    }
}
// docs:end page-visits
