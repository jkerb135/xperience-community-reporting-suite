using System.Net;
using System.Text.Json;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportWidget<TextTileWidget>("Tests.Text", "Text", Permission = "Tests.Secret")]

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Text tiles: what they show, and that nothing on them behaves like data.</summary>
public class TextTileTests
{
    private const string Typed = "<script>alert(1)</script>\nSecond & last line";

    /// <summary>Creates dashboard 1 with a text tile, and one subscriber who chose a channel.</summary>
    /// <param name="text">The tile's text.</param>
    /// <param name="widget">The widget; the copy of it that the harness may load when not given.</param>
    /// <returns>The services.</returns>
    private static LoaderHarness WithText(string text, string widget = "Tests.Text")
    {
        var harness = EmailReportTests.WithDashboards();
        harness.Tiles.Add(1, widget: widget, properties: Stored(text));
        EmailReportTests.Subscribe(harness, 1, filters: new() { ["Tests.Channel"] = ["web"] });
        return harness;
    }

    /// <summary>Writes a tile's properties as they are stored.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The JSON.</returns>
    private static string Stored(string text) => JsonSerializer.Serialize(new { text });

    // Bugs: an editor's text runs as a script in a colleague's mail, arrives as one long line, or claims to be unfiltered data.
    [Fact]
    public async Task A_text_arrives_by_email_as_typed_with_its_line_breaks_and_no_filter_notes()
    {
        using var harness = WithText(Typed, TextTileWidget.Identifier);

        await harness.SendDue();

        var email = Assert.Single(harness.Emails.Queue);
        Assert.DoesNotContain("<script", email.Body);
        Assert.Contains(Typed, WebUtility.HtmlDecode(email.Body.Replace("<br>", "\n")));
        Assert.Contains(Typed, email.PlainTextBody.ReplaceLineEndings("\n"));
        Assert.DoesNotContain("Not filtered by", email.PlainTextBody);
    }

    // Bug: a tile somebody never wrote anything in breaks the dashboard, or a text gets lost or cut on the way to the browser.
    [Theory]
    [InlineData(Typed, 1, "Loaded")]
    [InlineData("  \n ", 1, "NeedsConfiguration")]
    [InlineData("a", TextResult.MaxLength, "Loaded")]
    [InlineData("a", TextResult.MaxLength + 1, "NeedsConfiguration")]
    public async Task A_text_loads_whole_or_not_at_all(string text, int times, string state)
    {
        string whole = string.Concat(Enumerable.Repeat(text, times));
        using var harness = WithText(whole);

        var outcome = await harness.Load(1);

        Assert.Equal(state, outcome.State.ToString());
        Assert.Equal(state == "Loaded" ? whole : null, (outcome.Result as TextResult)?.Text);
    }

    // Bug: exporting a text by its address gives a file of nothing.
    [Fact]
    public async Task A_text_cannot_be_exported()
    {
        using var harness = WithText(Typed);

        var export = await harness.Export("Tests.Secret", ReportingPermissions.Export);

        Assert.Null(export.Content);
        Assert.NotNull(export.Problem);
    }
}
