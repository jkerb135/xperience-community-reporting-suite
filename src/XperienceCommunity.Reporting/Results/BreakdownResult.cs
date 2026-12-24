namespace XperienceCommunity.Reporting;

/// <summary>
/// Labeled values shown as a chart: up to <see cref="MaxRows"/> bars, columns or slices, up to <see cref="MaxMapRows"/> map rows, or
/// <see cref="MinFunnelSteps"/> to <see cref="MaxFunnelSteps"/> funnel steps that aren't negative.
/// </summary>
/// <param name="rows">The values in display order.</param>
/// <param name="format">How the values show; not <see cref="ReportFormat.Text"/>.</param>
/// <param name="display">The chart to draw.</param>
public sealed class BreakdownResult(IReadOnlyList<ReportBreakdownRow> rows, ReportFormat format, BreakdownDisplay display = BreakdownDisplay.Bar) : ReportResult
{
    /// <summary>Most rows one result may hold.</summary>
    public const int MaxRows = 50;

    /// <summary>Most rows a map may hold: every country, and the rows listed under the map.</summary>
    public const int MaxMapRows = 300;

    /// <summary>Fewest steps of a funnel.</summary>
    public const int MinFunnelSteps = 2;

    /// <summary>Most steps of a funnel.</summary>
    public const int MaxFunnelSteps = 8;

    /// <summary>Gets the values in display order.</summary>
    public IReadOnlyList<ReportBreakdownRow> Rows { get; } = rows;

    /// <summary>Gets how the values show.</summary>
    public ReportFormat Format { get; } = format;

    /// <summary>Gets the chart to draw.</summary>
    public BreakdownDisplay Display { get; } = display;

    /// <summary>
    /// Gets or sets the whole that a donut's slices are shares of: the sum of the rows, or more when a tile leaves out groups past its top N. Null for
    /// other charts. Set it when your rows leave something out, or to null when their values don't add up, such as averages and unique counts; the donut
    /// then shows no total and no shares.
    /// </summary>
    public decimal? Total { get; init; } = display == BreakdownDisplay.Donut ? rows?.Sum(row => row?.Value ?? 0) : null;

    /// <summary>Gets or sets the period a row with a <see cref="ReportBreakdownRow.Day"/> stands for; a day by default.</summary>
    public ReportGrain Grain { get; init; }

    /// <summary>
    /// Gets or sets the identifier of the dashboard filter that the rows' <c>FilterValue</c> belong to; clicking an item with a value sets that
    /// filter. Null for no links. The tile shows links only while the dashboard offers the filter and the component reads it.
    /// </summary>
    public string? Filter { get; init; }

    /// <inheritdoc />
    internal override string? FindLimitProblem(int rangeDays)
    {
        if (FindValueFormatProblem(Format) is { } formatProblem)
        {
            return formatProblem;
        }

        if (Rows is null || Rows.Any(row => row?.Label is null))
        {
            return "A breakdown row has no label.";
        }

        return Display switch
        {
            BreakdownDisplay.Map when Rows.Count > MaxMapRows => $"A map holds at most {MaxMapRows} rows.",
            BreakdownDisplay.Map when Rows.Any(row => row.CountryCode is { } code && !IsCountryCode(code)) => "A map row's country code is not two letters A to Z.",
            BreakdownDisplay.Funnel when Rows.Count is < MinFunnelSteps or > MaxFunnelSteps => $"A funnel has {MinFunnelSteps} to {MaxFunnelSteps} steps.",
            BreakdownDisplay.Funnel when Rows.Any(row => row.Value < 0) => "A funnel step's value is negative.",
            BreakdownDisplay.Bar or BreakdownDisplay.Column or BreakdownDisplay.Donut when Rows.Count > MaxRows => $"A breakdown result holds at most {MaxRows} rows.",
            BreakdownDisplay.Bar or BreakdownDisplay.Column or BreakdownDisplay.Donut or BreakdownDisplay.Map or BreakdownDisplay.Funnel => null,
            _ => "The breakdown's display is not Bar, Column, Donut, Map or Funnel.",
        };
    }

    /// <summary>Tells whether a text is an ISO 3166-1 two-letter code as maps name countries: two capital letters A to Z.</summary>
    /// <param name="code">The text.</param>
    /// <returns>Whether it is such a code.</returns>
    internal static bool IsCountryCode(string code) => code is [>= 'A' and <= 'Z', >= 'A' and <= 'Z'];
}
