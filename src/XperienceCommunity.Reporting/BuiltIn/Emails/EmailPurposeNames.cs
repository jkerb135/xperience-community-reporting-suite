using CMS.EmailLibrary;

using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The purposes an email can have, by the names Kentico's administration shows.</summary>
internal sealed class EmailPurposeNames : IDropDownOptionsProvider
{
    /// <summary>The names by the value Kentico stores.</summary>
    private static readonly Dictionary<string, string> names = new(StringComparer.OrdinalIgnoreCase)
    {
        [EmailPurposeOptions.REGULAR] = "Regular",
        [EmailPurposeOptions.FORMAUTORESPONDER] = "Form autoresponder",
        [EmailPurposeOptions.CONFIRMATION] = "Confirmation",
        [EmailPurposeOptions.AUTOMATION] = "Automation",
        [EmailPurposeOptions.COMMERCEORDERSTATUSCHANGE] = "Order status change",
    };

    /// <summary>Gives the name of a purpose.</summary>
    /// <param name="purpose">The stored value.</param>
    /// <returns>The name, or the value itself for a purpose a later version of Kentico adds.</returns>
    public static string Of(string purpose) => names.GetValueOrDefault(purpose, purpose);

    /// <summary>Gives one option per purpose.</summary>
    /// <returns>The options.</returns>
    public Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        Task.FromResult(names.Select(purpose => new DropDownOptionItem { Value = purpose.Key, Text = purpose.Value }));
}
