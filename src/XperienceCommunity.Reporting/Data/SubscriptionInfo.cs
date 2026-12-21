using System.Data;

using CMS;
using CMS.DataEngine;
using CMS.Membership;

using XperienceCommunity.Reporting.Data;

[assembly: RegisterObjectType(typeof(SubscriptionInfo), SubscriptionInfo.OBJECT_TYPE)]

namespace XperienceCommunity.Reporting.Data;

/// <summary>
/// One user's wish to get a dashboard (<see cref="DashboardInfo"/>) by email on a schedule. Deleted with the dashboard and with the user.
/// </summary>
public class SubscriptionInfo : AbstractInfo<SubscriptionInfo, IInfoProvider<SubscriptionInfo>>, IInfoWithId
{
    /// <summary>Object type identifier.</summary>
    public const string OBJECT_TYPE = "xperiencereporting.subscription";

    /// <summary>Code name of the module class; its table name is this with the dot replaced by an underscore.</summary>
    public const string CLASS_NAME = "XperienceReporting.Subscription";

    /// <summary>Type information; a child of <see cref="DashboardInfo"/>. Left out of continuous integration, because people subscribe on one environment.</summary>
    public static readonly ObjectTypeInfo TYPEINFO = new(
        typeof(IInfoProvider<SubscriptionInfo>),
        OBJECT_TYPE,
        CLASS_NAME,
        nameof(SubscriptionID),
        nameof(SubscriptionLastModified),
        nameof(SubscriptionGUID),
        null,
        null,
        null,
        nameof(SubscriptionDashboardID),
        DashboardInfo.OBJECT_TYPE)
    {
        TouchCacheDependencies = true,
        SupportsInvalidation = true,
        SupportsCloning = false,
    };

    /// <summary>
    /// Tells Kentico that a subscription belongs to a user, so it is deleted with the user. Changes the type for the whole process. Kentico
    /// keeps what it read of a type, so this comes before it starts.
    /// </summary>
    internal static void LinkToUsers() =>

        // Not part of TYPEINFO, because Kentico then reads the subscription table whenever a user is deleted. On a site that only references
        // the library there is no such table, and no user could be deleted.
        TYPEINFO.DependsOn = [new ObjectDependency(nameof(SubscriptionUserID), UserInfo.OBJECT_TYPE, ObjectDependencyEnum.Required)];

    /// <summary>Creates an empty subscription.</summary>
    public SubscriptionInfo()
        : base(TYPEINFO)
    {
    }

    /// <summary>Creates a subscription from a data row.</summary>
    /// <param name="dr">The row holding the subscription's columns.</param>
    public SubscriptionInfo(DataRow dr)
        : base(TYPEINFO, dr)
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    [DatabaseField]
    public virtual int SubscriptionID
    {
        get => GetIntegerValue(nameof(SubscriptionID), 0);
        set => SetValue(nameof(SubscriptionID), value);
    }

    /// <summary>Gets or sets the GUID that identifies the subscription.</summary>
    [DatabaseField]
    public virtual Guid SubscriptionGUID
    {
        get => GetGuidValue(nameof(SubscriptionGUID), Guid.Empty);
        set => SetValue(nameof(SubscriptionGUID), value);
    }

    /// <summary>Gets or sets the ID of the dashboard to send.</summary>
    [DatabaseField]
    public virtual int SubscriptionDashboardID
    {
        get => GetIntegerValue(nameof(SubscriptionDashboardID), 0);
        set => SetValue(nameof(SubscriptionDashboardID), value);
    }

    /// <summary>Gets or sets the ID of the user who gets the email.</summary>
    [DatabaseField]
    public virtual int SubscriptionUserID
    {
        get => GetIntegerValue(nameof(SubscriptionUserID), 0);
        set => SetValue(nameof(SubscriptionUserID), value);
    }

    /// <summary>Gets or sets the ID of the user who added the subscription; 0 when the user subscribed themself. That user may no longer exist.</summary>
    [DatabaseField]
    public virtual int SubscriptionAddedByUserID
    {
        get => GetIntegerValue(nameof(SubscriptionAddedByUserID), 0);
        set => SetValue(nameof(SubscriptionAddedByUserID), value, 0);
    }

    /// <summary>Gets or sets how often the dashboard is sent: 0 every day, 1 every week, 2 every month.</summary>
    [DatabaseField]
    public virtual int SubscriptionFrequency
    {
        get => GetIntegerValue(nameof(SubscriptionFrequency), 0);
        set => SetValue(nameof(SubscriptionFrequency), value);
    }

    /// <summary>Gets or sets the weekday of a weekly report, 0 for Sunday to 6 for Saturday; other frequencies ignore it.</summary>
    [DatabaseField]
    public virtual int SubscriptionWeekday
    {
        get => GetIntegerValue(nameof(SubscriptionWeekday), 0);
        set => SetValue(nameof(SubscriptionWeekday), value);
    }

    /// <summary>Gets or sets the hour a report is due, 0 to 23, in the server's time zone.</summary>
    [DatabaseField]
    public virtual int SubscriptionHour
    {
        get => GetIntegerValue(nameof(SubscriptionHour), 0);
        set => SetValue(nameof(SubscriptionHour), value);
    }

    /// <summary>Gets or sets the JSON object of the chosen filter values by filter identifier; empty when nothing is filtered.</summary>
    [DatabaseField]
    public virtual string SubscriptionFilters
    {
        get => GetStringValue(nameof(SubscriptionFilters), string.Empty);
        set => SetValue(nameof(SubscriptionFilters), value, string.Empty);
    }

    /// <summary>Gets or sets when the last report that was sent, or skipped before subscribing, was due, in the server's time zone.</summary>
    [DatabaseField]
    public virtual DateTime SubscriptionLastDue
    {
        get => GetDateTimeValue(nameof(SubscriptionLastDue), DateTime.MinValue);
        set => SetValue(nameof(SubscriptionLastDue), value);
    }

    /// <summary>Gets or sets when the subscription was last changed by its user; set by the system on every save.</summary>
    [DatabaseField]
    public virtual DateTime SubscriptionLastModified
    {
        get => GetDateTimeValue(nameof(SubscriptionLastModified), DateTime.MinValue);
        set => SetValue(nameof(SubscriptionLastModified), value);
    }

    /// <summary>Deletes through the provider, which raises the object events.</summary>
    protected override void DeleteObject() => Provider.Delete(this);

    /// <summary>Saves through the provider, which fills the GUID and the last modified time when they are empty and raises the object events.</summary>
    protected override void SetObject() => Provider.Set(this);
}
