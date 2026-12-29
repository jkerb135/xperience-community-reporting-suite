using CMS.Membership;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting.Admin;
using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.TestTraffic;
using XperienceCommunity.Reporting.Traffic;

[assembly: UIPage(
    parentType: typeof(DashboardsApplication),
    slug: "test-traffic",
    uiPageType: typeof(TestTrafficPage),
    name: "{$xperiencecommunity.reporting.testtraffic.name$}",
    templateName: "@xperience-community/reporting/TestTraffic",
    order: 200,
    Icon = Icons.Funnel)]

namespace XperienceCommunity.Reporting.Admin.TestTraffic;

/// <summary>What the TestTraffic template needs to draw the page.</summary>
internal sealed class TestTrafficClientProperties : TemplateClientProperties
{
    /// <summary>Gets or sets the fields and the stored rule.</summary>
    public TrafficRuleEditor? Editor { get; set; }
}

/// <summary>
/// Edits the one rule that says which activities are test traffic. It changes everyone's numbers, so every command checks
/// <see cref="ReportingPermissions.ManageTestTraffic"/> itself.
/// </summary>
/// <param name="rules">Reads, tries out and saves the rule.</param>
/// <param name="permissions">Evaluates the user's permissions in the Dashboards application.</param>
[UINavigation(false)]
[UIEvaluatePermission(ReportingPermissions.ManageTestTraffic)]
internal sealed class TestTrafficPage(TrafficRules rules, IUIPermissionEvaluator permissions) : Page<TestTrafficClientProperties>
{
    /// <inheritdoc />
    public override async Task<TestTrafficClientProperties> ConfigureTemplateProperties(TestTrafficClientProperties properties)
    {
        properties.Editor = await rules.Open(CancellationToken.None);
        return properties;
    }

    /// <summary>Lists the values of a field.</summary>
    /// <param name="arguments">The field.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The values; no list when they couldn't be read or the user may not.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<TrafficChoices>> ListChoices(TrafficChoicesArguments arguments, CancellationToken cancellationToken) =>
        ResponseFrom(new TrafficChoices(await CanManage() ? await rules.ListChoices(arguments.Field ?? string.Empty, cancellationToken) : null));

    /// <summary>Counts what a rule would leave out, without saving it.</summary>
    /// <param name="arguments">The rule.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The numbers, or why there are none.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<TrafficEffect>> CountEffect(TrafficRuleArguments arguments, CancellationToken cancellationToken) =>
        ResponseFrom(await CanManage() ? await rules.Count(arguments.Rule, cancellationToken) : new TrafficEffect(0, 0, ReportingText.Get("testtraffic.denied")));

    /// <summary>Saves the rule.</summary>
    /// <param name="arguments">The rule.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether it was saved, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<ChangeResult>> SaveRule(TrafficRuleArguments arguments, CancellationToken cancellationToken)
    {
        string? problem = await CanManage() ? await rules.Save(arguments.Rule, cancellationToken) : ReportingText.Get("testtraffic.denied");
        var response = ResponseFrom(new ChangeResult(problem is null, problem));
        return problem is null ? response.AddSuccessMessage(ReportingText.Get("testtraffic.saved")) : response;
    }

    /// <summary>Tells whether the signed-in user may change the rule.</summary>
    /// <returns>True when granted.</returns>
    private async Task<bool> CanManage() => (await permissions.Evaluate(ReportingPermissions.ManageTestTraffic)).Succeeded;
}

/// <summary>Which values to list.</summary>
/// <param name="Field">The field's identifier.</param>
internal sealed record TrafficChoicesArguments(string? Field);

/// <summary>A rule from the page.</summary>
/// <param name="Rule">The rule as JSON; null for none.</param>
internal sealed record TrafficRuleArguments(string? Rule);

/// <summary>The values of a field.</summary>
/// <param name="Options">The values; null when they couldn't be read.</param>
internal sealed record TrafficChoices(IReadOnlyList<ReportFilterOption>? Options);
