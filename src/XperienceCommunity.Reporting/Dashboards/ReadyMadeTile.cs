using XperienceCommunity.Reporting.Data;

namespace XperienceCommunity.Reporting;

/// <summary>
/// A tile the <b>Add tile</b> dialog offers with its choices already made, in <see cref="ReportingOptions.ReadyMadeTiles"/>. A tile added from it is
/// a copy that people can change; changing or removing the ready-made tile later leaves such tiles as they are.
/// </summary>
/// <param name="Identifier">Unique identifier among ready-made tiles, a valid code name, for example <c>Acme.MonthlyRevenue</c>.</param>
/// <param name="Group">The heading it is listed under, for example "Store".</param>
/// <param name="Title">The tile's title and its name in the dialog; at most <see cref="TileInfo.TitleMaxLength"/> characters.</param>
/// <param name="ComponentIdentifier">The identifier the data source or custom widget is registered under. Its permission decides who is offered the tile.</param>
public sealed record ReadyMadeTile(string Identifier, string Group, string Title, string ComponentIdentifier)
{
    /// <summary>Gets the title while Customer Data Platform is on, for example "New profiles"; null to use <see cref="Title"/>.</summary>
    public string? CustomerDataPlatformTitle { get; init; }

    /// <summary>Gets the plain text shown in the dialog and under the tile's title; null for none, at most <see cref="TileInfo.DescriptionMaxLength"/> characters.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the Kentico admin icon shown in the dialog, for example a constant of <c>Icons</c>; null for the component's.</summary>
    public string? IconName { get; init; }

    /// <summary>Gets how the tile shows its data; required for a data source, null for a custom widget.</summary>
    public ReportView? View { get; init; }

    /// <summary>
    /// Gets the data source's settings or the widget's properties, an instance of the component's own settings or properties class;
    /// null for its defaults.
    /// </summary>
    public object? Properties { get; init; }

    /// <summary>
    /// Gets the settings of the data source's extenders: at most one instance of each settings class of an
    /// <see cref="SqlReportDataSourceExtender{TSettings}"/>. Extenders without one here use their defaults.
    /// </summary>
    public IReadOnlyList<object> ExtenderProperties { get; init; } = [];

    /// <summary>Gets the width in grid columns; null for the component's default.</summary>
    public int? Width { get; init; }

    /// <summary>Gets the height in grid rows; null for the component's default.</summary>
    public int? Height { get; init; }

    /// <summary>Gives the title for the site's contact model.</summary>
    /// <param name="customerDataPlatform">Whether Customer Data Platform is on.</param>
    /// <returns>The title.</returns>
    internal string TitleFor(bool customerDataPlatform) =>
        ReportingText.Resolve(customerDataPlatform && !string.IsNullOrWhiteSpace(CustomerDataPlatformTitle) ? CustomerDataPlatformTitle : Title);
}
