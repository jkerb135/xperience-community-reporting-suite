using System.Text.Json.Serialization;

namespace XperienceCommunity.Reporting;

/// <summary>
/// What a widget's load returns: a <see cref="KpiResult"/>, <see cref="SeriesResult"/>, <see cref="BreakdownResult"/>, <see cref="GroupedResult"/>,
/// <see cref="TableResult"/>, <see cref="TextResult"/>, or <see cref="Empty"/>. The dashboard has one renderer per shape; widgets can't add shapes. Labels and cell
/// text are plain text, never markup.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "shape")]
[JsonDerivedType(typeof(KpiResult), "kpi")]
[JsonDerivedType(typeof(SeriesResult), "series")]
[JsonDerivedType(typeof(BreakdownResult), "breakdown")]
[JsonDerivedType(typeof(GroupedResult), "grouped")]
[JsonDerivedType(typeof(TableResult), "table")]
[JsonDerivedType(typeof(TextResult), "text")]
[JsonDerivedType(typeof(EmptyReportResult), "empty")]
public abstract class ReportResult
{
    /// <summary>Creates a result; only the shapes of this library derive from it.</summary>
    private protected ReportResult()
    {
    }

    /// <summary>Gives the no-data result, which the tile shows as a message.</summary>
    /// <param name="message">Plain text shown on the tile, for example "No contacts were created in this range."</param>
    /// <returns>The result.</returns>
    /// <exception cref="ArgumentException">When <paramref name="message"/> is null or blank.</exception>
    public static ReportResult Empty(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        return new EmptyReportResult(message);
    }

    /// <summary>Checks the result against its shape's limits after a widget returned it.</summary>
    /// <param name="rangeDays">Days in the loaded range, both ends included.</param>
    /// <returns>A description of the first problem, naming no data values; null when the result is within its limits.</returns>
    internal abstract string? FindLimitProblem(int rangeDays);

    /// <summary>Checks the format of a chart or KPI value, which can't be text.</summary>
    /// <param name="format">The format the widget gave.</param>
    /// <returns>A description of the problem, or null when the format is usable.</returns>
    private protected static string? FindValueFormatProblem(ReportFormat? format) => format switch
    {
        null => "The result has no format.",
        { Kind: ReportFormatKind.Text } => "Text format is for table columns only.",
        _ => null,
    };
}
