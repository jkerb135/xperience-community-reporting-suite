namespace XperienceCommunity.Reporting;

/// <summary>The no-data result of <see cref="ReportResult.Empty"/>.</summary>
/// <param name="message">Plain text shown on the tile.</param>
/// <param name="dependsOnRange">Whether a longer date range could have data, which the tile then suggests unless there is a hint.</param>
/// <param name="hint">Plain text shown under the message; null for none.</param>
internal sealed class EmptyReportResult(string message, bool dependsOnRange = false, string? hint = null) : ReportResult
{
    /// <summary>Gets the plain text shown on the tile.</summary>
    public string Message { get; } = message;

    /// <summary>Gets whether a longer date range could have data.</summary>
    public bool DependsOnRange { get; } = dependsOnRange;

    /// <summary>Gets the plain text shown under the message; null for none.</summary>
    public string? Hint { get; } = hint;

    /// <inheritdoc />
    internal override string? FindLimitProblem(int rangeDays) => null;
}
