namespace XperienceCommunity.Reporting;

/// <summary>
/// A Kentico workspace a tile reads data from. The tile loads only for users with the View permission of the application in that workspace.
/// </summary>
/// <param name="ApplicationType">The workspace-scoped application that owns the data, for example Kentico's <c>FormsApplication</c>.</param>
/// <param name="WorkspaceId">The workspace's ID, for example a form's <c>FormWorkspaceID</c>.</param>
public sealed record ReportWorkspace(Type ApplicationType, int WorkspaceId);
