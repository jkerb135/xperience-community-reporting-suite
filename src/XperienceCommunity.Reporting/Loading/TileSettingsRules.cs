using System.Runtime.CompilerServices;

using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.Forms.Internal;

using Microsoft.Extensions.DependencyInjection;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>
/// Checks stored settings against the Kentico validation rules on their class, as a saved form would be checked, so a rule added
/// after a tile was configured stops the tile from loading.
/// </summary>
/// <param name="services">Resolves Kentico's form item provider when a check runs.</param>
internal sealed class TileSettingsRules(IServiceProvider services)
{
    /// <summary>Checks all settings of a tile, stopping at the first rule that fails.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Cancels building the forms.</param>
    /// <returns>True when every rule of every visible field passes.</returns>
    public async Task<bool> Pass(TileSettings settings, CancellationToken cancellationToken)
    {
        foreach (object one in settings.All)
        {
            if (!await Pass(one, cancellationToken))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks stored settings, stopping at the first rule that fails.</summary>
    /// <param name="settings">The settings or properties as stored.</param>
    /// <param name="cancellationToken">Cancels building the form.</param>
    /// <returns>True when every rule of every visible field passes.</returns>
    public async Task<bool> Pass(object settings, CancellationToken cancellationToken) =>
        !await FindProblems(settings, cancellationToken).AnyAsync(cancellationToken);

    /// <summary>
    /// Builds the settings' form with Kentico's form engine and runs the server-side rules of every visible field. Hidden fields are
    /// skipped, as a form submission skips them.
    /// </summary>
    /// <param name="settings">The settings or properties as stored.</param>
    /// <param name="cancellationToken">Cancels building the form.</param>
    /// <returns>A description of each rule that fails, naming the setting and the rule; rules run one at a time as the result is read.</returns>
    public async IAsyncEnumerable<string> FindProblems(object settings, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);

        // Building the items also evaluates their visibility conditions against the settings' values.
        var items = await services.GetRequiredService<IFormItemCollectionProvider>().GetFormItems(settings, cancellationToken);
        var components = items.OfType<IFormComponent>().ToList();
        var values = new FieldValues(components);
        foreach (var component in components.Where(component => component.IsVisible()))
        {
            foreach (var rule in component.ValidationRules)
            {
                await rule.Validate(component.GetObjectValue(), values);
                if (!rule.Result.IsValid)
                {
                    yield return $"The setting '{component.Name}' fails {rule.GetType().Name}. {rule.Result.ErrorMessage ?? (await rule.GetClientProperties())?.ErrorMessage}".TrimEnd();
                }
            }
        }
    }

    /// <summary>The form's field values by field name, for rules that compare fields.</summary>
    /// <param name="components">The form's fields with their values.</param>
    private sealed class FieldValues(IEnumerable<IFormComponent> components) : IFormFieldValueProvider
    {
        /// <summary>Each field's value.</summary>
        private readonly Dictionary<string, object?> values = components.ToDictionary(component => component.Name, component => (object?)component.GetObjectValue(), StringComparer.OrdinalIgnoreCase);

        /// <inheritdoc />
        public bool TryGet<TValue>(string fieldName, out TValue value)
        {
            if (values.TryGetValue(fieldName, out object? stored) && stored is TValue typed)
            {
                value = typed;
                return true;
            }

            value = default!;
            return false;
        }
    }
}
