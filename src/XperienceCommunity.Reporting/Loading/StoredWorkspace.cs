namespace XperienceCommunity.Reporting.Loading;

/// <summary>A Kentico workspace a dashboard can belong to.</summary>
/// <param name="Id">The workspace's ID.</param>
/// <param name="CodeName">The code name.</param>
/// <param name="DisplayName">The name shown to admin users.</param>
internal sealed record StoredWorkspace(int Id, string CodeName, string DisplayName);
