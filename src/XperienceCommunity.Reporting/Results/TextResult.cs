namespace XperienceCommunity.Reporting;

/// <summary>A text, shown with its line breaks. It is plain text: markup in it shows as typed.</summary>
/// <param name="text">The text; not blank, and at most <see cref="MaxLength"/> characters.</param>
public sealed class TextResult(string text) : ReportResult
{
    /// <summary>The most characters a text may have.</summary>
    public const int MaxLength = 10_000;

    /// <summary>Gets the text.</summary>
    public string Text { get; } = text;

    /// <inheritdoc />
    internal override string? FindLimitProblem(int rangeDays) =>
        string.IsNullOrWhiteSpace(Text) ? "The text is blank."
        : Text.Length > MaxLength ? $"The text has {Text.Length} characters; the most is {MaxLength}."
        : null;
}
