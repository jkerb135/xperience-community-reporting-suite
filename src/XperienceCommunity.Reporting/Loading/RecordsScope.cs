namespace XperienceCommunity.Reporting.Loading;

/// <summary>Which single records of a tile a person may see.</summary>
/// <param name="Visible">The workspaces and channels whose records they may see; null for all of them, empty when the tile reads none.</param>
internal sealed record RecordsScope(IReadOnlyList<ReportWorkspace>? Visible)
{
    /// <summary>Gets the scope of someone who may see every record.</summary>
    public static RecordsScope Everything { get; } = new((IReadOnlyList<ReportWorkspace>?)null);

    /// <summary>Gets a text that is the same only for people who may see the same records, for the cache.</summary>
    public string Key => Visible is null ? string.Empty
        : $"[{string.Join(',', Visible.Select(place => place is ReportChannel channel ? $"c{channel.ChannelId}" : $"{place.ApplicationType.FullName}{place.WorkspaceId}").Order(StringComparer.Ordinal))}]";
}
