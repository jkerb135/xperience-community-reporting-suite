namespace XperienceCommunity.Reporting;

/// <summary>
/// The filters that come with the library, for a data source's or widget's <see cref="RegisterReportComponentAttribute.Filters"/>. A dashboard shows
/// one list of choices for all its tiles that name the same filter.
/// </summary>
public static class ReportingFilters
{
    /// <summary>The country of a contact; the value is the code name of a Kentico country.</summary>
    public const string Country = "XperienceReporting.Country";

    /// <summary>The state of a contact; the value is the code name of a Kentico state.</summary>
    public const string State = "XperienceReporting.State";

    /// <summary>The channel something happened on; the value is the channel's code name.</summary>
    public const string Channel = "XperienceReporting.Channel";

    /// <summary>A Form Builder form; the value is the form's code name. Offers only the forms of workspaces the person may view.</summary>
    public const string Form = "XperienceReporting.Form";

    /// <summary>The type of an activity; the value is its code name. No filter class is registered for it or the filters below: a dimension offers each to dashboards.</summary>
    public const string ActivityType = "XperienceReporting.ActivityType";

    /// <summary>The page of an activity; the value is the page's GUID, or the address of an activity without an existing page.</summary>
    public const string Page = "XperienceReporting.Page";

    /// <summary>The site a visitor came from; the value is its domain.</summary>
    public const string ReferringSite = "XperienceReporting.ReferringSite";

    /// <summary>The site an activity happened on; the value is its domain. An activity without an address, such as a click in an email, has none.</summary>
    public const string VisitedSite = "XperienceReporting.VisitedSite";

    /// <summary>
    /// Whether the site knows who a contact is now; the value is "identified" or "anonymous", and with Customer Data Platform "verified" or
    /// "anonymous".
    /// </summary>
    public const string ContactStatus = "XperienceReporting.ContactStatus";

    /// <summary>The status of an order; the value is its code name.</summary>
    public const string OrderStatus = "XperienceReporting.OrderStatus";

    /// <summary>The payment method of an order; the value is the name stored with the order.</summary>
    public const string PaymentMethod = "XperienceReporting.PaymentMethod";

    /// <summary>The shipping method of an order; the value is the name stored with the order.</summary>
    public const string ShippingMethod = "XperienceReporting.ShippingMethod";

    /// <summary>The purpose of an email; the value is the one Kentico stores.</summary>
    public const string EmailPurpose = "XperienceReporting.EmailPurpose";

    /// <summary>Whether a member is enabled; the value is "True" or "False".</summary>
    public const string MemberStatus = "XperienceReporting.MemberStatus";

    /// <summary>Whether a member signs in with an external provider; the value is "True" or "False".</summary>
    public const string MemberSignIn = "XperienceReporting.MemberSignIn";

    /// <summary>The status of a content item in a language; the value is the number Kentico stores.</summary>
    public const string ContentStatus = "XperienceReporting.ContentStatus";

    /// <summary>The content type of a content item; the value is its code name.</summary>
    public const string ContentType = "XperienceReporting.ContentType";

    /// <summary>The workflow step of a content item; the value is its code name.</summary>
    public const string WorkflowStep = "XperienceReporting.WorkflowStep";

    /// <summary>The language of a content item; the value is its code name.</summary>
    public const string ContentLanguage = "XperienceReporting.ContentLanguage";
}
