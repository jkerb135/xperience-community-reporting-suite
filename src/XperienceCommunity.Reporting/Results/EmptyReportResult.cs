using XperienceCommunity.Reporting.Views;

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

    /// <summary>
    /// Gets whether there is data that the chosen chart can't show, such as more periods than it holds. The message and the hint are then the library's own.
    /// </summary>
    public bool HasData { get; init; }

    /// <summary>Gets what an assistant is told: the library's own words, because a widget's message could hold data.</summary>
    public string ForAssistants => HasData ? $"{Message} {Hint}" : ReportViews.NoDataMessage;

    /// <inheritdoc />
    internal override string? FindLimitProblem(int rangeDays) => null;
}
