using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.EmailReports;
using XperienceCommunity.Reporting.Loading;

[assembly: UIPage(
    parentType: typeof(DashboardSectionPage),
    slug: SubscriptionsPage.Slug,
    uiPageType: typeof(SubscriptionsPage),
    name: "{$xperiencecommunity.reporting.subscriptions.name$}",
    templateName: "@xperience-community/reporting/Subscriptions",
    order: 150,
    Icon = Icons.Message)]

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>What the Subscriptions template needs to draw the page.</summary>
internal sealed class SubscriptionsClientProperties : TemplateClientProperties
{
    /// <summary>Gets or sets the subscriptions and what the form offers.</summary>
    public SubscriptionList? List { get; set; }
}

/// <summary>
/// Who gets a dashboard by email. Everyone who can open the dashboard sees and changes their own subscription; the permission
/// <see cref="ReportingPermissions.ManageSubscriptions"/> adds those of others. The user and the permission are read on every command.
/// </summary>
/// <param name="access">Tells whether the user can open the dashboard.</param>
/// <param name="subscriptions">Reads and changes the subscriptions.</param>
/// <param name="permissions">Evaluates the user's permissions in the Dashboards application.</param>
/// <param name="users">Gives the signed-in user.</param>
[UIEvaluatePermission(SystemPermissions.VIEW)]
internal sealed class SubscriptionsPage(
    DashboardAccess access,
    EmailSubscriptions subscriptions,
    IUIPermissionEvaluator permissions,
    IAuthenticatedUserAccessor users) : Page<SubscriptionsClientProperties>
{
    /// <summary>The page's part of the address.</summary>
    internal const string Slug = "subscriptions";

    /// <summary>Gets or sets the dashboard's ID, from the URL.</summary>
    [PageParameter(typeof(IntPageModelBinder), typeof(DashboardSectionPage))]
    public int DashboardId { get; set; }

    /// <summary>The dashboard must exist and the user must be able to open it. Kentico asks before every command too.</summary>
    /// <returns>Invalid otherwise, with the same message for both.</returns>
    public override async Task<PageValidationResult> ValidatePage() =>
        await access.Find(DashboardId, CancellationToken.None) is null
            ? new PageValidationResult { IsValid = false, ErrorMessageKey = DashboardAccess.MissingMessage }
            : new PageValidationResult { IsValid = true };

    /// <inheritdoc />
    public override async Task<SubscriptionsClientProperties> ConfigureTemplateProperties(SubscriptionsClientProperties properties)
    {
        properties.List = await Read(CancellationToken.None);
        return properties;
    }

    /// <summary>Reads the list again after a change.</summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The subscriptions the user may see, and what the form offers.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<SubscriptionList>> ListSubscriptions(CancellationToken cancellationToken) => ResponseFrom(await Read(cancellationToken));

    /// <summary>Subscribes people to this dashboard, or changes a subscription.</summary>
    /// <param name="arguments">Who gets it, when, and the filters.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether it was saved, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<ChangeResult>> SaveSubscription(SubscriptionRequest arguments, CancellationToken cancellationToken) =>
        Told(await subscriptions.Save(DashboardId, await UserId(), await CanManage(), arguments, cancellationToken), ReportingText.Get("subscriptions.saved"));

    /// <summary>Ends a subscription to this dashboard.</summary>
    /// <param name="arguments">Whose.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether it was ended, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<ChangeResult>> StopSubscription(StopSubscriptionArguments arguments, CancellationToken cancellationToken) =>
        Told(await subscriptions.Stop(DashboardId, await UserId(), await CanManage(), arguments.UserId, cancellationToken), ReportingText.Get("subscriptions.ended"));

    /// <summary>Sends the signed-in user one report with the given choices, without saving them.</summary>
    /// <param name="arguments">Which days it covers, and the filters.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>Whether it was sent, or why not.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse<ChangeResult>> SendReportNow(SubscriptionRequest arguments, CancellationToken cancellationToken) =>
        Told(await subscriptions.SendNow(DashboardId, await UserId(), arguments, cancellationToken), ReportingText.Get("subscriptions.sentnow"));

    /// <summary>Reads the list for the signed-in user.</summary>
    /// <param name="cancellationToken">Cancels the reads.</param>
    /// <returns>The list.</returns>
    private async Task<SubscriptionList> Read(CancellationToken cancellationToken) =>
        await subscriptions.List(DashboardId, await UserId(), await CanManage(), cancellationToken);

    /// <summary>Tells whether the signed-in user may manage the subscriptions of others.</summary>
    /// <returns>True when granted.</returns>
    private async Task<bool> CanManage() => (await permissions.Evaluate(ReportingPermissions.ManageSubscriptions)).Succeeded;

    /// <summary>Gives the signed-in user's ID.</summary>
    /// <returns>The ID; 0, which is nobody's, without a user.</returns>
    private Task<int> UserId() => ReportViewer.SignedInId(users);

    /// <summary>Turns a refusal into the command's response, and shows a message when there is none.</summary>
    /// <param name="problem">Why it was refused; null when done.</param>
    /// <param name="done">The message.</param>
    /// <returns>The response.</returns>
    private ICommandResponse<ChangeResult> Told(string? problem, string done)
    {
        var response = ResponseFrom(new ChangeResult(problem is null, problem));
        return problem is null ? response.AddSuccessMessage(done) : response;
    }
}
