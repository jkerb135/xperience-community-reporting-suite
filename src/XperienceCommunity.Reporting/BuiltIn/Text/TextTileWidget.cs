using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportWidget<TextTileWidget>(
    TextTileWidget.Identifier,
    "{$xperiencecommunity.reporting.widgets.text.displayname$}",
    Description = "{$xperiencecommunity.reporting.widgets.text.description$}",
    IconName = Icons.Paragraph,
    CacheMinutes = 0,
    IsStatic = true)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>A text an editor writes, such as what a dashboard is for or how to read it.</summary>
internal sealed class TextTileWidget : ReportWidget<TextTileProperties>
{
    /// <summary>The identifier of the widget.</summary>
    public const string Identifier = "XperienceReporting.Text";

    /// <summary>Gives the text.</summary>
    /// <param name="context">Not used.</param>
    /// <param name="properties">The text.</param>
    /// <param name="cancellationToken">Not used.</param>
    /// <returns>The text, or a message while there is none.</returns>
    public override Task<ReportResult> Load(ReportContext context, TextTileProperties properties, CancellationToken cancellationToken) =>
        Task.FromResult(string.IsNullOrWhiteSpace(properties.Text) ? ReportResult.Empty(ReportingText.Get("widgets.text.empty")) : new TextResult(properties.Text));
}
