using CMS.DataEngine;

using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>Reads subscriptions through Kentico's info provider and records sent reports in their table.</summary>
/// <param name="subscriptions">The subscription provider.</param>
internal sealed class SubscriptionStore(IInfoProvider<SubscriptionInfo> subscriptions) : ISubscriptionStore
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Subscription>> List(CancellationToken cancellationToken) =>
        [.. (await subscriptions.Get().GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(subscription => new Subscription(
                subscription.SubscriptionID,
                subscription.SubscriptionDashboardID,
                subscription.SubscriptionUserID,
                new ReportSchedule((ReportFrequency)subscription.SubscriptionFrequency, (DayOfWeek)subscription.SubscriptionWeekday, subscription.SubscriptionHour),
                subscription.SubscriptionLastDue))];

    /// <inheritdoc />
    public async Task<bool> TryClaim(int subscriptionId, DateTime due, CancellationToken cancellationToken)
    {
        // One statement, so two servers can't both find the report unsent.
        var written = await ConnectionHelper.ExecuteNonQueryAsync(
            $"""
            UPDATE [{ReportingModuleInstaller.TableName(SubscriptionInfo.CLASS_NAME)}]
            SET [{nameof(SubscriptionInfo.SubscriptionLastDue)}] = @Due
            WHERE [{nameof(SubscriptionInfo.SubscriptionID)}] = @ID AND [{nameof(SubscriptionInfo.SubscriptionLastDue)}] < @Due
            """,
            new QueryDataParameters { { "@ID", subscriptionId }, { "@Due", due } },
            QueryTypeEnum.SQLQuery,
            cancellationToken);
        return written == 1;
    }
}
