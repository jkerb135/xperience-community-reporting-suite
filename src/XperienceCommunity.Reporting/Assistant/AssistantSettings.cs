using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.Forms.Internal;

using Microsoft.Extensions.DependencyInjection;

using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Assistant;

/// <summary>Describes the settings class of a data source or widget, and reads settings an assistant gives.</summary>
/// <param name="services">Resolves Kentico's form item provider and creates options providers.</param>
/// <param name="rules">Checks settings against the validation rules on their class.</param>
internal sealed class AssistantSettings(IServiceProvider services, TileSettingsRules rules)
{
    /// <summary>Most choices listed for one setting.</summary>
    internal const int MaxChoices = 100;

    /// <summary>
    /// Describes each setting. Runs the options providers of the class, which may read the database; one that fails leaves a note on its
    /// setting instead of the choices.
    /// </summary>
    /// <param name="settingsType">The settings or properties type.</param>
    /// <param name="cancellationToken">Cancels building the form and listing choices.</param>
    /// <returns>The settings in declaration order.</returns>
    public async Task<IReadOnlyList<AssistantSetting>> Describe(Type settingsType, CancellationToken cancellationToken)
    {
        object defaults = Activator.CreateInstance(settingsType)!;
        Dictionary<string, IFormComponent>? form = null;
        try
        {
            form = (await services.GetRequiredService<IFormItemCollectionProvider>().GetFormItems(defaults, cancellationToken))
                .OfType<IFormComponent>()
                .ToDictionary(component => component.Name, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Some form fields need the page they are shown on; the settings are still described without their form.
        }

        var settings = new List<AssistantSetting>();
        foreach (var field in TileSettingsJson.Fields(settingsType))
        {
            var component = form?.GetValueOrDefault((field.AttributeProvider as MemberInfo)?.Name ?? field.Name);
            var (choices, note) = form is null
                ? (null, "The choices can't be listed: the settings form can't be built outside the admin.")
                : await ListChoices(field, component, cancellationToken);
            settings.Add(new AssistantSetting(
                field.Name,
                ReportingText.Resolve(component?.Properties.Label),
                ReportingText.Resolve(component?.Properties.ExplanationText),
                field.PropertyType.ToString(),
                TileSettingsJson.Schema(field.PropertyType),
                TileSettingsJson.ToElement(field.Get!(defaults), field.PropertyType),
                component is not null && (component.Required || component.ValidationRules.Any(rule => rule is RequiredValidationRule)),
                choices,
                note,
                form is null || component?.Properties is ObjectSelectorPropertiesBase or DropDownProperties { DataProviderType: not null }
                    or GeneralSelectorPropertiesBase { DataProviderType: not null }));
        }

        return settings;
    }

    /// <summary>Describes each setting of several settings classes.</summary>
    /// <param name="settingsTypes">The settings types of a data source and its extenders, or the properties type of a widget.</param>
    /// <param name="cancellationToken">Cancels building the forms and listing choices.</param>
    /// <returns>The settings, class by class.</returns>
    public async Task<IReadOnlyList<AssistantSetting>> Describe(IEnumerable<Type> settingsTypes, CancellationToken cancellationToken)
    {
        var settings = new List<AssistantSetting>();
        foreach (var type in settingsTypes)
        {
            settings.AddRange(await Describe(type, cancellationToken));
        }

        return settings;
    }

    /// <summary>Reads settings strictly: an unknown name, a value of the wrong type and a failed validation rule are each a problem.</summary>
    /// <param name="json">The settings.</param>
    /// <param name="component">The data source or widget the settings are for.</param>
    /// <param name="cancellationToken">Cancels building the form the rules run on.</param>
    /// <returns>The settings, usable only without problems, and a description of each problem.</returns>
    public async Task<(TileSettings? Settings, IReadOnlyList<string> Problems)> Read(JsonElement json, ReportComponentRegistration component, CancellationToken cancellationToken)
    {
        if (json.ValueKind != JsonValueKind.Object)
        {
            return (null, ["The settings must be a JSON object."]);
        }

        var problems = new List<string>();
        var fields = component.SettingsTypes.SelectMany(type => TileSettingsJson.Fields(type).Select(field => (Type: type, field.Name, field.PropertyType))).ToList();
        foreach (var given in json.EnumerateObject())
        {
            var field = fields.Find(field => string.Equals(field.Name, given.Name, StringComparison.OrdinalIgnoreCase));
            if (field.Type is null)
            {
                problems.Add($"There is no setting '{given.Name}'. The settings are: {string.Join(", ", fields.Select(known => known.Name))}.");
            }
            else if (!TileSettingsJson.TryRead(JsonSerializer.Serialize(new Dictionary<string, JsonElement> { [field.Name] = given.Value }), field.Type, out _))
            {
                problems.Add($"The setting '{field.Name}' must be of type {field.PropertyType}.");
            }
        }

        if (problems.Count > 0)
        {
            return (null, problems);
        }

        if (!TileSettings.TryRead(json.GetRawText(), component, out var settings))
        {
            return (null, ["The settings can't be read."]);
        }

        try
        {
            foreach (object one in settings.All)
            {
                await foreach (string problem in rules.FindProblems(one, cancellationToken))
                {
                    problems.Add(problem);
                }
            }
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // An exception's text can hold stored data, so it isn't passed on.
            problems.Add("A validation rule of the settings failed to run.");
        }

        return (settings, problems);
    }

    /// <summary>Lists a setting's allowed values: the names of an enum, or what its drop-down, radio group or general selector offers.</summary>
    /// <param name="field">The setting.</param>
    /// <param name="component">Its form field; null when it has none.</param>
    /// <param name="cancellationToken">Cancels listing.</param>
    /// <returns>The choices, null for a free value; and why they are missing or incomplete, or null.</returns>
    private async Task<(IReadOnlyList<AssistantChoice>? Choices, string? Note)> ListChoices(JsonPropertyInfo field, IFormComponent? component,
        CancellationToken cancellationToken)
    {
        var type = Nullable.GetUnderlyingType(field.PropertyType) ?? field.PropertyType;
        if (type.IsEnum)
        {
            return ([.. Enum.GetValues(type).Cast<object>().Select(value => new AssistantChoice(TileSettingsJson.ToElement(value, type), value.ToString()))], null);
        }

        List<(string Value, string? Text)>? options;
        try
        {
            options = await ListOptions(component, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return (null, "The choices can't be listed: their provider failed outside the admin.");
        }

        if (options is not null)
        {
            return ([.. options.Take(MaxChoices).Select(option => new AssistantChoice(TileSettingsJson.ToElement(option.Value, typeof(string)), option.Text))],
                options.Count > MaxChoices ? $"Only the first {MaxChoices} choices are listed." : null);
        }

        // A value typed into these fields has no choices; any other field, such as an object selector, picks from something only the admin shows.
        return component is null or TextInputComponent or TextAreaComponent or CodeEditorComponent or RichTextEditorComponent or PasswordComponent or LinkComponent
            or NumberInputComponent or DecimalNumberInputComponent or CheckBoxComponent or DateInputComponent or DateTimeInputComponent
            ? (null, null)
            : (null, $"The choices can't be listed: {component.GetType().Name} picks them in the admin. The value is of type {field.PropertyType}.");
    }

    /// <summary>Asks a form field for its options; a paged provider is asked until there are more than <see cref="MaxChoices"/>.</summary>
    /// <param name="component">The form field, or null.</param>
    /// <param name="cancellationToken">Cancels listing.</param>
    /// <returns>The options; null when the field is of a kind that has no list of options.</returns>
    private async Task<List<(string Value, string? Text)>?> ListOptions(IFormComponent? component, CancellationToken cancellationToken)
    {
        if (component?.Properties is GeneralSelectorPropertiesBase { DataProviderType: { } providerType })
        {
            var provider = (IGeneralSelectorDataProvider)ActivatorUtilities.CreateInstance(services, providerType);
            var options = new List<(string Value, string? Text)>();
            for (int page = 0; options.Count <= MaxChoices; page++)
            {
                var items = await provider.GetItemsAsync(string.Empty, page, cancellationToken);
                int before = options.Count;
                options.AddRange(items.Items.Select(item => (item.Value, (string?)item.Text)));
                if (!items.NextPageAvailable || options.Count == before)
                {
                    break;
                }
            }

            return options;
        }

        // The client properties hold the options as the admin shows them, from the field's own provider or its text.
        return component?.Properties is DropDownProperties or RadioGroupProperties
            ? await component.GetClientProperties().WaitAsync(cancellationToken) switch
            {
                DropDownClientProperties dropDown => [.. dropDown.Options.Select(option => (option.Value, (string?)option.Text))],
                RadioGroupClientProperties radio => [.. radio.Options.Select(option => (option.Value, (string?)option.Label))],
                _ => null,
            }
            : null;
    }
}
