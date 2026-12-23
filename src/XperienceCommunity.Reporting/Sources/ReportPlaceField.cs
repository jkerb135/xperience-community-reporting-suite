namespace XperienceCommunity.Reporting.Sources;

/// <summary>What tells which workspace or channel a data source's row belongs to.</summary>
/// <param name="ApplicationType">The application whose workspaces it names; null for channels.</param>
/// <param name="Sql">The SQL expression of the ID; null for a row source.</param>
internal sealed record ReportPlaceField(Type? ApplicationType, string? Sql)
{
    /// <summary>Tells whether it names workspaces or channels like this one.</summary>
    /// <param name="place">The workspace or channel.</param>
    /// <returns>True when it does.</returns>
    public bool Covers(ReportWorkspace place) => ApplicationType is null ? place is ReportChannel : place is not ReportChannel && place.ApplicationType == ApplicationType;

    /// <summary>Gives the IDs a row may have.</summary>
    /// <param name="places">The workspaces and channels a person can view.</param>
    /// <returns>The IDs of those it names; maybe none.</returns>
    public List<int> Ids(IEnumerable<ReportWorkspace> places) => [.. places.Where(Covers).Select(place => place is ReportChannel channel ? channel.ChannelId : place.WorkspaceId)];
}
