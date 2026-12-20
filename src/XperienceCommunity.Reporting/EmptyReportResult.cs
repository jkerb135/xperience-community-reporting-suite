namespace XperienceCommunity.Reporting;

/// <summary>The no-data result of <see cref="ReportResult.Empty"/>.</summary>
/// <param name="message">Plain text shown on the tile.</param>
internal sealed class EmptyReportResult(string message) : ReportResult
{
    /// <summary>Gets the plain text shown on the tile.</summary>
    public string Message { get; } = message;

    /// <inheritdoc />
    internal override string? FindLimitProblem(int rangeDays) => null;
}
