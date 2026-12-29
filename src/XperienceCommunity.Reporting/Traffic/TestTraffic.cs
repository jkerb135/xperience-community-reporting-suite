using CMS.DataEngine;

using XperienceCommunity.Reporting.BuiltIn;
using XperienceCommunity.Reporting.Loading;
using XperienceCommunity.Reporting.Registration;
using XperienceCommunity.Reporting.Traffic;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Leaves the site's test traffic out of your own queries, as the tiles of activities do. Get it through dependency injection in a widget or data source that
/// reads <c>OM_Activity</c>; the library applies the rule only to its own Activities data source.
/// </summary>
public sealed class TestTraffic
{
    private readonly TrafficRules rules;
    private readonly ReportRegistry registry;
    private readonly ActivitiesSource activities;
    private readonly CustomerDataPlatformDetector customerDataPlatform;
    private readonly IServiceProvider services;

    /// <summary>Creates the service; the library registers it.</summary>
    /// <param name="rules">Reads the rule.</param>
    /// <param name="registry">Describes the activities.</param>
    /// <param name="activities">Writes the query of the activities that stay.</param>
    /// <param name="customerDataPlatform">Tells whether Customer Data Platform is on.</param>
    /// <param name="services">The request's scope; creates the extenders.</param>
    internal TestTraffic(TrafficRules rules, ReportRegistry registry, ActivitiesSource activities, CustomerDataPlatformDetector customerDataPlatform, IServiceProvider services)
    {
        this.rules = rules;
        this.registry = registry;
        this.activities = activities;
        this.customerDataPlatform = customerDataPlatform;
        this.services = services;
    }

    /// <summary>Adds the condition that leaves test traffic out of a query of activities. Reads the rule from the database; adds nothing when there is none.</summary>
    /// <param name="where">Collects the condition, which is joined with <c>AND</c>.</param>
    /// <param name="activityIdColumn">The column with the activity's ID in your query, such as <c>a.ActivityID</c>. It becomes SQL, so never pass text from a user.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <exception cref="System.Text.Json.JsonException">When the stored rule can't be read. Don't show numbers then, because they would include test traffic.</exception>
    public async Task LeaveOut(WhereCondition where, string activityIdColumn, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(where);
        ArgumentException.ThrowIfNullOrWhiteSpace(activityIdColumn);
        var component = registry.FindComponent(ActivitiesSource.Identifier)!;
        if (await rules.FindFor(component, cancellationToken) is not { } rule)
        {
            return;
        }

        rules.WarnOfMissingFields(rule, component);
        TileSettings.TryRead(null, component, out var settings);
        var context = new ReportContext(DateOnly.FromDateTime(DateTime.Today), DateOnly.FromDateTime(DateTime.Today), new Dictionary<string, IReadOnlyList<string>>(), customerDataPlatform.IsEnabled)
        {
            // The dates are those of the caller's query.
            Date = ReportContext.AllDates,
            Extenders = component.CreateExtenders(services, settings),
            TestTraffic = rule,
        };
        where.WhereIn(activityIdColumn, activities.BuildQuery(
            new ReportQuery(context, ReportQueryKind.Rows, [], [], [nameof(CMS.Activities.ActivityInfo.ActivityID)], null, int.MaxValue), new ActivitiesSettings()));
    }
}
