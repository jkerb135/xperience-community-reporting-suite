using Kentico.Xperience.Admin.Base.Forms;

namespace XperienceCommunity.Reporting.Admin.TileProperties;

/// <summary>Shows a field of the properties dialog only while a test on other fields' values passes.</summary>
/// <param name="dependsOn">The fields the test reads; the form asks the server again when one of them changes.</param>
/// <param name="test">Tells from the form's values whether the field shows.</param>
internal sealed class TileFieldCondition(IReadOnlyList<string> dependsOn, Func<IFormFieldValueProvider, bool> test) : VisibilityCondition
{
    /// <inheritdoc />
    public override IEnumerable<string> DependsOnFields => dependsOn;

    /// <inheritdoc />
    public override bool Evaluate(IFormFieldValueProvider formFieldValueProvider) => test(formFieldValueProvider);
}
