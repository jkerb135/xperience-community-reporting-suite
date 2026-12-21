#nullable enable

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Commerce;
using CMS.DataEngine;
using CMS.FormEngine;
using CMS.OnlineForms;

using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.Authentication;
using Kentico.Xperience.Admin.Base.FormAnnotations;

using XperienceCommunity.Reporting;

// docs:start orders-registration
[assembly: RegisterReportDataSource<OrdersSource>(
    "DancingGoat.Orders",
    "Orders",
    Description = "Orders of the Dancing Goat store: count, revenue and customers.",
    IconName = Icons.ShoppingCart,
    Permission = ReportingPermissions.MarketingData,
    Filters = [PaymentMethodFilter.Identifier],
    CacheMinutes = 15)]
// docs:end orders-registration

namespace DancingGoat.Reporting.Docs;

// docs:start orders-source
/// <summary>Orders of the store, read with SQL the library writes from the expressions declared here.</summary>
public sealed class OrdersSource : SqlReportDataSource<OrdersSettings>
{
    /// <summary>Declares the tables and every field with its SQL expression.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From("Commerce_Order o"
            + " INNER JOIN Commerce_OrderStatus s ON s.OrderStatusID = o.OrderOrderStatusID"
            + " LEFT JOIN Commerce_Customer c ON c.CustomerID = o.OrderCustomerID")
        .TimeDimension("Created", "Order date", $"o.{nameof(OrderInfo.OrderCreatedWhen)}")
        .Dimension("Status", "Status", $"s.{nameof(OrderStatusInfo.OrderStatusDisplayName)}")
        .Dimension("PaymentMethod", "Payment method", $"o.{nameof(OrderInfo.OrderPaymentMethodDisplayName)}")
        .Dimension("ShippingMethod", "Shipping method", $"o.{nameof(OrderInfo.OrderShippingMethodDisplayName)}")
        .Measure("Orders", "Orders", "COUNT(*)", ReportFormat.Number)
        .Measure("Revenue", "Revenue", $"SUM(o.{nameof(OrderInfo.OrderGrandTotal)})", ReportFormat.Currency("USD"))
        .Measure("AverageOrder", "Average order", $"AVG(o.{nameof(OrderInfo.OrderGrandTotal)})", ReportFormat.Currency("USD"), additive: false)
        .Measure("Customers", "Customers", $"COUNT(DISTINCT o.{nameof(OrderInfo.OrderCustomerID)})", ReportFormat.Number, additive: false)
        .Rows();
    // docs:end orders-source

    // docs:start orders-where
    /// <summary>Narrows every query to the tile's settings and the selected payment method; each value becomes a query parameter.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">The query, with the selected filter values.</param>
    /// <param name="settings">The tile's settings.</param>
    public override void Where(WhereCondition where, ReportQuery query, OrdersSettings settings)
    {
        if (!string.IsNullOrEmpty(settings.OrderStatus))
        {
            where.WhereEquals($"s.{nameof(OrderStatusInfo.OrderStatusName)}", settings.OrderStatus);
        }

        if (settings.PaymentMethods?.ToList() is { Count: > 0 } paymentMethods)
        {
            where.WhereIn($"o.{nameof(OrderInfo.OrderPaymentMethodID)}", paymentMethods);
        }

        if (settings.OnlyLargeOrders && settings.MinimumTotal is int minimumTotal)
        {
            where.WhereGreaterOrEquals($"o.{nameof(OrderInfo.OrderGrandTotal)}", minimumTotal);
        }

        // The library has already checked that the value is one of the filter's options, so it is a payment method ID.
        if (query.Context.Filters.TryGetValue(PaymentMethodFilter.Identifier, out var paymentMethod))
        {
            where.WhereEquals($"o.{nameof(OrderInfo.OrderPaymentMethodID)}", int.Parse(paymentMethod, CultureInfo.InvariantCulture));
        }
    }
    // docs:end orders-where

    // docs:start orders-row-columns
    /// <summary>Gives the detail columns of the Rows view. Only the customer's email identifies a person.</summary>
    /// <param name="settings">The tile's settings; the columns don't depend on them.</param>
    /// <param name="cancellationToken">Not used: the columns are fixed.</param>
    /// <returns>The columns, each a column name of the tables in <c>From</c>.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(OrdersSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>(
        [
            new(nameof(OrderInfo.OrderNumber), "Order number", ReportFormat.Text) { IsPersonalData = false },
            new(nameof(OrderInfo.OrderCreatedWhen), "Order date", ReportFormat.Text) { IsPersonalData = false },
            new(nameof(OrderInfo.OrderGrandTotal), "Grand total", ReportFormat.Currency("USD")) { IsPersonalData = false },
            new(nameof(CustomerInfo.CustomerEmail), "Customer email", ReportFormat.Text),
        ]);
    // docs:end orders-row-columns
}

// docs:start form-entries-source
/// <summary>
/// Submissions of one Form Builder form. Every form has its own table, so the table comes from the tile's settings, looked up from Kentico's
/// form and class records rather than taken from the settings' text.
/// </summary>
/// <param name="forms">Reads Form Builder forms.</param>
/// <param name="classes">Reads the classes that hold each form's table and fields.</param>
public sealed class FormEntriesSource(IInfoProvider<BizFormInfo> forms, IInfoProvider<DataClassInfo> classes) : SqlReportDataSource<FormEntriesSettings>
{
    /// <summary>Declares the submission date, a count and detail rows. Until a form is chosen, the source reads an empty table.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From("(SELECT CAST(NULL AS datetime2) AS FormInserted WHERE 1 = 0) f")
        .TimeDimension("Submitted", "Submitted", "f.FormInserted")
        .Measure("Submissions", "Submissions", "COUNT(*)", ReportFormat.Number)
        .Rows();

    /// <summary>Picks the chosen form's table. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The form's table with the alias <c>f</c>, or null for the empty table when no form is chosen or the form was deleted.</returns>
    public override string? From(FormEntriesSettings settings) =>
        FindFormClass(settings) is { } formClass ? $"{formClass.ClassTableName} f" : null;
    // docs:end form-entries-source

    // docs:start form-entries-workspaces
    /// <summary>Names the chosen form's workspace, so only users who can view its forms get data. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Not used: the form is read synchronously.</param>
    /// <returns>The form's workspace; none when no form is chosen or the form was deleted.</returns>
    public override Task<IReadOnlyList<ReportWorkspace>> GetWorkspaces(FormEntriesSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult(FindForm(settings).GetWorkspaces());
    // docs:end form-entries-workspaces

    // docs:start form-entries-row-columns
    /// <summary>Gives the submission date and the chosen form's fields, at most 10 columns in all. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <param name="cancellationToken">Not used: the form's definition is read synchronously.</param>
    /// <returns>The columns; only the submission date when no form is chosen.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(FormEntriesSettings settings, CancellationToken cancellationToken)
    {
        // A table tile holds at most 10 columns: the date, then the form's first 9 fields. Every field a visitor fills in is personal data.
        var fields = FindFormClass(settings) is { } formClass
            ? FormHelper.GetFormInfo(formClass.ClassName, false).GetFields(true, true)
                .Where(field => !field.PrimaryKey && !field.System)
                .Take(9)
                .Select(field => new ReportColumn(field.Name, field.GetDisplayName(null) ?? field.Name, ReportFormat.Text))
            : [];

        return Task.FromResult<IReadOnlyList<ReportColumn>>(
            [new("FormInserted", "Submitted", ReportFormat.Text) { IsPersonalData = false }, .. fields]);
    }
    // docs:end form-entries-row-columns

    /// <summary>Finds the class of the chosen form. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The form's class, or null when no form is chosen or the form no longer exists.</returns>
    private DataClassInfo? FindFormClass(FormEntriesSettings settings) =>
        FindForm(settings) is { } form ? classes.Get(form.FormClassID) : null;

    /// <summary>Finds the chosen form. Reads the database.</summary>
    /// <param name="settings">The tile's settings.</param>
    /// <returns>The form, or null when no form is chosen or the form no longer exists.</returns>
    private BizFormInfo? FindForm(FormEntriesSettings settings) =>
        string.IsNullOrEmpty(settings.FormName) ? null : forms.Get(settings.FormName);
}

// docs:start form-entries-settings
/// <summary>The settings of a form submissions tile: which form to read.</summary>
public sealed class FormEntriesSettings : IReportSettings
{
    /// <summary>Gets or sets the code name of the form.</summary>
    [DropDownComponent(Label = "Form", DataProviderType = typeof(FormOptionsProvider), Placeholder = "Choose a form")]
    [RequiredValidationRule(ErrorMessage = "Choose a form.")]
    public string? FormName { get; set; }
}

/// <summary>Lists the Form Builder forms the user can view for the Form drop-down.</summary>
/// <param name="forms">Reads Form Builder forms.</param>
/// <param name="users">Gives the signed-in user.</param>
/// <param name="permissions">Evaluates the user's access to the forms' workspaces.</param>
public sealed class FormOptionsProvider(IInfoProvider<BizFormInfo> forms, IAuthenticatedUserAccessor users, IWorkspacePermissionEvaluator permissions)
    : IDropDownOptionsProvider
{
    /// <summary>Gives one option per form, by display name. Reads the database.</summary>
    /// <returns>The options; the value is the form's code name.</returns>
    public async Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        (await forms.ListViewable(users, permissions))
            .Select(form => new DropDownOptionItem { Value = form.FormName, Text = form.FormDisplayName });
}
// docs:end form-entries-settings
