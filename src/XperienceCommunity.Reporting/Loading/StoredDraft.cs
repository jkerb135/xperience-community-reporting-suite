namespace XperienceCommunity.Reporting.Loading;

/// <summary>One person's unsaved changes to a dashboard.</summary>
/// <param name="Original">The dashboard's tiles as they were saved when the changes began, to notice what others saved since.</param>
/// <param name="Tiles">The tiles with the changes, in reading order. A tile the dashboard doesn't have yet has a negative ID.</param>
/// <param name="LastModified">When the last change was made, in the server's time zone.</param>
internal sealed record StoredDraft(IReadOnlyList<StoredTile> Original, IReadOnlyList<StoredTile> Tiles, DateTime LastModified);
