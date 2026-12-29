using System.Data;
using System.Globalization;

using CMS.DataEngine;
using CMS.FormEngine;
using CMS.Modules;
using CMS.Scheduler;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.EmailReports;

namespace XperienceCommunity.Reporting.Data;

/// <summary>Creates or extends the module, its classes and their indexes, and the task that sends emailed reports. Safe on every start, and on every instance at once.</summary>
/// <param name="resources">Reads and writes the module row.</param>
/// <param name="scheduledTasks">Reads and writes the scheduled task's configuration.</param>
/// <param name="options">Tells whether dashboards are sent by email.</param>
internal sealed class ReportingModuleInstaller(
    IInfoProvider<ResourceInfo> resources,
    IInfoProvider<ScheduledTaskConfigurationInfo> scheduledTasks,
    IOptions<ReportingOptions> options)
{
    /// <summary>Code name of the module (resource).</summary>
    internal const string ResourceName = "XperienceCommunity.Reporting";

    /// <summary>Name of the index that keeps dashboard code names unique.</summary>
    internal const string DashboardNameIndexName = "UX_XperienceReporting_Dashboard_DashboardName";

    /// <summary>Name of the index behind reading a dashboard's tiles.</summary>
    internal const string TileDashboardIndexName = "IX_XperienceReporting_Tile_TileDashboardID";

    /// <summary>Name of the index that keeps one subscription per user and dashboard.</summary>
    internal const string SubscriptionIndexName = "UX_XperienceReporting_Subscription_UserID_DashboardID";

    /// <summary>Name of the index that keeps one draft per user and dashboard.</summary>
    internal const string DraftIndexName = "UX_XperienceReporting_Draft_UserID_DashboardID";

    /// <summary>Name of the index behind reading a dashboard's views.</summary>
    internal const string ViewDashboardIndexName = "IX_XperienceReporting_View_ViewDashboardID";

    /// <summary>Name of the index that keeps the site to one test traffic rule.</summary>
    internal const string TrafficRuleNameIndexName = "UX_XperienceReporting_TrafficRule_TrafficRuleName";

    private const string LockResource = "XperienceReporting.Install";
    private const int LockTimeoutMs = 120_000;

    /// <summary>
    /// Installs under a farm-wide SQL application lock. Add-only: creates what is missing, and never drops or retypes a column.
    /// Writes the module and class rows, creates the tables and their indexes, and, when dashboards are sent by email, the task's configuration.
    /// </summary>
    /// <exception cref="TimeoutException">Another instance held the lock for too long.</exception>
    /// <exception cref="SqlException">The database rejected the index or the lock.</exception>
    public void Install()
    {
        using var connection = new SqlConnection(ConnectionHelper.ConnectionString);
        connection.Open();

        // A transaction-owned lock is released with the transaction, even when the connection returns to the pool.
        using var transaction = connection.BeginTransaction();
        AcquireLock(connection, transaction);

        var resource = EnsureResource();
        EnsureClass(resource, DashboardInfo.TYPEINFO, "Report dashboard", DashboardForm());
        EnsureClass(resource, TileInfo.TYPEINFO, "Report dashboard tile", TileForm());
        EnsureClass(resource, SubscriptionInfo.TYPEINFO, "Report dashboard subscription", SubscriptionForm());
        EnsureClass(resource, DraftInfo.TYPEINFO, "Report dashboard draft", DraftForm());
        EnsureClass(resource, ViewInfo.TYPEINFO, "Report dashboard view", ViewForm());
        EnsureClass(resource, TrafficRuleInfo.TYPEINFO, "Report test traffic rule", TrafficRuleForm());

        // No-op when the index exists. The bool in each tuple means ascending.
        new TableManager(null).CreateIndex(
            DashboardNameIndexName,
            TableName(DashboardInfo.CLASS_NAME),
            true,
            [(nameof(DashboardInfo.DashboardName), true)]);
        new TableManager(null).CreateIndex(
            TileDashboardIndexName,
            TableName(TileInfo.CLASS_NAME),
            false,
            [(nameof(TileInfo.TileDashboardID), true)]);
        new TableManager(null).CreateIndex(
            SubscriptionIndexName,
            TableName(SubscriptionInfo.CLASS_NAME),
            true,
            [(nameof(SubscriptionInfo.SubscriptionUserID), true), (nameof(SubscriptionInfo.SubscriptionDashboardID), true)]);
        new TableManager(null).CreateIndex(
            DraftIndexName,
            TableName(DraftInfo.CLASS_NAME),
            true,
            [(nameof(DraftInfo.DraftUserID), true), (nameof(DraftInfo.DraftDashboardID), true)]);
        new TableManager(null).CreateIndex(
            ViewDashboardIndexName,
            TableName(ViewInfo.CLASS_NAME),
            false,
            [(nameof(ViewInfo.ViewDashboardID), true)]);
        new TableManager(null).CreateIndex(
            TrafficRuleNameIndexName,
            TableName(TrafficRuleInfo.CLASS_NAME),
            true,
            [(nameof(TrafficRuleInfo.TrafficRuleName), true)]);

        // After everything dashboards need, so a failure here costs only the emails.
        if (options.Value.EmailReports)
        {
            EmailReportTask.EnsureConfiguration(scheduledTasks);
        }

        // Last, because CREATE INDEX holds a schema lock on the table until this commit.
        transaction.Commit();
    }

    /// <summary>Gives the table of a class.</summary>
    /// <param name="className">The class's code name.</param>
    /// <returns>The table name.</returns>
    internal static string TableName(string className) => className.Replace('.', '_');

    /// <summary>Declares the dashboard table.</summary>
    /// <returns>The form definition.</returns>
    private static FormInfo DashboardForm()
    {
        var form = FormHelper.GetBasicFormDefinition(nameof(DashboardInfo.DashboardID));
        Add(form, nameof(DashboardInfo.DashboardGUID), FieldDataType.Guid);
        Add(form, nameof(DashboardInfo.DashboardName), FieldDataType.Text, DashboardInfo.NameMaxLength);
        Add(form, nameof(DashboardInfo.DashboardDisplayName), FieldDataType.Text, DashboardInfo.DisplayNameMaxLength);
        Add(form, nameof(DashboardInfo.DashboardDefaultRangeDays), FieldDataType.Integer, defaultValue: DashboardInfo.DefaultRangeDays.ToString(CultureInfo.InvariantCulture));
        Add(form, nameof(DashboardInfo.DashboardLastModified), FieldDataType.DateTime);
        Add(form, nameof(DashboardInfo.DashboardWorkspaceID), FieldDataType.Integer, allowEmpty: true);
        Add(form, nameof(DashboardInfo.DashboardIsRestricted), FieldDataType.Boolean, allowEmpty: true);
        Add(form, nameof(DashboardInfo.DashboardRoles), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(DashboardInfo.DashboardUsers), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(DashboardInfo.DashboardFilters), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(DashboardInfo.DashboardFilterByAnyItem), FieldDataType.Boolean, allowEmpty: true);
        Add(form, nameof(DashboardInfo.DashboardFilterValues), FieldDataType.LongText, allowEmpty: true);
        return form;
    }

    /// <summary>Declares the tile table.</summary>
    /// <returns>The form definition.</returns>
    private static FormInfo TileForm()
    {
        var form = FormHelper.GetBasicFormDefinition(nameof(TileInfo.TileID));
        Add(form, nameof(TileInfo.TileGUID), FieldDataType.Guid);
        Add(form, nameof(TileInfo.TileDashboardID), FieldDataType.Integer);
        Add(form, nameof(TileInfo.TileKind), FieldDataType.Integer, defaultValue: "0");
        Add(form, nameof(TileInfo.TileComponentIdentifier), FieldDataType.Text, TileInfo.ComponentIdentifierMaxLength);
        Add(form, nameof(TileInfo.TileTitle), FieldDataType.Text, TileInfo.TitleMaxLength);
        Add(form, nameof(TileInfo.TileDescription), FieldDataType.Text, TileInfo.DescriptionMaxLength, allowEmpty: true);
        Add(form, nameof(TileInfo.TileX), FieldDataType.Integer);
        Add(form, nameof(TileInfo.TileY), FieldDataType.Integer);
        Add(form, nameof(TileInfo.TileWidth), FieldDataType.Integer);
        Add(form, nameof(TileInfo.TileHeight), FieldDataType.Integer);
        Add(form, nameof(TileInfo.TileView), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(TileInfo.TileProperties), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(TileInfo.TileFilters), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(TileInfo.TileLastModified), FieldDataType.DateTime);
        return form;
    }

    /// <summary>Declares the subscription table.</summary>
    /// <returns>The form definition.</returns>
    private static FormInfo SubscriptionForm()
    {
        var form = FormHelper.GetBasicFormDefinition(nameof(SubscriptionInfo.SubscriptionID));
        Add(form, nameof(SubscriptionInfo.SubscriptionGUID), FieldDataType.Guid);
        Add(form, nameof(SubscriptionInfo.SubscriptionDashboardID), FieldDataType.Integer);
        Add(form, nameof(SubscriptionInfo.SubscriptionUserID), FieldDataType.Integer);
        Add(form, nameof(SubscriptionInfo.SubscriptionAddedByUserID), FieldDataType.Integer, allowEmpty: true);
        Add(form, nameof(SubscriptionInfo.SubscriptionFrequency), FieldDataType.Integer);
        Add(form, nameof(SubscriptionInfo.SubscriptionWeekday), FieldDataType.Integer);
        Add(form, nameof(SubscriptionInfo.SubscriptionHour), FieldDataType.Integer);
        Add(form, nameof(SubscriptionInfo.SubscriptionFilters), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(SubscriptionInfo.SubscriptionLastDue), FieldDataType.DateTime);
        Add(form, nameof(SubscriptionInfo.SubscriptionLastModified), FieldDataType.DateTime);
        return form;
    }

    /// <summary>Declares the draft table.</summary>
    /// <returns>The form definition.</returns>
    private static FormInfo DraftForm()
    {
        var form = FormHelper.GetBasicFormDefinition(nameof(DraftInfo.DraftID));
        Add(form, nameof(DraftInfo.DraftGUID), FieldDataType.Guid);
        Add(form, nameof(DraftInfo.DraftDashboardID), FieldDataType.Integer);
        Add(form, nameof(DraftInfo.DraftUserID), FieldDataType.Integer);
        Add(form, nameof(DraftInfo.DraftOriginal), FieldDataType.LongText);
        Add(form, nameof(DraftInfo.DraftTiles), FieldDataType.LongText);
        Add(form, nameof(DraftInfo.DraftOriginalViews), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(DraftInfo.DraftViews), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(DraftInfo.DraftOriginalFilters), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(DraftInfo.DraftFilters), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(DraftInfo.DraftLastModified), FieldDataType.DateTime);
        return form;
    }

    /// <summary>Declares the view table.</summary>
    /// <returns>The form definition.</returns>
    private static FormInfo ViewForm()
    {
        var form = FormHelper.GetBasicFormDefinition(nameof(ViewInfo.ViewID));
        Add(form, nameof(ViewInfo.ViewGUID), FieldDataType.Guid);
        Add(form, nameof(ViewInfo.ViewDashboardID), FieldDataType.Integer);
        Add(form, nameof(ViewInfo.ViewName), FieldDataType.Text, ViewInfo.NameMaxLength);
        Add(form, nameof(ViewInfo.ViewOrder), FieldDataType.Integer);
        Add(form, nameof(ViewInfo.ViewTiles), FieldDataType.LongText);
        Add(form, nameof(ViewInfo.ViewIsRestricted), FieldDataType.Boolean, allowEmpty: true);
        Add(form, nameof(ViewInfo.ViewRoles), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(ViewInfo.ViewUsers), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(ViewInfo.ViewFilters), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(ViewInfo.ViewLastModified), FieldDataType.DateTime);
        return form;
    }

    /// <summary>Declares the table of the test traffic rule.</summary>
    /// <returns>The form definition.</returns>
    private static FormInfo TrafficRuleForm()
    {
        var form = FormHelper.GetBasicFormDefinition(nameof(TrafficRuleInfo.TrafficRuleID));
        Add(form, nameof(TrafficRuleInfo.TrafficRuleGUID), FieldDataType.Guid);
        Add(form, nameof(TrafficRuleInfo.TrafficRuleName), FieldDataType.Text, TrafficRuleInfo.NameMaxLength);
        Add(form, nameof(TrafficRuleInfo.TrafficRuleConditions), FieldDataType.LongText, allowEmpty: true);
        Add(form, nameof(TrafficRuleInfo.TrafficRuleLastModified), FieldDataType.DateTime);
        return form;
    }

    /// <summary>Takes the exclusive install lock for the length of the transaction.</summary>
    /// <param name="connection">The connection that owns the lock.</param>
    /// <param name="transaction">The transaction that owns the lock.</param>
    /// <exception cref="TimeoutException">The lock was not granted in time.</exception>
    private static void AcquireLock(SqlConnection connection, SqlTransaction transaction)
    {
        using var command = new SqlCommand("sp_getapplock", connection, transaction)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = (LockTimeoutMs / 1000) + 30,
        };
        command.Parameters.AddWithValue("@Resource", LockResource);
        command.Parameters.AddWithValue("@LockMode", "Exclusive");
        command.Parameters.AddWithValue("@LockOwner", "Transaction");
        command.Parameters.AddWithValue("@LockTimeout", LockTimeoutMs);
        var result = command.Parameters.Add("@Result", SqlDbType.Int);
        result.Direction = ParameterDirection.ReturnValue;
        command.ExecuteNonQuery();

        if ((int)result.Value < 0)
        {
            throw new TimeoutException($"sp_getapplock '{LockResource}' returned {result.Value}.");
        }
    }

    /// <summary>Creates the module row when missing, and corrects it when it differs.</summary>
    /// <returns>The module row.</returns>
    private ResourceInfo EnsureResource()
    {
        var resource = resources.Get().WhereEquals(nameof(ResourceInfo.ResourceName), ResourceName).FirstOrDefault() ?? new ResourceInfo();
        resource.ResourceName = ResourceName;
        resource.ResourceDisplayName = "Report dashboards";
        resource.ResourceDescription = "Storage of XperienceCommunity.Reporting (dashboards, their tiles, views, drafts and subscriptions).";
        resource.ResourceIsInDevelopment = false;
        if (resource.HasChanged)
        {
            resources.Set(resource);
        }

        return resource;
    }

    /// <summary>Creates a class and its table when missing, otherwise adds any declared columns it lacks. Writes nothing when nothing differs.</summary>
    /// <param name="resource">The module the class belongs to.</param>
    /// <param name="typeInfo">The class's type information.</param>
    /// <param name="displayName">The class's display name.</param>
    /// <param name="declared">The columns this build expects.</param>
    private static void EnsureClass(ResourceInfo resource, ObjectTypeInfo typeInfo, string displayName, FormInfo declared)
    {
        var dataClass = DataClassInfoProvider.GetDataClassInfo(typeInfo.ObjectClassName);
        var form = declared;
        if (dataClass is null)
        {
            dataClass = DataClassInfo.New(typeInfo.ObjectType);
        }
        else
        {
            // Add-only: installed columns and their data are never dropped or retyped here.
            form = new FormInfo(dataClass.ClassFormDefinition);
            form.CombineWithForm(declared, new CombineWithFormSettings());
        }

        dataClass.ClassName = typeInfo.ObjectClassName;
        dataClass.ClassTableName = TableName(typeInfo.ObjectClassName);
        dataClass.ClassDisplayName = displayName;
        dataClass.ClassType = ClassType.OTHER;
        dataClass.ClassResourceID = resource.ResourceID;
        dataClass.ClassFormDefinition = form.GetXmlDefinition();
        if (dataClass.HasChanged)
        {
            DataClassInfoProvider.SetDataClassInfo(dataClass);
        }
    }

    /// <summary>Adds one column to a form definition.</summary>
    /// <param name="form">The form definition.</param>
    /// <param name="name">The column name.</param>
    /// <param name="dataType">The <see cref="FieldDataType"/> value.</param>
    /// <param name="size">The length of a text column.</param>
    /// <param name="allowEmpty">Whether the column allows NULL.</param>
    /// <param name="defaultValue">The column's default value; null for none.</param>
    private static void Add(FormInfo form, string name, string dataType, int size = 0, bool allowEmpty = false, string? defaultValue = null) =>
        form.AddFormItem(new FormFieldInfo
        {
            Name = name,
            DataType = dataType,
            Size = size,
            AllowEmpty = allowEmpty,
            DefaultValue = defaultValue,
            Visible = true,
            Enabled = true,
        }, -1);
}
