namespace XperienceCommunity.Reporting.Mcp;

/// <summary>Settings of the reporting MCP server, set through <c>AddXperienceReportingMcp</c>.</summary>
public sealed class ReportingMcpOptions
{
    /// <summary>The fewest characters <see cref="Secret"/> may have.</summary>
    public const int MinSecretLength = 32;

    /// <summary>
    /// Gets or sets the secret every request must send as <c>Authorization: Bearer</c>, at least <see cref="MinSecretLength"/> characters.
    /// Read it from configuration that is never committed, such as user secrets or an environment variable.
    /// </summary>
    public string? Secret { get; set; }
}
