using System.Data;

using CMS;
using CMS.DataEngine;
using CMS.Membership;

using XperienceCommunity.Reporting.Data;

[assembly: RegisterObjectType(typeof(DraftInfo), DraftInfo.OBJECT_TYPE)]

namespace XperienceCommunity.Reporting.Data;

/// <summary>
/// One user's unsaved changes to a dashboard (<see cref="DashboardInfo"/>). Deleted with the dashboard and with the user.
/// </summary>
public class DraftInfo : AbstractInfo<DraftInfo, IInfoProvider<DraftInfo>>, IInfoWithId
{
    /// <summary>Object type identifier.</summary>
    public const string OBJECT_TYPE = "xperiencereporting.draft";

    /// <summary>Code name of the module class; its table name is this with the dot replaced by an underscore.</summary>
    public const string CLASS_NAME = "XperienceReporting.Draft";

    /// <summary>Type information; a child of <see cref="DashboardInfo"/>. Left out of continuous integration, because unsaved changes belong to one person on one environment.</summary>
    public static readonly ObjectTypeInfo TYPEINFO = new(
        typeof(IInfoProvider<DraftInfo>),
        OBJECT_TYPE,
        CLASS_NAME,
        nameof(DraftID),
        nameof(DraftLastModified),
        nameof(DraftGUID),
        null,
        null,
        null,
        nameof(DraftDashboardID),
        DashboardInfo.OBJECT_TYPE)
    {
        TouchCacheDependencies = true,
        SupportsInvalidation = true,
        SupportsCloning = false,
    };

    /// <summary>
    /// Tells Kentico that a draft belongs to a user, so it is deleted with the user. Changes the type for the whole process. Kentico
    /// keeps what it read of a type, so this comes before it starts.
    /// </summary>
    internal static void LinkToUsers() =>

        // Not part of TYPEINFO, because Kentico then reads the draft table whenever a user is deleted. On a site that only references
        // the library there is no such table, and no user could be deleted.
        TYPEINFO.DependsOn = [new ObjectDependency(nameof(DraftUserID), UserInfo.OBJECT_TYPE, ObjectDependencyEnum.Required)];

    /// <summary>Creates an empty draft.</summary>
    public DraftInfo()
        : base(TYPEINFO)
    {
    }

    /// <summary>Creates a draft from a data row.</summary>
    /// <param name="dr">The row holding the draft's columns.</param>
    public DraftInfo(DataRow dr)
        : base(TYPEINFO, dr)
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    [DatabaseField]
    public virtual int DraftID
    {
        get => GetIntegerValue(nameof(DraftID), 0);
        set => SetValue(nameof(DraftID), value);
    }

    /// <summary>Gets or sets the GUID that identifies the draft.</summary>
    [DatabaseField]
    public virtual Guid DraftGUID
    {
        get => GetGuidValue(nameof(DraftGUID), Guid.Empty);
        set => SetValue(nameof(DraftGUID), value);
    }

    /// <summary>Gets or sets the ID of the dashboard being edited.</summary>
    [DatabaseField]
    public virtual int DraftDashboardID
    {
        get => GetIntegerValue(nameof(DraftDashboardID), 0);
        set => SetValue(nameof(DraftDashboardID), value);
    }

    /// <summary>Gets or sets the ID of the user whose changes these are.</summary>
    [DatabaseField]
    public virtual int DraftUserID
    {
        get => GetIntegerValue(nameof(DraftUserID), 0);
        set => SetValue(nameof(DraftUserID), value);
    }

    /// <summary>Gets or sets the dashboard's tiles as they were saved when the changes began, as JSON.</summary>
    [DatabaseField]
    public virtual string DraftOriginal
    {
        get => GetStringValue(nameof(DraftOriginal), string.Empty);
        set => SetValue(nameof(DraftOriginal), value);
    }

    /// <summary>Gets or sets the tiles with the changes, as JSON.</summary>
    [DatabaseField]
    public virtual string DraftTiles
    {
        get => GetStringValue(nameof(DraftTiles), string.Empty);
        set => SetValue(nameof(DraftTiles), value);
    }

    /// <summary>Gets or sets the dashboard's views as they were saved when the changes began, as JSON; empty for none.</summary>
    [DatabaseField]
    public virtual string DraftOriginalViews
    {
        get => GetStringValue(nameof(DraftOriginalViews), string.Empty);
        set => SetValue(nameof(DraftOriginalViews), value, string.Empty);
    }

    /// <summary>Gets or sets the views with the changes, as JSON; empty for none.</summary>
    [DatabaseField]
    public virtual string DraftViews
    {
        get => GetStringValue(nameof(DraftViews), string.Empty);
        set => SetValue(nameof(DraftViews), value, string.Empty);
    }

    /// <summary>Gets or sets the dashboard's filters as they were saved when the changes began, as JSON; empty in a draft of an earlier version.</summary>
    [DatabaseField]
    public virtual string DraftOriginalFilters
    {
        get => GetStringValue(nameof(DraftOriginalFilters), string.Empty);
        set => SetValue(nameof(DraftOriginalFilters), value, string.Empty);
    }

    /// <summary>Gets or sets the filters with the changes, as JSON; empty in a draft of an earlier version.</summary>
    [DatabaseField]
    public virtual string DraftFilters
    {
        get => GetStringValue(nameof(DraftFilters), string.Empty);
        set => SetValue(nameof(DraftFilters), value, string.Empty);
    }

    /// <summary>Gets or sets when the last change was made.</summary>
    [DatabaseField]
    public virtual DateTime DraftLastModified
    {
        get => GetDateTimeValue(nameof(DraftLastModified), DateTime.MinValue);
        set => SetValue(nameof(DraftLastModified), value);
    }

    /// <summary>Deletes through the provider, which raises the object events.</summary>
    protected override void DeleteObject() => Provider.Delete(this);

    /// <summary>Saves through the provider, which fills the GUID and the last modified time when they are empty and raises the object events.</summary>
    protected override void SetObject() => Provider.Set(this);
}
