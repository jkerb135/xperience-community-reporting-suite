using System.Diagnostics.CodeAnalysis;

using CMS.Helpers;

namespace XperienceCommunity.Reporting;

/// <summary>Gives the texts people read in the language of the current thread, which the admin sets to the user's, with English for what isn't translated.</summary>
internal static class ReportingText
{
    /// <summary>What the key of each of the library's texts starts with.</summary>
    internal const string Prefix = "xperiencecommunity.reporting.";

    /// <summary>Gives one of the library's texts.</summary>
    /// <param name="key">Its key in ReportingResources.resx, without <see cref="Prefix"/>.</param>
    /// <returns>The text.</returns>
    public static string Get(string key) => ResHelper.GetString(Prefix + key);

    /// <summary>Gives one of the library's texts with values in its placeholders.</summary>
    /// <param name="key">Its key in ReportingResources.resx, without <see cref="Prefix"/>.</param>
    /// <param name="values">The values of {0}, {1} and so on.</param>
    /// <returns>The text; the English one when a translation's placeholders don't match the values.</returns>
    public static string Get(string key, params object?[] values) => ResHelper.GetStringFormat(Prefix + key, values!);

    /// <summary>Replaces expressions such as <c>{$acme.reports.visits$}</c> in a name a developer registered.</summary>
    /// <param name="text">The name; plain text stays as it is.</param>
    /// <returns>The name to show, or null for null.</returns>
    [return: NotNullIfNotNull(nameof(text))]
    public static string? Resolve(string? text) => text is null ? null : ResHelper.LocalizeString(text);
}
