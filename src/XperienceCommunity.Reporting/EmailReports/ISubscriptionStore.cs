namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>The stored subscriptions to emailed dashboards.</summary>
internal interface ISubscriptionStore
{
    /// <summary>Lists every subscription.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The subscriptions.</returns>
    public Task<IReadOnlyList<Subscription>> List(CancellationToken cancellationToken);

    /// <summary>Finds a user's subscription to a dashboard.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="userId">The user's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The subscription; null when there is none.</returns>
    public Task<Subscription?> Find(int dashboardId, int userId, CancellationToken cancellationToken);

    /// <summary>Creates the subscription of its user to its dashboard, or replaces the one there is.</summary>
    /// <param name="subscription">The subscription; its ID is ignored.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when it is stored.</returns>
    public Task Save(Subscription subscription, CancellationToken cancellationToken);

    /// <summary>Deletes a user's subscription to a dashboard; does nothing when there is none.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="userId">The user's ID.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when it is gone.</returns>
    public Task Remove(int dashboardId, int userId, CancellationToken cancellationToken);

    /// <summary>Records that the report due at a moment is being sent. Of several calls for the same report, on any server, one succeeds.</summary>
    /// <param name="subscriptionId">The subscription's ID.</param>
    /// <param name="due">When the report was due.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>False when this report or a later one was already recorded, or the subscription is gone; then nothing may be sent.</returns>
    public Task<bool> TryClaim(int subscriptionId, DateTime due, CancellationToken cancellationToken);
}

/// <summary>A stored subscription.</summary>
/// <param name="Id">Its ID.</param>
/// <param name="DashboardId">The dashboard to send.</param>
/// <param name="UserId">The user who gets it.</param>
/// <param name="Schedule">When it is sent.</param>
/// <param name="Filters">The chosen filter values by filter identifier; a filter without one shows everything.</param>
/// <param name="LastDue">When the last report that was sent, or skipped before subscribing, was due.</param>
/// <param name="AddedBy">The user who added it; null when the user subscribed themself.</param>
internal sealed record Subscription(int Id, int DashboardId, int UserId, ReportSchedule Schedule, IReadOnlyDictionary<string, IReadOnlyList<string>> Filters, DateTime LastDue,
    int? AddedBy = null);
