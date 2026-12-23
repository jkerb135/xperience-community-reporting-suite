using CMS.Commerce;
using CMS.DataEngine;
using CMS.Globalization;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting;
using XperienceCommunity.Reporting.BuiltIn;

[assembly: RegisterReportDataSource<ProductsSoldSource>(
    ProductsSoldSource.Identifier,
    "{$xperiencecommunity.reporting.sources.productssold.displayname$}",
    Description = "{$xperiencecommunity.reporting.sources.productssold.description$}",
    IconName = Icons.Box,
    Permission = ReportingPermissions.MarketingData,
    Filters = [ReportingFilters.Country],
    AllowAssistant = true)]

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Ordered items by the day of their order, for the same orders as <see cref="OrdersSource"/>.</summary>
internal sealed class ProductsSoldSource : SqlReportDataSource<OrdersSettings>
{
    /// <summary>The identifier of the data source.</summary>
    public const string Identifier = "XperienceReporting.ProductsSold";

    /// <summary>
    /// The latest name each SKU was ordered under, so that a renamed product stays one product. SKUs that share a name get the SKU added, or they
    /// would be counted as one.
    /// </summary>
    private const string Products = "(SELECT n.OrderItemSKU, CASE WHEN COUNT(*) OVER (PARTITION BY n.OrderItemName) = 1 THEN n.OrderItemName"
        + " ELSE ISNULL(n.OrderItemName + ' ', '') + '(' + n.OrderItemSKU + ')' END AS ProductLabel"
        + " FROM (SELECT OrderItemSKU, OrderItemName, ROW_NUMBER() OVER (PARTITION BY OrderItemSKU ORDER BY OrderItemID DESC) AS Position"
        + " FROM Commerce_OrderItem WHERE OrderItemSKU <> '') n WHERE n.Position = 1)";

    /// <summary>Declares the order date, what items can be grouped by, and units, sales and orders.</summary>
    /// <param name="source">Collects the table and the fields.</param>
    public override void Describe(SqlReportDataSourceBuilder source) => source
        .From($"{OrdersSource.Orders} INNER JOIN Commerce_OrderItem i ON i.OrderItemOrderID = o.OrderID"
            + $" LEFT JOIN {Products} product ON product.OrderItemSKU = i.OrderItemSKU")
        .Reads<OrderInfo>("o")
        .Reads<OrderStatusInfo>("s")
        .Reads<CountryInfo>("co")
        .Reads<OrderItemInfo>("i")
        .TimeDimension("Created", "{$xperiencecommunity.reporting.sources.productssold.orderdate$}", $"o.{nameof(OrderInfo.OrderCreatedWhen)}")
        .Dimension("Product", "{$xperiencecommunity.reporting.sources.productssold.product$}", $"ISNULL(product.ProductLabel, i.{nameof(OrderItemInfo.OrderItemName)})")
        .Dimension("Sku", "{$xperiencecommunity.reporting.sources.productssold.sku$}", $"i.{nameof(OrderItemInfo.OrderItemSKU)}")
        .Dimension("Status", "{$xperiencecommunity.reporting.sources.productssold.status$}", $"s.{nameof(OrderStatusInfo.OrderStatusDisplayName)}")
        .Dimension("Country", "{$xperiencecommunity.reporting.sources.productssold.country$}", $"co.{nameof(CountryInfo.CountryDisplayName)}")
        .LinksTo(ReportingFilters.Country, $"billing.{nameof(OrderAddressInfo.OrderAddressCountryID)}")
        .OnMap($"co.{nameof(CountryInfo.CountryTwoLetterCode)}")
        .FilterBy(ReportingFilters.Country, $"billing.{nameof(OrderAddressInfo.OrderAddressCountryID)}")
        .Measure("Units", "{$xperiencecommunity.reporting.sources.productssold.units$}", $"SUM(i.{nameof(OrderItemInfo.OrderItemQuantity)})", ReportFormat.Number)
        .Measure("Sales", "{$xperiencecommunity.reporting.sources.productssold.sales$}", $"SUM(i.{nameof(OrderItemInfo.OrderItemTotalPrice)})", ReportFormat.SiteCurrency)
        .Measure("Orders", "{$xperiencecommunity.reporting.sources.productssold.orders$}", $"COUNT(DISTINCT o.{nameof(OrderInfo.OrderID)})", ReportFormat.Number, additive: false, zeroWhenEmpty: true);

    /// <summary>Keeps the items of orders with the chosen statuses.</summary>
    /// <param name="where">Collects the conditions.</param>
    /// <param name="query">Not used.</param>
    /// <param name="settings">The tile's settings.</param>
    public override void Where(WhereCondition where, ReportQuery query, OrdersSettings settings) => OrdersSource.Narrow(where, settings);
}
