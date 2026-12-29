using CMS.DataEngine;

namespace XperienceCommunity.Reporting.Traffic;

/// <summary>An SQL data source whose rows are activities, so the test traffic rule applies to its queries. The dimensions that offer a filter are the rule's fields.</summary>
internal interface ILeavesOutTestTraffic
{
    /// <summary>
    /// Makes a condition of the rule never match the site's own domains. The rule is the same on every environment, so one that names the staging site
    /// would otherwise leave out everything on staging.
    /// </summary>
    /// <param name="condition">The condition; more conditions narrow it.</param>
    /// <param name="field">The identifier of the filter that the condition's field offers.</param>
    public void ExceptOwnSites(WhereCondition condition, string field);
}
