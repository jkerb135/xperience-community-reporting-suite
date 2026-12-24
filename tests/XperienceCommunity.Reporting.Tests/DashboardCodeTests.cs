using CMS.Websites;

using Kentico.Xperience.Admin.Base.FormAnnotations;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.Assistant;
using XperienceCommunity.Reporting.Tests;
using XperienceCommunity.Reporting.Views;

[assembly: RegisterReportWidget<EverySettingWidget>("Tests.EverySetting", "Every setting", Permission = "Tests.Secret")]

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The C# written for a dashboard, against <c>GeneratedDashboard.cs</c>: such code, checked in so that the build compiles it.</summary>
public class DashboardCodeTests
{
    // Bug: a view, a setting or a character gets lost or changed on the way from the stored dashboard to the code.
    // After an intended change of the code's style, copy the actual text into GeneratedDashboard.cs and read the difference.
    [Fact]
    public async Task A_dashboard_created_from_generated_code_gives_the_same_code_again()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();
        var dashboard = TestsEveryViewDashboard.Create();
        await scope.ServiceProvider.GetRequiredService<DashboardProvisioner>().Ensure(dashboard, CancellationToken.None);

        var result = await scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>().GetCode(dashboard.CodeName, CancellationToken.None);

        Assert.Null(result!.Problems);
        Assert.Equal(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GeneratedDashboard.cs")), result.Code, ignoreLineEndingDifferences: true);
        Assert.All(Enum.GetValues<ReportViewKind>(), kind => Assert.Contains($"ReportView.{kind}(", result.Code, StringComparison.Ordinal));
    }

    // Bug: an assistant that copies a stacked chart saves it side by side, or a misspelled arrangement is saved as if it were right.
    [Fact]
    public async Task An_assistant_keeps_how_split_bars_are_arranged()
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();
        var functions = scope.ServiceProvider.GetRequiredService<ReportingAssistantFunctions>();
        static AssistantTile Tile(string? arrangement) => new()
        {
            Component = "Tests.Source",
            Title = "Tile",
            View = new AssistantView { Kind = "column", Measures = ["Count"], GroupBy = ["Country"], SplitBy = "Channel", TopN = 5, Arrangement = arrangement },
        };

        var saved = await functions.Save(new("Tests.Split", "Split", 30, null, [Tile("stacked"), Tile("stacked100"), Tile(null)]), replace: false, CancellationToken.None);
        var refused = await functions.Save(new("Tests.Refused", "Refused", 30, null, [Tile("piled")]), replace: false, CancellationToken.None);

        Assert.Null(saved.Problems);
        Assert.Equal(["stacked", "stacked100", "clustered"], (await functions.GetDashboard("Tests.Split", CancellationToken.None))!.Tiles!.Select(tile => tile.View!.Arrangement));
        Assert.Contains(refused.Problems!, problem => problem.Contains("stacked", StringComparison.Ordinal));
    }
}

/// <summary>A choice, for a setting with an enum.</summary>
public enum Shade
{
    /// <summary>The default.</summary>
    Light,

    /// <summary>Another value.</summary>
    Dark,
}

/// <summary>An object held by a setting.</summary>
public sealed class Threshold
{
    /// <summary>Gets or sets a number.</summary>
    public int Limit { get; set; }

    /// <summary>Gets or sets a text.</summary>
    public string? Label { get; set; }
}

/// <summary>An object a C# object initializer can't create.</summary>
/// <param name="Name">A text.</param>
public sealed record Fixed(string Name);

/// <summary>Settings of each kind the generated code writes in its own way.</summary>
public sealed class EverySettingProperties : IReportWidgetProperties
{
    /// <summary>Gets or sets IDs of this database.</summary>
    [ObjectIdSelectorComponent("cms.channel", Order = 1)]
    public IEnumerable<int> Channels { get; set; } = [];

    /// <summary>Gets or sets a number that is no ID.</summary>
    [NumberInputComponent(Order = 2)]
    public int Minimum { get; set; }

    /// <summary>Gets or sets pages.</summary>
    public IEnumerable<WebPageRelatedItem> Pages { get; set; } = [];

    /// <summary>Gets or sets a text.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Gets or sets a text whose default isn't null.</summary>
    public string? Cleared { get; set; } = "default";

    /// <summary>Gets or sets a setting that keeps its default.</summary>
    public string Untouched { get; set; } = "default";

    /// <summary>Gets or sets an amount.</summary>
    public decimal Amount { get; set; }

    /// <summary>Gets or sets a ratio.</summary>
    public double Ratio { get; set; }

    /// <summary>Gets or sets a choice.</summary>
    public Shade Shade { get; set; }

    /// <summary>Gets or sets objects.</summary>
    public List<Threshold> Thresholds { get; set; } = [];

    /// <summary>Gets or sets a value without a literal.</summary>
    public DateTime Since { get; set; }

    /// <summary>Gets or sets a collection without a collection expression.</summary>
    public Dictionary<string, int>? Weights { get; set; }

    /// <summary>Gets or sets an object without an object initializer.</summary>
    public Fixed? Fixed { get; set; }
}

/// <summary>A widget that only holds <see cref="EverySettingProperties"/>.</summary>
public sealed class EverySettingWidget : ReportWidget<EverySettingProperties>
{
    /// <inheritdoc />
    public override Task<ReportResult> Load(ReportContext context, EverySettingProperties properties, CancellationToken cancellationToken) =>
        Task.FromResult<ReportResult>(new KpiResult(1, null, ReportFormat.Number));
}
