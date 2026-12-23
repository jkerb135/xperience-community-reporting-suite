using System.Globalization;

using CMS.DataEngine;
using CMS.FormEngine;
using CMS.OnlineForms;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<FormSubmissionsSource>(
    FormSubmissionsSource.Identifier,
    "{$xperiencecommunity.reporting.sources.formsubmissions.displayname$}",
    Description = "{$xperiencecommunity.reporting.sources.formsubmissions.description$}",
    IconName = Icons.Form,
    Permission = ReportingPermissions.MarketingData,
    Filters = [ReportingFilters.Form],
    AllowAssistant = true)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>
/// Submissions of one Form Builder form, several or all of them. Every form has its own table, looked up from Kentico's form and class records,
/// never taken from the settings' text. A tile loads only for users who can view the forms it reads.
/// </summary>
/// <param name="forms">Reads Form Builder forms.</param>
/// <param name="classes">Reads the classes that hold each form's table and fields.</param>
[RecordsPermission(FormsApplication.IDENTIFIER)]
internal sealed class FormSubmissionsSource(IInfoProvider<BizFormInfo> forms, IInfoProvider<DataClassInfo> classes) : SqlReportDataSource<FormSubmissionsSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.FormSubmissions";

    /// <summary>The column every form's table has for the date of the submission.</summary>
    private const string Submitted = "FormInserted";

    /// <summary>The column this source adds for the form's name; no form field is likely to have this name.</summary>
    private const string FormNameColumn = "XperienceReportingForm";

    /// <summary>The column this source adds for the form's code name, which the Form filter matches.</summary>
    private const string FormCodeNameColumn = "XperienceReportingFormCodeName";

    /// <summary>The column this source adds for the form's workspace.</summary>
    private const string WorkspaceColumn = "XperienceReportingWorkspaceID";

    /// <summary>Declares the submission date, the form, a count and detail rows, over an empty table that stands in when there is no form to read.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From($"(SELECT CAST(NULL AS datetime2) AS {Submitted}, CAST(NULL AS nvarchar(200)) AS {FormNameColumn}, CAST(NULL AS nvarchar(200)) AS {FormCodeNameColumn}, CAST(NULL AS int) AS {WorkspaceColumn} WHERE 1 = 0) s")
        .TimeDimension("Submitted", "{$xperiencecommunity.reporting.sources.formsubmissions.submitted$}", $"s.{Submitted}")
        .Dimension("Form", "{$xperiencecommunity.reporting.sources.formsubmissions.form$}", $"s.{FormNameColumn}")
        .LinksTo(ReportingFilters.Form, $"s.{FormCodeNameColumn}")

        // A form outside the tile's own forms leaves no rows.
        .FilterBy(ReportingFilters.Form, $"s.{FormCodeNameColumn}")
        .Measure("Submissions", "{$xperiencecommunity.reporting.sources.formsubmissions.submissions$}", "COUNT(*)", ReportFormat.Number)
        .InWorkspace(typeof(FormsApplication), $"s.{WorkspaceColumn}")
        .Rows();

    /// <summary>Reads the tables of the chosen forms, or of all forms, together. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The submissions with their form's name; null for the empty table when the chosen forms were deleted or the site has no forms.</returns>
    public override string? From(FormSubmissionsSettings settings)
    {
        // One form offers its own fields as row columns; different forms have only the date in common.
        string columns = IsOneForm(settings) ? "f.*" : $"f.{Submitted}";
        var tables = Chosen(settings)
            .Select(form => (form.FormID, form.FormWorkspaceID, Table: classes.Get(form.FormClassID)?.ClassTableName))
            .Where(form => !string.IsNullOrEmpty(form.Table))
            .Select(form => string.Create(CultureInfo.InvariantCulture,
                $"SELECT {columns}, (SELECT FormDisplayName FROM CMS_Form WHERE FormID = {form.FormID}) AS {FormNameColumn}, (SELECT FormName FROM CMS_Form WHERE FormID = {form.FormID}) AS {FormCodeNameColumn}, {form.FormWorkspaceID} AS {WorkspaceColumn} FROM [{form.Table}] f"))
            .ToList();
        return tables.Count == 0 ? null : $"({string.Join(" UNION ALL ", tables)}) s";
    }

    /// <summary>Gives the submission date, then the one chosen form's fields, at most 10 columns; for several or all forms, the form's name. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Not used: the form's definition is read synchronously.</param>
    /// <returns>The columns.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(FormSubmissionsSettings settings, CancellationToken cancellationToken)
    {
        IEnumerable<ReportColumn> columns = [new(FormNameColumn, "{$xperiencecommunity.reporting.sources.formsubmissions.form$}", ReportFormat.Text)];
        if (IsOneForm(settings))
        {
            columns = Chosen(settings).Select(form => classes.Get(form.FormClassID)).OfType<DataClassInfo>()
                .SelectMany(formClass => FormHelper.GetFormInfo(formClass.ClassName, false).GetFields(true, true))
                .Where(field => !field.PrimaryKey && !field.System)
                .Take(TableResult.MaxColumns - 1)
                .Select(field => new ReportColumn(field.Name, field.GetDisplayName(null) ?? field.Name, ReportFormat.Text));
        }

        return Task.FromResult<IReadOnlyList<ReportColumn>>([new(Submitted, "{$xperiencecommunity.reporting.sources.formsubmissions.submitted$}", ReportFormat.Text), .. columns]);
    }

    /// <summary>Names the workspaces of the forms the tile reads: adding the tile takes access to all of them, and single submissions show only from those a person can view. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Not used: the forms are read synchronously.</param>
    /// <returns>The workspaces; none when there is no form to read.</returns>
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(FormSubmissionsSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportWorkspace>>(
            [.. Chosen(settings).Select(form => form.FormWorkspaceID).Distinct().Select(workspaceId => new ReportWorkspace(typeof(FormsApplication), workspaceId))]);

    /// <summary>Tells whether exactly one form is chosen, whose fields can be shown.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>False for several forms, or for all of them.</returns>
    private static bool IsOneForm(FormSubmissionsSettings settings) => settings.Forms?.Count() == 1;

    /// <summary>Finds the forms a tile reads. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The chosen forms that still exist, or every form when none is chosen.</returns>
    private List<BizFormInfo> Chosen(FormSubmissionsSettings settings) => settings.Forms?.ToList() is { Count: > 0 } chosen
        ? [.. forms.Get().WhereIn(nameof(BizFormInfo.FormName), chosen)]
        : [.. forms.Get()];
}
