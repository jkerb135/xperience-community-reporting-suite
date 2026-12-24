using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.Admin.TileProperties;
using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Tests;

[assembly: RegisterReportWidget<RuledWidget>("Tests.Ruled", "Ruled", Permission = "Tests.Secret")]
[assembly: RegisterFormValidationRule(EvenLengthValidationRule.IDENTIFIER, typeof(EvenLengthValidationRule), "Even length")]

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Stored settings checked against Kentico's validation rules on load, and settings JSON round trips.</summary>
public class SettingsFormTests
{
    /// <summary>Stored settings that fail or pass the rules on <see cref="RuledProperties"/>, by the rule they test.</summary>
    public static TheoryData<string, RuledProperties, bool> RuleCases => new()
    {
        { "every rule passes", new RuledProperties(), true },
        { "required, empty", new RuledProperties { Form = null }, false },
        { "minimum, below", new RuledProperties { Minimum = 1 }, false },
        { "maximum, above", new RuledProperties { Minimum = 21 }, false },
        { "custom rule, failing", new RuledProperties { Code = "abc" }, false },
        { "hidden required field, empty", new RuledProperties { OnlyRepeat = false, Note = null }, true },
        { "shown required field, empty", new RuledProperties { OnlyRepeat = true, Note = null }, false },
    };

    // Bug: a rule added after a tile was configured isn't checked on load, or a hidden field's rule blocks a valid tile.
    [Theory]
    [MemberData(nameof(RuleCases))]
    public async Task Stored_settings_pass_only_when_every_visible_field_passes_its_rules(string rule, RuledProperties settings, bool passes)
    {
        using var harness = new LoaderHarness();
        using var scope = harness.Services.CreateScope();

        bool passed = await scope.ServiceProvider.GetRequiredService<TileSettingsRules>().Pass(settings, CancellationToken.None);

        Assert.True(passes == passed, rule);
    }

    // Bug: the properties dialog accepts a description longer than its column, or demands one.
    [Theory]
    [InlineData(0, true)]
    [InlineData(200, true)]
    [InlineData(201, false)]
    public async Task The_properties_dialog_takes_an_optional_description_of_up_to_200_characters(int length, bool passes)
    {
        var model = new TilePropertiesModel { TileDescription = length == 0 ? null : new string('a', length) };
        var items = await KenticoForms.Provider.GetFormItems(model, CancellationToken.None);
        var description = items.OfType<IFormComponent>().Single(field => field.Name == nameof(TilePropertiesModel.TileDescription));

        // Only this field's rules: the other fields of the dialog are filled in from the data source.
        foreach (var rule in description.ValidationRules)
        {
            await rule.Validate(description.GetObjectValue(), null!);
        }

        Assert.NotEmpty(description.ValidationRules);
        Assert.Equal(passes, description.ValidationRules.All(rule => rule.Result.IsValid));
    }

    // Bugs: the loader serves a tile whose stored settings fail a rule, or tells people who can't edit it to configure it or to try again.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_tile_whose_stored_settings_fail_a_rule_says_so_to_editors_and_readers(bool canUpdate)
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1, properties: """{"form":"contact-us","minimum":1}""", widget: "Tests.Ruled");
        harness.Tiles.Add(2, properties: """{"form":"contact-us","minimum":5}""", widget: "Tests.Ruled");

        var outcome = await harness.Load(tileId: 1, canUpdate: canUpdate);
        Assert.Equal(TileState.NeedsConfiguration, outcome.State);
        Assert.Equal(canUpdate, outcome.Message == TileOutcome.NeedsConfiguration.Message);
        Assert.NotEqual(TileOutcome.Error.Message, outcome.Message);
        Assert.Equal(TileState.Loaded, (await harness.Load(tileId: 2, canUpdate: canUpdate)).State);
    }

    // Bug: a setting whose choice no longer exists counts as valid, so the tile shows wrong numbers instead of asking to be configured.
    [Fact]
    public async Task A_setting_with_a_choice_that_no_longer_exists_is_invalid()
    {
        var items = await new ContentStatusOptions().GetSelectedItemsAsync(["Published", "Gone"], CancellationToken.None);

        Assert.Equal([true, false], items.Select(item => item.IsValid));
    }

    // Bug: a saved selection comes back empty or changed after the settings are stored as JSON.
    [Fact]
    public void Settings_values_of_the_selector_types_survive_a_round_trip_through_the_stored_json()
    {
        var saved = new SelectorProperties
        {
            FormId = 42,
            PageGuid = Guid.Parse("4c3c5b1e-8a5d-4f61-9e43-1c2b3a4d5e6f"),
            Name = "Žluťoučký kůň",
            Channels = [new ObjectRelatedItem { ObjectGuid = Guid.Parse("0b6e7a39-2f2c-4c1e-8f4f-5a7b9c0d1e2f"), ObjectCodeName = "dancing-goat" }],
            ChannelIds = [3, 7],
        };

        Assert.True(TileSettingsJson.TryRead(TileSettingsJson.Write(saved, typeof(SelectorProperties)), typeof(SelectorProperties), out object? read));
        var restored = Assert.IsType<SelectorProperties>(read);

        Assert.Equal(saved.FormId, restored.FormId);
        Assert.Equal(saved.PageGuid, restored.PageGuid);
        Assert.Equal(saved.Name, restored.Name);
        var channel = Assert.Single(restored.Channels);
        Assert.Equal(saved.Channels.Single().ObjectGuid, channel.ObjectGuid);
        Assert.Equal(saved.Channels.Single().ObjectCodeName, channel.ObjectCodeName);
        Assert.Equal(saved.ChannelIds, restored.ChannelIds);
    }
}

/// <summary>Settings with each kind of rule the load-time check must honor.</summary>
public sealed class RuledProperties : IReportWidgetProperties
{
    /// <summary>Gets or sets a required field.</summary>
    [TextInputComponent(Label = "Form", Order = 1)]
    [RequiredValidationRule]
    public string? Form { get; set; } = "contact-us";

    /// <summary>Gets or sets a number between 2 and 20.</summary>
    [NumberInputComponent(Label = "Minimum", Order = 2)]
    [MinimumIntegerValueValidationRule(2)]
    [MaximumIntegerValueValidationRule(20)]
    public int Minimum { get; set; } = 2;

    /// <summary>Gets or sets a field checked by a custom rule.</summary>
    [TextInputComponent(Label = "Code", Order = 3)]
    [EvenLengthValidationRule]
    public string? Code { get; set; } = "ab";

    /// <summary>Gets or sets whether <see cref="Note"/> shows.</summary>
    [CheckBoxComponent(Label = "Only repeat", Order = 4)]
    public bool OnlyRepeat { get; set; }

    /// <summary>Gets or sets a required field shown only while <see cref="OnlyRepeat"/> is checked.</summary>
    [TextInputComponent(Label = "Note", Order = 5)]
    [VisibleIfTrue(nameof(OnlyRepeat))]
    [RequiredValidationRule]
    public string? Note { get; set; }
}

/// <summary>A widget whose properties carry validation rules.</summary>
public sealed class RuledWidget : ReportWidget<RuledProperties>
{
    /// <inheritdoc />
    public override Task<ReportResult> Load(ReportContext context, RuledProperties properties, CancellationToken cancellationToken) =>
        Task.FromResult<ReportResult>(new KpiResult(1, null, ReportFormat.Number));
}

/// <summary>Assigns <see cref="EvenLengthValidationRule"/>.</summary>
public sealed class EvenLengthValidationRuleAttribute : ValidationRuleAttribute
{
}

/// <summary>A custom server-side rule: the text has an even number of characters.</summary>
[ValidationRuleAttribute(typeof(EvenLengthValidationRuleAttribute))]
public sealed class EvenLengthValidationRule : ValidationRule<EvenLengthValidationRuleProperties, string>
{
    /// <summary>The rule's identifier.</summary>
    internal const string IDENTIFIER = "Tests.EvenLength";

    /// <inheritdoc />
    public override Task<ValidationResult> Validate(string value, IFormFieldValueProvider formFieldValueProvider) =>
        string.IsNullOrEmpty(value) || value.Length % 2 == 0 ? ValidationResult.SuccessResult() : ValidationResult.FailResult("Use an even number of characters.");
}

/// <summary>The configuration of <see cref="EvenLengthValidationRule"/>; it has none.</summary>
public sealed class EvenLengthValidationRuleProperties : ValidationRuleProperties
{
    /// <inheritdoc />
    public override string GetDescriptionText(CMS.Core.ILocalizationService localizationService) => "Even length";
}

/// <summary>Settings holding each value type the example's selectors store.</summary>
public sealed class SelectorProperties
{
    /// <summary>Gets or sets an object ID.</summary>
    public int FormId { get; set; }

    /// <summary>Gets or sets a GUID.</summary>
    public Guid PageGuid { get; set; }

    /// <summary>Gets or sets a text.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets an object selector's selection.</summary>
    public IEnumerable<ObjectRelatedItem> Channels { get; set; } = [];

    /// <summary>Gets or sets an object ID selector's selection.</summary>
    public IEnumerable<int> ChannelIds { get; set; } = [];
}
