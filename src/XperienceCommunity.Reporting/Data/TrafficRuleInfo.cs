using System.Data;

using CMS;
using CMS.DataEngine;

using XperienceCommunity.Reporting.Data;

[assembly: RegisterObjectType(typeof(TrafficRuleInfo), TrafficRuleInfo.OBJECT_TYPE)]

namespace XperienceCommunity.Reporting.Data;

/// <summary>The site's rule for test traffic, whose activities the numbers leave out. There is at most one, named <see cref="OnlyName"/>.</summary>
public class TrafficRuleInfo : AbstractInfo<TrafficRuleInfo, IInfoProvider<TrafficRuleInfo>>, IInfoWithId, IInfoWithName
{
    /// <summary>Object type identifier.</summary>
    public const string OBJECT_TYPE = "xperiencereporting.trafficrule";

    /// <summary>Code name of the module class; its table name is this with the dot replaced by an underscore.</summary>
    public const string CLASS_NAME = "XperienceReporting.TrafficRule";

    /// <summary>The code name of the one rule, the same on every environment, so that continuous integration updates it instead of adding another.</summary>
    public const string OnlyName = "TestTraffic";

    /// <summary>Length of the code name column.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Type information; serialized by continuous integration.</summary>
    public static readonly ObjectTypeInfo TYPEINFO = new(
        typeof(IInfoProvider<TrafficRuleInfo>),
        OBJECT_TYPE,
        CLASS_NAME,
        nameof(TrafficRuleID),
        nameof(TrafficRuleLastModified),
        nameof(TrafficRuleGUID),
        nameof(TrafficRuleName),
        null,
        null,
        null,
        null)
    {
        ContinuousIntegrationSettings = { Enabled = true },
        LogEvents = true,
        TouchCacheDependencies = true,
        SupportsInvalidation = true,
        SupportsCloning = false,
    };

    /// <summary>Creates an empty rule.</summary>
    public TrafficRuleInfo()
        : base(TYPEINFO)
    {
    }

    /// <summary>Creates a rule from a data row.</summary>
    /// <param name="dr">The row holding the rule's columns.</param>
    public TrafficRuleInfo(DataRow dr)
        : base(TYPEINFO, dr)
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    [DatabaseField]
    public virtual int TrafficRuleID
    {
        get => GetIntegerValue(nameof(TrafficRuleID), 0);
        set => SetValue(nameof(TrafficRuleID), value);
    }

    /// <summary>Gets or sets the GUID.</summary>
    [DatabaseField]
    public virtual Guid TrafficRuleGUID
    {
        get => GetGuidValue(nameof(TrafficRuleGUID), Guid.Empty);
        set => SetValue(nameof(TrafficRuleGUID), value);
    }

    /// <summary>Gets or sets the code name.</summary>
    [DatabaseField]
    public virtual string TrafficRuleName
    {
        get => GetStringValue(nameof(TrafficRuleName), string.Empty);
        set => SetValue(nameof(TrafficRuleName), value);
    }

    /// <summary>Gets or sets the JSON of the groups of conditions; empty to leave nothing out.</summary>
    [DatabaseField]
    public virtual string TrafficRuleConditions
    {
        get => GetStringValue(nameof(TrafficRuleConditions), string.Empty);
        set => SetValue(nameof(TrafficRuleConditions), value, string.Empty);
    }

    /// <summary>Gets or sets when the rule was last saved; set by the system on every save.</summary>
    [DatabaseField]
    public virtual DateTime TrafficRuleLastModified
    {
        get => GetDateTimeValue(nameof(TrafficRuleLastModified), DateTime.MinValue);
        set => SetValue(nameof(TrafficRuleLastModified), value);
    }

    /// <summary>Deletes through the provider, which raises the object events.</summary>
    protected override void DeleteObject() => Provider.Delete(this);

    /// <summary>Saves through the provider, which fills the GUID and the last modified time when they are empty and raises the object events.</summary>
    protected override void SetObject() => Provider.Set(this);
}
