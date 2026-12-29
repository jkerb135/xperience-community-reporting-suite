using System.Globalization;

using CMS.Base;
using CMS.DataEngine;
using CMS.Membership;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardListing;
using XperienceCommunity.Reporting.Admin.DashboardSettings;
using XperienceCommunity.Reporting.Admin.TestTraffic;
using XperienceCommunity.Reporting.Data;

[assembly: UIPage(
    parentType: typeof(DashboardsWorkspacePage),
    slug: "list",
    uiPageType: typeof(DashboardListingPage),
    name: "{$xperiencecommunity.reporting.application.name$}",
    templateName: TemplateNames.LISTING,
    order: UIPageOrder.First)]

namespace XperienceCommunity.Reporting.Admin.DashboardListing;

/// <summary>Lists the dashboards the user can open; a row opens the dashboard, and editors create, rename, move, reset and delete dashboards here.</summary>
/// <param name="access">Reads the dashboards the user can open.</param>
/// <param name="dashboards">Saves a moved dashboard.</param>
/// <param name="permissions">Tells whether the user may edit dashboards.</param>
/// <param name="links">Builds the path of a row's settings page.</param>
/// <param name="systemDashboards">Tells which dashboards come with the site's code, and resets them.</param>
[UIEvaluatePermission(SystemPermissions.VIEW)]
[UIBreadcrumbs(false)]
internal sealed class DashboardListingPage(DashboardAccess access, IInfoProvider<DashboardInfo> dashboards, IUIPermissionEvaluator permissions, IPageLinkGenerator links,
    SystemDashboards systemDashboards) : ListingPage
{
    /// <summary>The number of tiles of each dashboard the user can open, by the dashboard's ID.</summary>
    private Dictionary<int, int> tileCounts = [];

    /// <summary>The IDs of the dashboards the user can see the whole of; only those can be changed or copied.</summary>
    private HashSet<int> whole = [];

    /// <summary>The IDs of the dashboards that come with the site's code; those can't be deleted.</summary>
    private HashSet<int> system = [];

    /// <summary>Gets or sets the switcher's workspace ID, from the URL.</summary>
    [PageParameter(typeof(IntPageModelBinder), typeof(DashboardsWorkspacePage))]
    public int WorkspaceId { get; set; }

    /// <inheritdoc />
    protected override string ObjectType => DashboardInfo.OBJECT_TYPE;

    /// <inheritdoc />
    public override async Task ConfigurePage()
    {
        var listed = (await access.List(CancellationToken.None))
            .Where(item => WorkspaceId == DashboardsWorkspacePage.All || item.Dashboard.WorkspaceId == WorkspaceId)
            .ToList();
        tileCounts = listed.ToDictionary(item => item.Dashboard.Id, item => item.TileCount);
        whole = [.. listed.Where(item => item.IsWhole).Select(item => item.Dashboard.Id)];
        system = [.. listed.Where(item => systemDashboards.Contains(item.Dashboard.CodeName)).Select(item => item.Dashboard.Id)];
        PageConfiguration.QueryModifiers.AddModifier(query => query.WhereIn(nameof(DashboardInfo.DashboardID), tileCounts.Keys));
        PageConfiguration.ColumnConfigurations
            .AddColumn(nameof(DashboardInfo.DashboardID), visible: false)
            .AddColumn(nameof(DashboardInfo.DashboardDisplayName), ReportingText.Get("listing.name"), searchable: true, defaultSortDirection: SortTypeEnum.Asc, minWidth: 30);

        if (system.Count > 0)
        {
            PageConfiguration.ColumnConfigurations.AddColumn(nameof(DashboardInfo.DashboardName), ReportingText.Get("listing.type"), sortable: false,
                formatter: (_, row) => IsSystem(row) ? ReportingText.Get("listing.type.system") : string.Empty);
        }

        // The number includes tiles that are hidden from the user, so only editors, who see those in edit mode, get it.
        if ((await permissions.Evaluate(SystemPermissions.UPDATE)).Succeeded)
        {
            PageConfiguration.ColumnConfigurations.AddColumn(nameof(DashboardInfo.DashboardGUID), ReportingText.Get("listing.tiles"), sortable: false,
                formatter: (_, row) => tileCounts.GetValueOrDefault((int)row[nameof(DashboardInfo.DashboardID)]).ToString(CultureInfo.CurrentCulture));
        }

        PageConfiguration.ColumnConfigurations
            .AddColumn(nameof(DashboardInfo.DashboardDefaultRangeDays), ReportingText.Get("listing.defaultrange"), formatter: (value, _) => ReportingText.Get("listing.days", value))
            .AddColumn(nameof(DashboardInfo.DashboardLastModified), ReportingText.Get("listing.lastmodified"));

        PageConfiguration.HeaderActions.AddLink<DashboardCreatePage>(ReportingText.Get("listing.newdashboard"), Icons.Plus, parameters: new PageParameterValues { { typeof(DashboardsWorkspacePage), WorkspaceId } });
        if ((await permissions.Evaluate(ReportingPermissions.ManageTestTraffic)).Succeeded)
        {
            PageConfiguration.HeaderActions.AddLink<TestTrafficPage>(ReportingText.Get("testtraffic.name"), Icons.Funnel);
            PageConfiguration.HeaderActions[^1].ButtonColor = ButtonColor.Secondary;
        }

        PageConfiguration.AddEditRowAction<DashboardSectionPage>(parameters: new PageParameterValues { { typeof(DashboardsWorkspacePage), WorkspaceId } });
        // The settings page sits under the dashboard's ID in the URL, which a link built once for the table can't carry, so the row action is a command that navigates.
        PageConfiguration.TableActions.AddCommand(ReportingText.Get("listing.edit"), nameof(Edit), Icons.Edit, actionStateEvaluator: DisableForViewers);
        PageConfiguration.TableActions.AddCommand(new AddCommandParameters(nameof(Move), ReportingText.Get("listing.move"))
        {
            Icon = Icons.DocMove,
            Title = ReportingText.Get("listing.move.tooltip"),
            ActionStateEvaluator = (action, row, _) =>
            {
                DisableForViewers(action, row);
                action.ConfirmationConfiguration = new ConfirmationConfiguration { Title = ReportingText.Get("listing.move.title"), FormModel = typeof(MoveDashboardModel), Button = ReportingText.Get("listing.move") };
                return Task.CompletedTask;
            },
        });
        PageConfiguration.TableActions.AddCommand(new AddCommandParameters(nameof(Clone), ReportingText.Get("listing.clone"))
        {
            Icon = Icons.Doc,
            Title = ReportingText.Get("listing.clone"),
            ActionStateEvaluator = (action, row, _) =>
            {
                DisableForViewers(action, row);
                action.ConfirmationConfiguration = new ConfirmationConfiguration { Title = ReportingText.Get("listing.clone.title"), FormModel = typeof(CloneDashboardModel), Button = ReportingText.Get("listing.clone") };
                return Task.CompletedTask;
            },
        });
        PageConfiguration.TableActions.AddCommand(new AddCommandParameters(nameof(Reset), ReportingText.Get("listing.reset"))
        {
            Icon = Icons.RotateLeft,
            Title = ReportingText.Get("listing.reset"),
            ActionStateEvaluator = (action, row, _) =>
            {
                DisableForViewers(action, row);
                action.Visible = IsSystem(row);
                action.ConfirmationConfiguration = new ConfirmationConfiguration
                {
                    Title = ReportingText.Get("listing.reset.title"),
                    Detail = ReportingText.Get("listing.reset.detail"),
                    Button = ReportingText.Get("listing.reset"),
                    Destructive = true,
                };
                return Task.CompletedTask;
            },
        });
        PageConfiguration.TableActions.AddDeleteAction(nameof(Delete), ReportingText.Get("listing.delete"), DisableDelete, ReportingText.Get("listing.delete"));
        await base.ConfigurePage();
    }

    /// <summary>Turns off a row's action when the user can see only a view of the dashboard, and says why in its tooltip. The commands check it again.</summary>
    /// <param name="action">The action in this row.</param>
    /// <param name="row">The dashboard's values.</param>
    private void DisableForViewers(ActionConfiguration action, IDataContainer row)
    {
        if (!whole.Contains((int)row[nameof(DashboardInfo.DashboardID)]))
        {
            action.Disabled = true;
            action.Title = ReportingText.Get("listing.viewonly");
        }
    }

    /// <summary>Turns off a row's delete action when the user can see only a view of the dashboard, or it comes with the site's code. The command checks it again.</summary>
    /// <param name="action">The action in this row.</param>
    /// <param name="row">The dashboard's values.</param>
    private void DisableDelete(ActionConfiguration action, IDataContainer row)
    {
        DisableForViewers(action, row);
        if (IsSystem(row))
        {
            action.Disabled = true;
            action.Title = ReportingText.Get("listing.system");
        }
    }

    /// <summary>Tells whether a row's dashboard comes with the site's code.</summary>
    /// <param name="row">The dashboard's values.</param>
    /// <returns>True when it does.</returns>
    private bool IsSystem(IDataContainer row) => system.Contains((int)row[nameof(DashboardInfo.DashboardID)]);

    /// <summary>Opens a dashboard's settings page.</summary>
    /// <param name="id">The dashboard's ID.</param>
    /// <returns>A response that navigates to the settings page.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public Task<INavigateResponse> Edit(int id) =>
        Task.FromResult(NavigateTo(links.GetPath<DashboardEditPage>(new PageParameterValues { { typeof(DashboardsWorkspacePage), WorkspaceId }, { typeof(DashboardSectionPage), id } })));

    /// <summary>
    /// Deletes a dashboard the user can see the whole of, unless it comes with the site's code; Kentico deletes its tiles with it, as they are its
    /// child objects.
    /// </summary>
    /// <param name="id">The dashboard's ID.</param>
    /// <returns>The row action result that reloads the listing; an error message for a dashboard that comes with the site's code.</returns>
    [PageCommand(Permission = SystemPermissions.DELETE)]
    public override async Task<ICommandResponse<RowActionResult>> Delete(int id)
    {
        var dashboard = await access.FindWhole(id, CancellationToken.None);
        if (dashboard is not null && systemDashboards.Contains(dashboard.CodeName))
        {
            return ResponseFrom(new RowActionResult(reload: false)).AddErrorMessage(ReportingText.Get("listing.system"));
        }

        // No object has the ID 0, so a dashboard the user can't see the whole of gets the answer of a missing one.
        return await base.Delete(dashboard is null ? 0 : id);
    }

    /// <summary>Puts back the name, default range and tiles of a dashboard that comes with the site's code. Writes to the database.</summary>
    /// <param name="id">The dashboard's ID.</param>
    /// <returns>The response; the list loads again after a reset.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<RowActionResult>> Reset(int id)
    {
        if (await access.FindWhole(id, CancellationToken.None) is not { } dashboard)
        {
            return ResponseFrom(new RowActionResult(reload: true)).AddErrorMessage(DashboardAccess.MissingMessage);
        }

        return await systemDashboards.Reset(dashboard.CodeName, CancellationToken.None)
            ? ResponseFrom(new RowActionResult(reload: true)).AddSuccessMessage(ReportingText.Get("listing.reset.done"))
            : ResponseFrom(new RowActionResult(reload: false)).AddErrorMessage(ReportingText.Get("listing.reset.failed"));
    }

    /// <summary>Moves a dashboard to another workspace, or shares it. Writes to the database.</summary>
    /// <param name="id">The dashboard's ID.</param>
    /// <param name="model">The workspace picked in the dialog.</param>
    /// <returns>The response; the list loads again after a move.</returns>
    [PageCommand(Permission = SystemPermissions.UPDATE)]
    public async Task<ICommandResponse<RowActionResult>> Move(int id, MoveDashboardModel model)
    {
        if (await access.FindWhole(id, CancellationToken.None) is null)
        {
            return ResponseFrom(new RowActionResult(reload: true)).AddErrorMessage(DashboardAccess.MissingMessage);
        }

        // The value comes from the client, so it is compared with what the drop-down offers this user.
        var (found, workspaceId) = await access.FindWorkspace(model.Workspace, CancellationToken.None);
        if (!found)
        {
            return ResponseFrom(new RowActionResult(reload: false)).AddErrorMessage(DashboardAccess.PickWorkspaceMessage);
        }

        if (dashboards.Get(id) is not { } dashboard)
        {
            return ResponseFrom(new RowActionResult(reload: true)).AddErrorMessage(DashboardAccess.MissingMessage);
        }

        dashboard.DashboardWorkspaceID = workspaceId ?? 0;
        dashboards.Set(dashboard);
        return ResponseFrom(new RowActionResult(reload: true)).AddSuccessMessage(ReportingText.Get("listing.moved"));
    }

    /// <summary>Copies a dashboard the user can see the whole of, with its tiles, audience and views, into a workspace they pick. Writes to the database.</summary>
    /// <param name="id">The dashboard's ID.</param>
    /// <param name="model">The name and workspace entered in the dialog.</param>
    /// <returns>The response; the list loads again after a copy, which shows it.</returns>
    [PageCommand(Permission = SystemPermissions.CREATE)]
    public async Task<ICommandResponse<RowActionResult>> Clone(int id, CloneDashboardModel model)
    {
        var (copyId, problem) = await access.Clone(id, model.Name, model.Workspace, CancellationToken.None);

        // A missing dashboard reloads the list; a wrong workspace leaves it as it is.
        return copyId is null
            ? ResponseFrom(new RowActionResult(reload: problem == DashboardAccess.MissingMessage)).AddErrorMessage(problem!)
            : ResponseFrom(new RowActionResult(reload: true)).AddSuccessMessage(ReportingText.Get("listing.cloned"));
    }
}
