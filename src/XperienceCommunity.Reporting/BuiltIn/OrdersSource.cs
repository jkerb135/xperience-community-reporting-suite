using System.Globalization;

using CMS.Commerce;
using CMS.DataEngine;
using CMS.Globalization;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Base.FormAnnotations;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<OrdersSource>(
    OrdersSource.Identifier,
    "Orders",
    Description = "Orders of your store, their value and customers, by status, payment, shipping and country.",
    IconName = Icons.ShoppingCart,
    Permission = ReportingPermissions.MarketingData,
    Filters = [ReportingFilters.Country])]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Orders by the day they were placed. Xperience doesn't store which statuses mean "paid", so the tile's settings choose which ones count.</summary>
/// <param name="options">Gives the currency of the amounts.</param>
internal sealed class OrdersSource(IOptions<ReportingOptions> options) : SqlReportDataSource<OrdersSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.Orders";

    /// <summary>
    /// The orders with their status and billing country, one row per order. An order without a status, address or country stays in, and only the
    /// first billing address counts, so that no order counts twice.
    /// </summary>
    internal const string Orders = "Commerce_Order o"
        + " LEFT JOIN Commerce_OrderStatus s ON s.OrderStatusID = o.OrderOrderStatusID"
        + " OUTER APPLY (SELECT TOP 1 a.OrderAddressCountryID FROM Commerce_OrderAddress a"
        + " WHERE a.OrderAddressOrderID = o.OrderID AND a.OrderAddressType = 'billing' ORDER BY a.OrderAddressID) billing"
        + " LEFT JOIN CMS_Country co ON co.CountryID = billing.OrderAddressCountryID";

    /// <summary>The column this source adds for the customer.</summary>
    private const string CustomerColumn = "XperienceReportingCustomer";

    /// <summary>The orders with their customer's name and email address, or whichever of them is known.</summary>
    private const string OrdersWithCustomer = Orders
        + " LEFT JOIN Commerce_Customer c ON c.CustomerID = o.OrderCustomerID"
        + " CROSS APPLY (SELECT NULLIF(LTRIM(RTRIM(CONCAT(c.CustomerFirstName, ' ', c.CustomerLastName))), '') AS Name, NULLIF(c.CustomerEmail, '') AS Email) person"
        + $" CROSS APPLY (SELECT COALESCE(person.Name + ' (' + person.Email + ')', person.Email, person.Name) AS {CustomerColumn}) customer";

    /// <summary>Declares the order date, what orders can be grouped by, their counts and amounts, and detail rows.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From(OrdersWithCustomer)
        .TimeDimension("Created", "Order date", $"o.{nameof(OrderInfo.OrderCreatedWhen)}")
        .Dimension("Status", "Status", $"s.{nameof(OrderStatusInfo.OrderStatusDisplayName)}")
        .Dimension("PaymentMethod", "Payment method", $"o.{nameof(OrderInfo.OrderPaymentMethodDisplayName)}")
        .Dimension("ShippingMethod", "Shipping method", $"o.{nameof(OrderInfo.OrderShippingMethodDisplayName)}")
        .Dimension("Country", "Country", $"co.{nameof(CountryInfo.CountryDisplayName)}")
        .LinksTo(ReportingFilters.Country, $"billing.{nameof(OrderAddressInfo.OrderAddressCountryID)}")
        .OnMap($"co.{nameof(CountryInfo.CountryTwoLetterCode)}")
        .Dimension("Customer", "Customer", $"customer.{CustomerColumn}")
        .Measure("Orders", "Orders", "COUNT(*)", ReportFormat.Number)
        .Measure("OrderValue", "Order value", $"SUM(o.{nameof(OrderInfo.OrderGrandTotal)})", ReportFormat.SiteCurrency)
        .Measure("AverageOrderValue", "Average order value", $"AVG(o.{nameof(OrderInfo.OrderGrandTotal)})", ReportFormat.SiteCurrency, additive: false)
        .Measure("Customers", "Customers", $"COUNT(DISTINCT o.{nameof(OrderInfo.OrderCustomerID)})", ReportFormat.Number, additive: false)
        .Measure("Tax", "Tax", $"SUM(o.{nameof(OrderInfo.OrderTotalTax)})", ReportFormat.SiteCurrency)
        .Measure("Shipping", "Shipping", $"SUM(o.{nameof(OrderInfo.OrderTotalShipping)})", ReportFormat.SiteCurrency)
        .Rows();

    /// <summary>Gives the columns of an order in the Rows view.</summary>
    /// <param name="settings">Not used: the columns are the same for every tile.</param>
    /// <param name="cancellationToken">Not used: nothing is read.</param>
    /// <returns>The columns.</returns>
    public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(OrdersSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportColumn>>(
        [
            new(nameof(OrderInfo.OrderCreatedWhen), "Order date", ReportFormat.Text),
            new(nameof(OrderInfo.OrderNumber), "Order number", ReportFormat.Text),
            new(CustomerColumn, "Customer", ReportFormat.Text),
            new(nameof(OrderStatusInfo.OrderStatusDisplayName), "Status", ReportFormat.Text),
            new(nameof(CountryInfo.CountryDisplayName), "Country", ReportFormat.Text),
            new(nameof(OrderInfo.OrderGrandTotal), "Order value", ReportFormat.SiteCurrency.InCurrency(options.Value.CurrencyCode)),
        ]);

    /// <summary>Keeps the orders with the chosen statuses and of the selected country.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">The query, with the selected filter values.</param>
    /// <param name="settings">The tile's settings.</param>
    public override void Where(WhereCondition where, ReportQuery query, OrdersSettings settings) => Narrow(where, query, settings);

    /// <summary>Keeps the orders of <see cref="Orders"/> with the chosen statuses and the selected billing country.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">The query, with the selected filter values.</param>
    /// <param name="settings">The tile's settings.</param>
    internal static void Narrow(WhereCondition where, ReportQuery query, OrdersSettings settings)
    {
        if (settings.OrderStatuses?.ToList() is { Count: > 0 } statuses)
        {
            where.WhereIn($"s.{nameof(OrderStatusInfo.OrderStatusName)}", statuses);
        }

        if (query.Context.Filters.TryGetValue(ReportingFilters.Country, out string? country))
        {
            where.WhereEquals($"billing.{nameof(OrderAddressInfo.OrderAddressCountryID)}", int.Parse(country, CultureInfo.InvariantCulture));
        }
    }
}

/// <summary>The settings of an Orders or Products sold tile.</summary>
public sealed class OrdersSettings : IReportSettings
{
    /// <summary>Gets or sets the code names of the order statuses to count, the same on every environment; empty for every status, paid or not.</summary>
    [GeneralSelectorComponent(typeof(OrderStatusOptions), Label = "Order statuses",
        ExplanationText = "Leave empty for all statuses, also of orders that were canceled or not paid.", Order = 1)]
    public IEnumerable<string> OrderStatuses { get; set; } = [];
}

/// <summary>Lists the order statuses for the Order statuses setting.</summary>
/// <param name="statuses">Reads order statuses.</param>
internal sealed class OrderStatusOptions(IInfoProvider<OrderStatusInfo> statuses) : CodeNameOptions<OrderStatusInfo>(statuses);
