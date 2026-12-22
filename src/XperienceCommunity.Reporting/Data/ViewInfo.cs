using System.Data;

using CMS;
using CMS.DataEngine;

using XperienceCommunity.Reporting.Data;

[assembly: RegisterObjectType(typeof(ViewInfo), ViewInfo.OBJECT_TYPE)]

namespace XperienceCommunity.Reporting.Data;

/// <summary>
/// A selection of a dashboard's (<see cref="DashboardInfo"/>) tiles for some people, in an arrangement of its own. Deleted with the dashboard.
/// </summary>
public class ViewInfo : AbstractInfo<ViewInfo, IInfoProvider<ViewInfo>>, IInfoWithId
{
    /// <summary>Object type identifier.</summary>
    public const string OBJECT_TYPE = "xperiencereporting.view";

    /// <summary>Code name of the module class; its table name is this with the dot replaced by an underscore.</summary>
    public const string CLASS_NAME = "XperienceReporting.View";

    /// <summary>Length of the name column.</summary>
    public const int NameMaxLength = 200;

    /// <summary>
    /// Type information; a child of <see cref="DashboardInfo"/>, serialized by continuous integration with it. The people are left out, because
    /// roles and users differ between environments.
    /// </summary>
    public static readonly ObjectTypeInfo TYPEINFO = new(
        typeof(IInfoProvider<ViewInfo>),
        OBJECT_TYPE,
        CLASS_NAME,
        nameof(ViewID),
        nameof(ViewLastModified),
        nameof(ViewGUID),
        null,
        nameof(ViewName),
        null,
        nameof(ViewDashboardID),
        DashboardInfo.OBJECT_TYPE)
    {
        ContinuousIntegrationSettings = { Enabled = true },
        SerializationSettings = { ExcludedFieldNames = { nameof(ViewRoles), nameof(ViewUsers) } },
        LogEvents = true,
        TouchCacheDependencies = true,
        SupportsInvalidation = true,
        SupportsCloning = false,
    };

    /// <summary>Creates an empty view.</summary>
    public ViewInfo()
        : base(TYPEINFO)
    {
    }

    /// <summary>Creates a view from a data row.</summary>
    /// <param name="dr">The row holding the view's columns.</param>
    public ViewInfo(DataRow dr)
        : base(TYPEINFO, dr)
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    [DatabaseField]
    public virtual int ViewID
    {
        get => GetIntegerValue(nameof(ViewID), 0);
        set => SetValue(nameof(ViewID), value);
    }

    /// <summary>Gets or sets the GUID that identifies the view across environments.</summary>
    [DatabaseField]
    public virtual Guid ViewGUID
    {
        get => GetGuidValue(nameof(ViewGUID), Guid.Empty);
        set => SetValue(nameof(ViewGUID), value);
    }

    /// <summary>Gets or sets the ID of the dashboard.</summary>
    [DatabaseField]
    public virtual int ViewDashboardID
    {
        get => GetIntegerValue(nameof(ViewDashboardID), 0);
        set => SetValue(nameof(ViewDashboardID), value);
    }

    /// <summary>Gets or sets the name.</summary>
    [DatabaseField]
    public virtual string ViewName
    {
        get => GetStringValue(nameof(ViewName), string.Empty);
        set => SetValue(nameof(ViewName), value);
    }

    /// <summary>Gets or sets the place among the dashboard's views; someone with more than one starts on the lowest.</summary>
    [DatabaseField]
    public virtual int ViewOrder
    {
        get => GetIntegerValue(nameof(ViewOrder), 0);
        set => SetValue(nameof(ViewOrder), value);
    }

    /// <summary>Gets or sets the JSON array of the tiles, each by its GUID, with its place.</summary>
    [DatabaseField]
    public virtual string ViewTiles
    {
        get => GetStringValue(nameof(ViewTiles), string.Empty);
        set => SetValue(nameof(ViewTiles), value);
    }

    /// <summary>Gets or sets whether only the roles and users can see the view, besides administrators. True for one saved before there was a choice.</summary>
    [DatabaseField]
    public virtual bool ViewIsRestricted
    {
        get => GetBooleanValue(nameof(ViewIsRestricted), true);
        set => SetValue(nameof(ViewIsRestricted), value);
    }

    /// <summary>Gets or sets the JSON array of the IDs of the roles it is for; empty for none.</summary>
    [DatabaseField]
    public virtual string ViewRoles
    {
        get => GetStringValue(nameof(ViewRoles), string.Empty);
        set => SetValue(nameof(ViewRoles), value, string.Empty);
    }

    /// <summary>Gets or sets the JSON array of the IDs of the users it is for; empty for none.</summary>
    [DatabaseField]
    public virtual string ViewUsers
    {
        get => GetStringValue(nameof(ViewUsers), string.Empty);
        set => SetValue(nameof(ViewUsers), value, string.Empty);
    }

    /// <summary>Gets or sets the JSON object of the view's rules for dashboard filters by filter identifier, each with a mode and values; empty for none.</summary>
    [DatabaseField]
    public virtual string ViewFilters
    {
        get => GetStringValue(nameof(ViewFilters), string.Empty);
        set => SetValue(nameof(ViewFilters), value, string.Empty);
    }

    /// <summary>Gets or sets when the view was last saved; set by the system on every save.</summary>
    [DatabaseField]
    public virtual DateTime ViewLastModified
    {
        get => GetDateTimeValue(nameof(ViewLastModified), DateTime.MinValue);
        set => SetValue(nameof(ViewLastModified), value);
    }

    /// <summary>Deletes through the provider, which raises the object events.</summary>
    protected override void DeleteObject() => Provider.Delete(this);

    /// <summary>Saves through the provider, which fills the GUID and the last modified time when they are empty and raises the object events.</summary>
    protected override void SetObject() => Provider.Set(this);
}
