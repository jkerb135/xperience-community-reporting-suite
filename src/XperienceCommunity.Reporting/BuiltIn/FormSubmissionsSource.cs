using System.Globalization;

using CMS.DataEngine;
using CMS.FormEngine;
using CMS.OnlineForms;
using CMS.Workspaces;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;
using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<FormSubmissionsSource>(
    FormSubmissionsSource.Identifier,
    "Form submissions",
    Description = "Submissions of one form or of all forms, as totals or row by row.",
    IconName = Icons.Form,
    Permission = ReportingPermissions.MarketingData,
    AllowAssistant = true)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>
/// Submissions of one Form Builder form or of all of them. Every form has its own table, looked up from Kentico's form and class records,
/// never taken from the settings' text. A tile loads only for users who can view the forms it reads.
/// </summary>
/// <param name="forms">Reads Form Builder forms.</param>
/// <param name="classes">Reads the classes that hold each form's table and fields.</param>
internal sealed class FormSubmissionsSource(IInfoProvider<BizFormInfo> forms, IInfoProvider<DataClassInfo> classes) : SqlReportDataSource<FormSubmissionsSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.FormSubmissions";

    /// <summary>The column every form's table has for the date of the submission.</summary>
    private const string Submitted = "FormInserted";

    /// <summary>The column this source adds for the form's name; no form field is likely to have this name.</summary>
    private const string FormNameColumn = "XperienceReportingForm";

    /// <summary>Declares the submission date, the form, a count and detail rows, over an empty table that stands in when there is no form to read.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From($"(SELECT CAST(NULL AS datetime2) AS {Submitted}, CAST(NULL AS nvarchar(200)) AS {FormNameColumn} WHERE 1 = 0) s")
        .TimeDimension("Submitted", "Submitted", $"s.{Submitted}")
        .Dimension("Form", "Form", $"s.{FormNameColumn}")
        .Measure("Submissions", "Submissions", "COUNT(*)", ReportFormat.Number)
        .Rows();

    /// <summary>Reads the chosen form's table, or the tables of all forms together. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The submissions with their form's name; null for the empty table when the form was deleted or the site has no forms.</returns>
    public override string? From(FormSubmissionsSettings settings)
    {
        // One form offers its own fields as row columns; different forms have only the date in common.
        var columns = string.IsNullOrEmpty(settings.Form) ? $"f.{Submitted}" : "f.*";
        var tables = Chosen(settings)
            .Select(form => (form.FormID, Table: classes.Get(form.FormClassID)?.ClassTableName))
            .Where(form => !string.IsNullOrEmpty(form.Table))
            .Select(form => string.Create(CultureInfo.InvariantCulture,
                $"SELECT {columns}, (SELECT FormDisplayName FROM CMS_Form WHERE FormID = {form.FormID}) AS {FormNameColumn} FROM [{form.Table}] f"))
            .ToList();
        return tables.Count == 0 ? null : $"({string.Join(" UNION ALL ", tables)}) s";
    }

    /// <summary>Gives the submission date, then the chosen form's fields, at most 10 columns; for all forms, the form's name. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Not used: the form's definition is read synchronously.</param>
    /// <returns>The columns.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(FormSubmissionsSettings settings, CancellationToken cancellationToken)
    {
        IEnumerable<ReportColumn> columns = [new(FormNameColumn, "Form", ReportFormat.Text)];
        if (!string.IsNullOrEmpty(settings.Form))
        {
            columns = Chosen(settings).Select(form => classes.Get(form.FormClassID)).OfType<DataClassInfo>()
                .SelectMany(formClass => FormHelper.GetFormInfo(formClass.ClassName, false).GetFields(true, true))
                .Where(field => !field.PrimaryKey && !field.System)
                .Take(TableResult.MaxColumns - 1)
                .Select(field => new ReportColumn(field.Name, field.GetDisplayName(null) ?? field.Name, ReportFormat.Text));
        }

        return Task.FromResult<IReadOnlyList<ReportColumn>>([new(Submitted, "Submitted", ReportFormat.Text), .. columns]);
    }

    /// <summary>Names the workspaces of the forms the tile reads: a user has to be able to view each of them. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Not used: the forms are read synchronously.</param>
    /// <returns>The workspaces; none when there is no form to read.</returns>
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(FormSubmissionsSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportWorkspace>>(
            [.. Chosen(settings).Select(form => form.FormWorkspaceID).Distinct().Select(workspaceId => new ReportWorkspace(typeof(FormsApplication), workspaceId))]);

    /// <summary>Finds the forms a tile reads. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The chosen form, every form when none is chosen, or none when the chosen one was deleted.</returns>
    private List<BizFormInfo> Chosen(FormSubmissionsSettings settings) => string.IsNullOrEmpty(settings.Form)
        ? [.. forms.Get()]
        : [.. forms.Get().WhereEquals(nameof(BizFormInfo.FormName), settings.Form)];
}

/// <summary>The settings of a Form submissions tile.</summary>
public sealed class FormSubmissionsSettings : IReportSettings
{
    /// <summary>Gets or sets the code name of the form, the same on every environment; null or empty for all forms.</summary>
    [DropDownComponent(Label = "Form", DataProviderType = typeof(FormSubmissionsFormOptions), Placeholder = "All forms", Order = 1)]
    public string? Form { get; set; }
}

/// <summary>Lists the forms for the Form drop-down.</summary>
/// <param name="forms">Reads Form Builder forms.</param>
/// <param name="users">Gives the signed-in user.</param>
/// <param name="permissions">Evaluates the user's access to the forms' workspaces.</param>
internal sealed class FormSubmissionsFormOptions(IInfoProvider<BizFormInfo> forms, IAuthenticatedUserAccessor users, IWorkspacePermissionEvaluator permissions)
    : IDropDownOptionsProvider
{
    /// <summary>Gives one option per form the user can view, by display name; every form when nobody is signed in, as for the local MCP server. Reads the database.</summary>
    /// <returns>The options; each value is the form's code name.</returns>
    public async Task<IEnumerable<DropDownOptionItem>> GetOptionItems()
    {
        var all = (await forms.Get().OrderBy(nameof(BizFormInfo.FormDisplayName)).GetEnumerableTypedResultAsync()).ToList();
        var signedIn = await users.Get() is not null;
        var viewable = new HashSet<int>();
        foreach (var workspaceId in all.Select(form => form.FormWorkspaceID).Distinct())
        {
            if (!signedIn || (await permissions.Evaluate(WorkspaceDataPermissions.VIEW, typeof(FormsApplication), workspaceId)).Succeeded)
            {
                viewable.Add(workspaceId);
            }
        }

        return all.Where(form => viewable.Contains(form.FormWorkspaceID)).Select(form => new DropDownOptionItem { Value = form.FormName, Text = form.FormDisplayName });
    }
}
