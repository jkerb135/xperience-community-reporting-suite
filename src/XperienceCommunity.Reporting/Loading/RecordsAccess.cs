using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Decides who may list the records behind a tile's numbers. That a dashboard shows them the tile isn't enough.</summary>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
internal sealed class RecordsAccess(CustomerDataPlatformDetector customerDataPlatform)
{
    /// <summary>Finds the permissions that name an application nobody registered, so nobody can ever list the records.</summary>
    /// <param name="components">The data sources and widgets.</param>
    /// <returns>Each data source or widget with the identifier it names.</returns>
    public static IEnumerable<(ReportComponentRegistration Component, string Application)> FindUnregistered(IEnumerable<ReportComponentRegistration> components) =>
        components.SelectMany(component => component.Records.Select(permission => permission.Application).OfType<string>().Distinct()
            .Where(application => !AdminApplications.IsRegistered(application))
            .Select(application => (component, application)));

    /// <summary>
    /// Tells whether a person may list the records: the data source or widget names a permission for it, and they have every one it names as well as
    /// View in every workspace and channel it reads.
    /// </summary>
    /// <param name="component">The data source or widget.</param>
    /// <param name="instance">Its instance, asked for the workspaces.</param>
    /// <param name="settings">The tile's settings; null for the defaults.</param>
    /// <param name="viewer">The person.</param>
    /// <param name="cancellationToken">Ends reading the workspaces.</param>
    /// <returns>True when they may; false whenever nothing says so.</returns>
    public async Task<bool> IsAllowed(ReportComponentRegistration component, object instance, object? settings, ReportViewer viewer, CancellationToken cancellationToken)
    {
        var needed = component.Records.Where(permission => permission.Availability.Includes(customerDataPlatform.IsEnabled)).ToList();
        if (needed.Count == 0 || viewer.HasApplicationPermission is not { } hasPermission)
        {
            return false;
        }

        var workspaces = await TileWorkspaces.Get(instance, settings, cancellationToken).WaitAsync(cancellationToken);
        foreach (var workspace in workspaces)
        {
            if (!await viewer.CanView(workspace))
            {
                return false;
            }
        }

        foreach (var permission in needed)
        {
            // Kentico grants an administrator every permission, also of an application that doesn't exist, so that is checked first.
            bool isAllowed = permission.Application is { } application
                ? AdminApplications.IsRegistered(application) && await hasPermission(application, permission.Permission, workspaces)
                : workspaces.Count > 0;
            if (!isAllowed)
            {
                return false;
            }
        }

        return true;
    }
}
