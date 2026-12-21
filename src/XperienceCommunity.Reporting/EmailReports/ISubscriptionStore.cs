namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>The stored subscriptions to emailed dashboards.</summary>
internal interface ISubscriptionStore
{
    /// <summary>Lists every subscription.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The subscriptions.</returns>
    Task<IReadOnlyList<Subscription>> List(CancellationToken cancellationToken);

    /// <summary>Records that the report due at a moment is being sent. Of several calls for the same report, on any server, one succeeds.</summary>
    /// <param name="subscriptionId">The subscription's ID.</param>
    /// <param name="due">When the report was due.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>False when this report or a later one was already recorded, or the subscription is gone; then nothing may be sent.</returns>
    Task<bool> TryClaim(int subscriptionId, DateTime due, CancellationToken cancellationToken);
}

/// <summary>A stored subscription.</summary>
/// <param name="Id">Its ID.</param>
/// <param name="DashboardId">The dashboard to send.</param>
/// <param name="UserId">The user who gets it.</param>
/// <param name="Schedule">When it is sent.</param>
/// <param name="LastDue">When the last report that was sent, or skipped before subscribing, was due.</param>
internal sealed record Subscription(int Id, int DashboardId, int UserId, ReportSchedule Schedule, DateTime LastDue);
