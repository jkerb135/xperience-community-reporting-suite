using CMS.DataEngine;
using CMS.Membership;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Forms;
using Kentico.Xperience.Admin.Base.Forms.Internal;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.DashboardSettings;
using XperienceCommunity.Reporting.Data;

[assembly: UIPage(
    parentType: typeof(DashboardPage),
    slug: "edit",
    uiPageType: typeof(DashboardEditPage),
    name: "Edit",
    templateName: TemplateNames.EDIT,
    order: UIPageOrder.NoOrder)]

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>Edits a dashboard's name and default range.</summary>
/// <param name="formItems">Builds the form from the model.</param>
/// <param name="formData">Binds submitted values to the model.</param>
/// <param name="dashboards">Reads and saves the dashboard.</param>
/// <param name="links">Builds the dashboard's path.</param>
[UIEvaluatePermission(SystemPermissions.UPDATE)]
internal sealed class DashboardEditPage(IFormItemCollectionProvider formItems, IFormDataBinder formData, IInfoProvider<DashboardInfo> dashboards, IPageLinkGenerator links)
    : DashboardSettingsPageBase(formItems, formData, dashboards, links)
{
    /// <summary>Gets or sets the dashboard's ID, from the URL.</summary>
    [PageParameter(typeof(IntPageModelBinder), typeof(DashboardPage))]
    public int EditedDashboardId { get; set; }

    /// <inheritdoc />
    protected override int? DashboardId => EditedDashboardId;
}
