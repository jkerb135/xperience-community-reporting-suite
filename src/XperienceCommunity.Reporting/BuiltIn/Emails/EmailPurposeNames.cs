using CMS.EmailLibrary;

using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The purposes an email can have, by the names Kentico's administration shows.</summary>
internal sealed class EmailPurposeNames : IDropDownOptionsProvider
{
    /// <summary>The resource keys of the names by the value Kentico stores.</summary>
    private static readonly Dictionary<string, string> keys = new(StringComparer.OrdinalIgnoreCase)
    {
        [EmailPurposeOptions.REGULAR] = "sources.emails.purposes.regular",
        [EmailPurposeOptions.FORMAUTORESPONDER] = "sources.emails.purposes.formautoresponder",
        [EmailPurposeOptions.CONFIRMATION] = "sources.emails.purposes.confirmation",
        [EmailPurposeOptions.AUTOMATION] = "sources.emails.purposes.automation",
        [EmailPurposeOptions.COMMERCEORDERSTATUSCHANGE] = "sources.emails.purposes.orderstatuschange",
    };

    /// <summary>Gives the name of a purpose.</summary>
    /// <param name="purpose">The stored value.</param>
    /// <returns>The name, or the value itself for a purpose a later version of Kentico adds.</returns>
    public static string Of(string purpose) => keys.TryGetValue(purpose, out string? key) ? ReportingText.Get(key) : purpose;

    /// <summary>Gives one option per purpose.</summary>
    /// <returns>The options.</returns>
    public Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        Task.FromResult(keys.Select(purpose => new DropDownOptionItem { Value = purpose.Key, Text = ReportingText.Get(purpose.Value) }));
}
