namespace XperienceCommunity.Reporting.Loading;

/// <summary>Reads and writes unsaved changes: at most one draft for each person and dashboard.</summary>
internal interface IDraftStore
{
    /// <summary>Reads a person's draft.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="userId">The person's ID.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The draft; null when there is none.</returns>
    public Task<StoredDraft?> Find(int dashboardId, int userId, CancellationToken cancellationToken);

    /// <summary>Stores a person's draft in place of the one there was.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="userId">The person's ID.</param>
    /// <param name="draft">The draft.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    public Task Save(int dashboardId, int userId, StoredDraft draft, CancellationToken cancellationToken);

    /// <summary>Deletes a person's draft; does nothing when there is none.</summary>
    /// <param name="dashboardId">The dashboard's ID.</param>
    /// <param name="userId">The person's ID.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    public Task Remove(int dashboardId, int userId, CancellationToken cancellationToken);
}
