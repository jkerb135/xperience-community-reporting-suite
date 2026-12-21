using System.Text.Json;

using CMS.DataEngine;

using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>Reads and writes subscriptions through Kentico's info provider and records sent reports in their table.</summary>
/// <param name="subscriptions">The subscription provider.</param>
internal sealed class SubscriptionStore(IInfoProvider<SubscriptionInfo> subscriptions) : ISubscriptionStore
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Subscription>> List(CancellationToken cancellationToken) =>
        [.. (await subscriptions.Get().GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(Read)];

    /// <inheritdoc />
    public async Task<Subscription?> Find(int dashboardId, int userId, CancellationToken cancellationToken) =>
        await FindRow(dashboardId, userId, cancellationToken) is { } found ? Read(found) : null;

    /// <inheritdoc />
    public async Task Save(Subscription subscription, CancellationToken cancellationToken)
    {
        var row = await FindRow(subscription.DashboardId, subscription.UserId, cancellationToken) ?? new SubscriptionInfo
        {
            SubscriptionDashboardID = subscription.DashboardId,
            SubscriptionUserID = subscription.UserId,
        };
        row.SubscriptionFrequency = (int)subscription.Schedule.Frequency;
        row.SubscriptionWeekday = (int)subscription.Schedule.Weekday;
        row.SubscriptionHour = subscription.Schedule.Hour;
        row.SubscriptionFilters = subscription.Filters.Count == 0 ? string.Empty : JsonSerializer.Serialize(subscription.Filters);
        row.SubscriptionLastDue = subscription.LastDue;
        row.SubscriptionAddedByUserID = subscription.AddedBy ?? 0;
        await subscriptions.SetAsync(row, cancellationToken);
    }

    /// <inheritdoc />
    public async Task Remove(int dashboardId, int userId, CancellationToken cancellationToken)
    {
        if (await FindRow(dashboardId, userId, cancellationToken) is { } found)
        {
            await subscriptions.DeleteAsync(found, cancellationToken);
        }
    }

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

    /// <summary>Finds the row of a user's subscription to a dashboard.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="userId">The user's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The row; null when there is none.</returns>
    private async Task<SubscriptionInfo?> FindRow(int dashboardId, int userId, CancellationToken cancellationToken) =>
        (await subscriptions.Get()
            .WhereEquals(nameof(SubscriptionInfo.SubscriptionDashboardID), dashboardId)
            .WhereEquals(nameof(SubscriptionInfo.SubscriptionUserID), userId)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken)).FirstOrDefault();

    /// <summary>Turns a row into a subscription.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The subscription.</returns>
    private static Subscription Read(SubscriptionInfo row) => new(
        row.SubscriptionID,
        row.SubscriptionDashboardID,
        row.SubscriptionUserID,
        new ReportSchedule((ReportFrequency)row.SubscriptionFrequency, (DayOfWeek)row.SubscriptionWeekday, row.SubscriptionHour),
        row.SubscriptionFilters.Length == 0 ? new Dictionary<string, string?>() : JsonSerializer.Deserialize<Dictionary<string, string?>>(row.SubscriptionFilters)!,
        row.SubscriptionLastDue,
        row.SubscriptionAddedByUserID > 0 ? row.SubscriptionAddedByUserID : null);
}
