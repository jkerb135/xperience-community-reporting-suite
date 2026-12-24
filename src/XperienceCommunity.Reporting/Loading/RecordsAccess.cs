using CMS.ContentEngine;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Loading;

/// <summary>Decides who may see the single records of a tile, and which. That a dashboard shows them the tile isn't enough.</summary>
/// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
/// <param name="channels">Lists the channels of a type.</param>
internal sealed class RecordsAccess(CustomerDataPlatformDetector customerDataPlatform, IChannelAccess channels)
{
    /// <summary>Finds the permissions that name an application nobody registered, so nobody can ever list the records.</summary>
    /// <param name="components">The data sources and widgets.</param>
    /// <returns>Each data source or widget with the identifier it names.</returns>
    public static IEnumerable<(ReportComponentRegistration Component, string Application)> FindUnregistered(IEnumerable<ReportComponentRegistration> components) =>
        components.SelectMany(component => component.Records.Select(permission => permission.Application).OfType<string>().Distinct()
            .Where(application => !AdminApplications.IsRegistered(application))
            .Select(application => (component, application)));

    /// <summary>
    /// Finds which single records a person may see: in the Rows view, behind a number, and in an export. The data source or widget must name a permission
    /// for them, and the person needs every one it names. When the data source says which workspace or channel each row belongs to, they get the records
    /// of those where they have the permission and can view everything; otherwise they need that in every workspace and channel it reads.
    /// </summary>
    /// <param name="component">The data source or widget.</param>
    /// <param name="instance">Its instance, asked for the workspaces.</param>
    /// <param name="settings">The tile's settings; null for the defaults.</param>
    /// <param name="viewer">The person.</param>
    /// <param name="cancellationToken">Ends reading the workspaces.</param>
    /// <returns>What they may see; null for nothing, also whenever nothing says so.</returns>
    public async Task<RecordsScope?> Find(ReportComponentRegistration component, object instance, object? settings, ReportViewer viewer, CancellationToken cancellationToken)
    {
        var needed = PermissionsOf(component);
        if (needed.Count == 0 || viewer.HasApplicationPermission is not { } hasPermission)
        {
            return null;
        }

        var fields = component.Schema?.Places ?? [];
        var workspaces = await TileWorkspaces.Get(instance, settings, cancellationToken).WaitAsync(cancellationToken);
        var places = workspaces.Where(IsCovered).ToList();

        places.AddRange(await FindUnnamedChannels(component, workspaces));

        foreach (var workspace in workspaces.Where(workspace => !IsCovered(workspace)))
        {
            if (!await viewer.CanView(workspace))
            {
                return null;
            }
        }

        foreach (var permission in needed)
        {
            // Kentico grants an administrator every permission, also of an application that doesn't exist, so that is checked first.
            bool isAllowed = permission.Application is not { } application
                ? workspaces.Count > 0
                : AdminApplications.IsRegistered(application)
                    && (places.Exists(place => IsOf(place, application)) || await hasPermission(application, permission.Permission, workspaces));
            if (!isAllowed)
            {
                return null;
            }
        }

        if (fields.Count == 0)
        {
            return RecordsScope.Everything;
        }

        var visible = new List<ReportWorkspace>();
        foreach (var place in places)
        {
            if (await viewer.CanView(place) && await HasPermissions(place))
            {
                visible.Add(place);
            }
        }

        // A tile that reads no workspace or channel, such as one on a site without forms, has no records. That is no reason to say they are kept from the person.
        return places.Count == 0 ? new RecordsScope([])
            : visible.Count == 0 ? null
            : visible.Count == places.Count ? RecordsScope.Everything
            : new RecordsScope(visible);

        bool IsCovered(ReportWorkspace workspace) => fields.Any(field => field.Covers(workspace));

        // Tells whether the person has the permissions Kentico keeps for this one workspace or channel.
        async Task<bool> HasPermissions(ReportWorkspace place)
        {
            foreach (var permission in needed)
            {
                if (permission.Application is { } application && IsOf(place, application) && !await hasPermission(application, permission.Permission, [place]))
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>
    /// Finds the channels a data source reads without listing them. A source can name a channel application instead, because the list would also
    /// decide who may add the tile. Reads the site's channels.
    /// </summary>
    /// <param name="component">The data source or widget.</param>
    /// <param name="named">The workspaces and channels its tile names.</param>
    /// <returns>Every channel of the applications it names; none when its records belong to no channel, or the tile lists its channels.</returns>
    public async Task<IReadOnlyList<ReportWorkspace>> FindUnnamedChannels(ReportComponentRegistration component, IReadOnlyList<ReportWorkspace> named)
    {
        var found = new List<ReportWorkspace>();
        if (component.Schema?.Places.Any(field => field.ApplicationType is null) == true && !named.Any(place => place is ReportChannel))
        {
            foreach (var type in PermissionsOf(component).Select(permission => permission.Application).OfType<string>().Select(AdminApplications.ChannelTypeOf).OfType<ChannelType>().Distinct())
            {
                found.AddRange((await channels.GetChannels(type)).Select(id => new ReportChannel(id)));
            }
        }

        return found;
    }

    /// <summary>Gives the permissions the records of a data source or widget need with the site's contact model.</summary>
    /// <param name="component">The data source or widget.</param>
    /// <returns>The permissions; none when it names none.</returns>
    private List<RecordsPermissionAttribute> PermissionsOf(ReportComponentRegistration component) =>
        [.. component.Records.Where(permission => permission.Availability.Includes(customerDataPlatform.IsEnabled))];

    /// <summary>Tells whether Kentico keeps the permissions of an application for a workspace or channel by itself.</summary>
    /// <param name="place">The workspace or channel.</param>
    /// <param name="application">The application's identifier.</param>
    /// <returns>True when it does.</returns>
    private static bool IsOf(ReportWorkspace place, string application) => place is ReportChannel
        ? AdminApplications.ChannelTypeOf(application) is not null
        : string.Equals(AdminApplications.IdentifierOf(place.ApplicationType), application, StringComparison.OrdinalIgnoreCase);
}
