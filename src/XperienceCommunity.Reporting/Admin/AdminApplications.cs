using System.Reflection;

using CMS.Core;

using Kentico.Xperience.Admin.Base;

namespace XperienceCommunity.Reporting.Admin;

/// <summary>Knows the applications registered in the administration. Those Kentico creates for each channel aren't among them.</summary>
internal static class AdminApplications
{
    /// <summary>The identifiers of the registered applications, read once from the discoverable assemblies.</summary>
    private static readonly Lazy<HashSet<string>> identifiers = new(() => AssemblyDiscoveryHelper.GetAssemblies(discoverableOnly: true)
        .SelectMany(assembly => assembly.GetCustomAttributes<UIApplicationAttribute>())
        .Select(application => application.Identifier)
        .ToHashSet(StringComparer.OrdinalIgnoreCase));

    /// <summary>Tells whether an application is registered.</summary>
    /// <param name="identifier">Its identifier.</param>
    /// <returns>True when it is.</returns>
    public static bool IsRegistered(string identifier) => identifiers.Value.Contains(identifier);

    /// <summary>Gives the identifier an application is registered under.</summary>
    /// <param name="application">The application's class.</param>
    /// <returns>The identifier.</returns>
    /// <exception cref="InvalidOperationException">When the type isn't a registered application.</exception>
    public static string IdentifierOf(Type application) =>
        application.Assembly.GetCustomAttributes<UIApplicationAttribute>().FirstOrDefault(registered => registered.Type == application)?.Identifier
            ?? throw new InvalidOperationException($"{application} isn't registered as an application in its own assembly.");
}
