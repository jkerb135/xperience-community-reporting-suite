using System.Reflection;

using CMS.ContentEngine;
using CMS.Core;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;
using Kentico.Xperience.Admin.Headless.UIPages;
using Kentico.Xperience.Admin.Websites.UIPages;

namespace XperienceCommunity.Reporting.Admin;

/// <summary>Knows the applications registered in the administration, and those Kentico creates for each channel of a type.</summary>
internal static class AdminApplications
{
    /// <summary>The identifiers of the registered applications, read once from the discoverable assemblies.</summary>
    private static readonly Lazy<HashSet<string>> identifiers = new(() => AssemblyDiscoveryHelper.GetAssemblies(discoverableOnly: true)
        .SelectMany(assembly => assembly.GetCustomAttributes<UIApplicationAttribute>())
        .Select(application => application.Identifier)
        .ToHashSet(StringComparer.OrdinalIgnoreCase));

    /// <summary>The applications Kentico creates once per channel, each under this identifier with the channel's own ending, by the type of the channels.</summary>
    private static readonly Dictionary<string, ChannelType> channelApplications = new(StringComparer.OrdinalIgnoreCase)
    {
        [EmailChannelApplication.IDENTIFIER] = ChannelType.Email,
        [WebPagesApplication.IDENTIFIER] = ChannelType.Website,
        [HeadlessChannelApplication.IDENTIFIER] = ChannelType.Headless,
    };

    /// <summary>Tells whether an application is registered, or is one Kentico creates for each channel.</summary>
    /// <param name="identifier">Its identifier.</param>
    /// <returns>True when it is.</returns>
    public static bool IsRegistered(string identifier) => identifiers.Value.Contains(identifier) || ChannelTypeOf(identifier) is not null;

    /// <summary>Tells for which channels Kentico creates an application.</summary>
    /// <param name="identifier">The identifier, without the ending of a channel.</param>
    /// <returns>The type of the channels; null for any other application.</returns>
    public static ChannelType? ChannelTypeOf(string identifier) => channelApplications.TryGetValue(identifier, out var type) ? type : null;

    /// <summary>Gives the identifier an application is registered under.</summary>
    /// <param name="application">The application's class.</param>
    /// <returns>The identifier.</returns>
    /// <exception cref="InvalidOperationException">When the type isn't a registered application.</exception>
    public static string IdentifierOf(Type application) =>
        application.Assembly.GetCustomAttributes<UIApplicationAttribute>().FirstOrDefault(registered => registered.Type == application)?.Identifier
            ?? throw new InvalidOperationException($"{application} isn't registered as an application in its own assembly.");
}
