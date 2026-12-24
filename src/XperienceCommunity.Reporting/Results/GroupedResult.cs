namespace XperienceCommunity.Reporting;

/// <summary>
/// Bars or columns that are split into parts: 1 to <see cref="MaxCategories"/> categories, each with a value for 1 to <see cref="MaxParts"/> parts. For one
/// value per bar, use <see cref="BreakdownResult"/>.
/// </summary>
/// <param name="categories">The bars or columns in display order.</param>
/// <param name="parts">The parts in the order of the legend; each has one value per category.</param>
/// <param name="format">How the values show; not <see cref="ReportFormat.Text"/>.</param>
/// <param name="arrangement">How the parts of a bar stand together.</param>
/// <param name="display"><see cref="BreakdownDisplay.Bar"/> or <see cref="BreakdownDisplay.Column"/>.</param>
public sealed class GroupedResult(IReadOnlyList<ReportCategory> categories, IReadOnlyList<ReportPart> parts, ReportFormat format,
    ReportArrangement arrangement = ReportArrangement.Clustered, BreakdownDisplay display = BreakdownDisplay.Bar) : ReportResult
{
    /// <summary>Most categories one result may hold.</summary>
    public const int MaxCategories = BreakdownResult.MaxRows;

    /// <summary>Most parts one result may hold.</summary>
    public const int MaxParts = SeriesResult.MaxSeries;

    /// <summary>Gets the bars or columns in display order.</summary>
    public IReadOnlyList<ReportCategory> Categories { get; } = categories;

    /// <summary>Gets the parts in the order of the legend.</summary>
    public IReadOnlyList<ReportPart> Parts { get; } = parts;

    /// <summary>Gets how the values show.</summary>
    public ReportFormat Format { get; } = format;

    /// <summary>Gets how the parts of a bar stand together.</summary>
    public ReportArrangement Arrangement { get; } = arrangement;

    /// <summary>Gets whether to draw bars or columns.</summary>
    public BreakdownDisplay Display { get; } = display;

    /// <summary>Gets or sets the period a category with a <see cref="ReportCategory.Day"/> stands for; a day by default.</summary>
    public ReportGrain Grain { get; init; }

    /// <summary>
    /// Gets or sets the identifier of the dashboard filter that the categories' <c>FilterValue</c> belong to; clicking a part of a category with a value
    /// sets that filter. Null for no links. The tile shows links only while the dashboard offers the filter and the component reads it.
    /// </summary>
    public string? Filter { get; init; }

    /// <summary>Gets or sets the identifier of the dashboard filter that the parts' <c>FilterValue</c> belong to, which the legend sets; null for no links.</summary>
    public string? PartFilter { get; init; }

    /// <summary>Gets whether the parts should be drawn as shares but can't, because a value is below 0.</summary>
    internal bool LacksShares => Arrangement == ReportArrangement.Stacked100 && Parts.Any(part => part.Values.Any(value => value < 0));

    /// <inheritdoc />
    internal override string? FindLimitProblem(int rangeDays)
    {
        if (FindValueFormatProblem(Format) is { } formatProblem)
        {
            return formatProblem;
        }

        if (Categories is not { Count: > 0 and <= MaxCategories } || Categories.Any(category => category?.Label is null))
        {
            return $"A grouped result needs 1 to {MaxCategories} categories, each with a label.";
        }

        if (Parts is not { Count: > 0 and <= MaxParts } || Parts.Any(part => part?.Name is null))
        {
            return $"A grouped result needs 1 to {MaxParts} parts, each with a name.";
        }

        if (Parts.Any(part => part.Values?.Count != Categories.Count || (part.RecordsKeys is { } keys && keys.Count != Categories.Count)))
        {
            return "A part of a grouped result doesn't have one value, or one records key, per category.";
        }

        return Display is not (BreakdownDisplay.Bar or BreakdownDisplay.Column) ? "A grouped result's display is not Bar or Column."
            : !Enum.IsDefined(Arrangement) ? "A grouped result's arrangement is not Clustered, Stacked or Stacked100."
            : LacksShares ? "A grouped result stacked to 100% has values below 0, which have no share of a total."
            : null;
    }
}
