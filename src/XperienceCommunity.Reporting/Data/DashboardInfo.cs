using System.Data;
using System.Text.Json;

using CMS;
using CMS.DataEngine;
using CMS.Workspaces;

using XperienceCommunity.Reporting.Data;
using XperienceCommunity.Reporting.Loading;

[assembly: RegisterObjectType(typeof(DashboardInfo), DashboardInfo.OBJECT_TYPE)]

namespace XperienceCommunity.Reporting.Data;

/// <summary>
/// A report dashboard, shared by every admin user who can open the Dashboards application or kept to the users of one workspace. Its tiles
/// are child objects (<see cref="TileInfo"/>) and are deleted with it.
/// </summary>
public class DashboardInfo : AbstractInfo<DashboardInfo, IInfoProvider<DashboardInfo>>, IInfoWithId
{
    /// <summary>Object type identifier.</summary>
    public const string OBJECT_TYPE = "xperiencereporting.dashboard";

    /// <summary>Code name of the module class; its table name is this with the dot replaced by an underscore.</summary>
    public const string CLASS_NAME = "XperienceReporting.Dashboard";

    /// <summary>Length of the code name column.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Length of the display name column.</summary>
    public const int DisplayNameMaxLength = 200;

    /// <summary>Date range, in days, a dashboard opens with unless it was set otherwise.</summary>
    public const int DefaultRangeDays = 30;

    /// <summary>Type information. Serialized by continuous integration with its tiles, because dashboards are configuration that moves between environments. The people who can see it are left out, because roles and users differ between environments.</summary>
    public static readonly ObjectTypeInfo TYPEINFO = new(
        typeof(IInfoProvider<DashboardInfo>),
        OBJECT_TYPE,
        CLASS_NAME,
        nameof(DashboardID),
        nameof(DashboardLastModified),
        nameof(DashboardGUID),
        nameof(DashboardName),
        nameof(DashboardDisplayName),
        null,
        null,
        null)
    {
        ContinuousIntegrationSettings = { Enabled = true },
        SerializationSettings = { ExcludedFieldNames = { nameof(DashboardRoles), nameof(DashboardUsers) } },
        LogEvents = true,
        TouchCacheDependencies = true,
        SupportsInvalidation = true,
        SupportsCloning = false,
    };

    /// <summary>
    /// Tells Kentico that dashboards belong to workspaces: it then stores the workspace by name in continuous integration and refuses to delete
    /// a workspace that has dashboards. Changes the type for the whole process. Kentico keeps what it read of a type, so this comes before it starts.
    /// </summary>
    internal static void LinkToWorkspaces()
    {
        // Not part of TYPEINFO, because Kentico then reads the dashboard table whenever a workspace is deleted. On a site that only references
        // the library there is no such table, and no workspace could be deleted.
        TYPEINFO.WorkspaceIDColumn = nameof(DashboardWorkspaceID);

        // Required, although a shared dashboard has no workspace: a restore on a site without the workspace then refuses the dashboard.
        // An optional reference would be restored empty, which shares the dashboard with everyone.
        TYPEINFO.DependsOn = [new ObjectDependency(nameof(DashboardWorkspaceID), WorkspaceInfo.OBJECT_TYPE, ObjectDependencyEnum.Required)];
    }

    /// <summary>Creates an empty dashboard.</summary>
    public DashboardInfo()
        : base(TYPEINFO)
    {
    }

    /// <summary>Creates a dashboard from a data row.</summary>
    /// <param name="dr">The row holding the dashboard's columns.</param>
    public DashboardInfo(DataRow dr)
        : base(TYPEINFO, dr)
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    [DatabaseField]
    public virtual int DashboardID
    {
        get => GetIntegerValue(nameof(DashboardID), 0);
        set => SetValue(nameof(DashboardID), value);
    }

    /// <summary>Gets or sets the GUID that identifies the dashboard across environments.</summary>
    [DatabaseField]
    public virtual Guid DashboardGUID
    {
        get => GetGuidValue(nameof(DashboardGUID), Guid.Empty);
        set => SetValue(nameof(DashboardGUID), value);
    }

    /// <summary>Gets or sets the unique code name (at most <see cref="NameMaxLength"/> characters).</summary>
    [DatabaseField]
    public virtual string DashboardName
    {
        get => GetStringValue(nameof(DashboardName), string.Empty);
        set => SetValue(nameof(DashboardName), value);
    }

    /// <summary>Gets or sets the name shown to admin users (at most <see cref="DisplayNameMaxLength"/> characters).</summary>
    [DatabaseField]
    public virtual string DashboardDisplayName
    {
        get => GetStringValue(nameof(DashboardDisplayName), string.Empty);
        set => SetValue(nameof(DashboardDisplayName), value);
    }

    /// <summary>Gets or sets the date range, in days, the dashboard opens with: 7, 30 or 90; <see cref="DefaultRangeDays"/> when not set.</summary>
    [DatabaseField]
    public virtual int DashboardDefaultRangeDays
    {
        get => GetIntegerValue(nameof(DashboardDefaultRangeDays), DefaultRangeDays);
        set => SetValue(nameof(DashboardDefaultRangeDays), value);
    }

    /// <summary>Gets or sets the ID of the workspace whose users can open the dashboard; 0, stored as null, when it is shared.</summary>
    [DatabaseField]
    public virtual int DashboardWorkspaceID
    {
        get => GetIntegerValue(nameof(DashboardWorkspaceID), 0);
        set => SetValue(nameof(DashboardWorkspaceID), value, 0);
    }

    /// <summary>Gets or sets whether only the roles and users can see the whole dashboard, besides administrators. False until somebody chooses.</summary>
    [DatabaseField]
    public virtual bool DashboardIsRestricted
    {
        get => GetBooleanValue(nameof(DashboardIsRestricted), false);
        set => SetValue(nameof(DashboardIsRestricted), value);
    }

    /// <summary>Gets or sets the JSON array of the IDs of the roles that can see the whole dashboard; empty for none.</summary>
    [DatabaseField]
    public virtual string DashboardRoles
    {
        get => GetStringValue(nameof(DashboardRoles), string.Empty);
        set => SetValue(nameof(DashboardRoles), value, string.Empty);
    }

    /// <summary>Gets or sets the JSON array of the IDs of the users who can see the whole dashboard; empty for none.</summary>
    [DatabaseField]
    public virtual string DashboardUsers
    {
        get => GetStringValue(nameof(DashboardUsers), string.Empty);
        set => SetValue(nameof(DashboardUsers), value, string.Empty);
    }

    /// <summary>
    /// Gets or sets the JSON array of the identifiers of the filters the dashboard has; "[]" for none. Empty text means that nobody chose: the site's
    /// next start then writes the filters its tiles read.
    /// </summary>
    [DatabaseField]
    public virtual string DashboardFilters
    {
        get => GetStringValue(nameof(DashboardFilters), string.Empty);
        set => SetValue(nameof(DashboardFilters), value, string.Empty);
    }

    /// <summary>Gets or sets whether selecting a chart item filters the dashboard also by a filter it doesn't have.</summary>
    [DatabaseField]
    public virtual bool DashboardFilterByAnyItem
    {
        get => GetBooleanValue(nameof(DashboardFilterByAnyItem), false);
        set => SetValue(nameof(DashboardFilterByAnyItem), value);
    }

    /// <summary>Gets or sets the values the dashboard opens with, as a JSON object of arrays by filter identifier; empty when every filter opens at "All".</summary>
    [DatabaseField]
    public virtual string DashboardFilterValues
    {
        get => GetStringValue(nameof(DashboardFilterValues), string.Empty);
        set => SetValue(nameof(DashboardFilterValues), value, string.Empty);
    }

    /// <summary>Gets or sets when the dashboard was last saved; set by the system on every save.</summary>
    [DatabaseField]
    public virtual DateTime DashboardLastModified
    {
        get => GetDateTimeValue(nameof(DashboardLastModified), DateTime.MinValue);
        set => SetValue(nameof(DashboardLastModified), value);
    }

    /// <summary>Sets who can see the whole dashboard; nothing is saved.</summary>
    /// <param name="audience">Who can.</param>
    internal void SetAudience(SheetAudience audience)
    {
        DashboardIsRestricted = audience.IsRestricted;
        DashboardRoles = JsonSerializer.Serialize(audience.Roles);
        DashboardUsers = JsonSerializer.Serialize(audience.Users);
    }

    /// <summary>Deletes through the provider, which raises the object events and deletes the dashboard's tiles.</summary>
    protected override void DeleteObject() => Provider.Delete(this);

    /// <summary>Saves through the provider, which fills the GUID and the last modified time when they are empty and raises the object events.</summary>
    protected override void SetObject() => Provider.Set(this);
}
