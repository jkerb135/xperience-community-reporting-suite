---
title: Filters
parent: Developers
nav_order: 60
---

# Filters

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Add a drop-down to the dashboard's **Filters** side panel, such as a website channel or a payment method, that narrows every tile whose data source or widget reads it. Write one filter class, register it once, and name it in each registration that should follow it.

## Register a filter

<!-- sample: Filters.cs#payment-method-registration -->
```csharp
[assembly: RegisterReportFilter<PaymentMethodFilter>(PaymentMethodFilter.Identifier, "Payment method")]
```

`RegisterReportFilter<TFilter>(identifier, displayName)`:

- `identifier` is unique among filters, ignoring case. Keep it in a constant on the filter class, as here, so registrations can name it.
- `displayName` is the drop-down's label in the Filters panel.

The filter appears in a dashboard's Filters panel, opened by the **Filter** button, when at least one of its tiles reads it.

### Filters that come with the library

| Filter | Constant | Value | Read by |
|---|---|---|---|
| Country | `ReportingFilters.Country` | The ID of a Kentico country (`CountryID`) | Contacts, Activities |
| Channel | `ReportingFilters.Channel` | The ID of a channel (`ChannelID`) | Activities |

Name these in your own registrations, for example `Filters = [ReportingFilters.Country]`, instead of writing a country or channel filter of your own. A dashboard then has one **Country** drop-down for all its tiles; two filters with the same label would be two drop-downs.

## Give the options

Derive from `ReportFilter` and return the options:

<!-- sample: Filters.cs#payment-method-filter -->
```csharp
/// <summary>A drop-down in the dashboard's Filters panel that narrows order tiles to one payment method.</summary>
/// <param name="paymentMethods">Reads the store's payment methods.</param>
public sealed class PaymentMethodFilter(IInfoProvider<PaymentMethodInfo> paymentMethods) : ReportFilter
{
    /// <summary>The filter's identifier, which data sources and widgets name in their <c>Filters</c>.</summary>
    public const string Identifier = "DancingGoat.PaymentMethod";

    /// <summary>Gives one choice per payment method; the library adds "All". Reads the database.</summary>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The choices by display name; each value is the payment method's ID.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(CancellationToken cancellationToken) =>
        [.. (await paymentMethods.Get()
                .OrderBy(nameof(PaymentMethodInfo.PaymentMethodDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(method => new ReportFilterOption(method.PaymentMethodID.ToString(CultureInfo.InvariantCulture), method.PaymentMethodDisplayName))];
}
```

- `ReportFilterOption(Value, Label)`: `Value` is what data sources receive and what the dashboard's URL holds; `Label` is what marketers see.
- Return the options in display order. The library adds **All** first; don't return an empty value.
- A filter is a single-choice drop-down.
- The filter is created through dependency injection, scoped to the request, so it can read the database.

`GetOptions` runs whenever the dashboard page loads, and on every tile load that has a value for the filter, to check the value. Keep it fast.

## Use it in a data source or widget

Name the filter in the registration's `Filters`, as the **Orders** registration does:

<!-- sample: SqlDataSources.cs#orders-registration -->
```csharp
[assembly: RegisterReportDataSource<OrdersSource>(
    "DancingGoat.Orders",
    "Orders",
    Description = "Orders of the Dancing Goat store: count, revenue and customers.",
    IconName = Icons.ShoppingCart,
    Permission = ReportingPermissions.MarketingData,
    Filters = [PaymentMethodFilter.Identifier],
    CacheMinutes = 15,
    AllowAssistant = true)]
```

A filter named in `Filters` must be registered: a missing one stops the site at startup with "the filter '...' is not registered" ([Troubleshooting › Startup errors](troubleshooting.md#startup-errors)).

A tile whose data source or widget doesn't read a filter ignores it, and says so under its title: "Not filtered by Payment method" ([Reading a dashboard › Not filtered by](reading-a-dashboard.md#not-filtered-by)).

## Read the selected value

The value arrives in `ReportContext.Filters`, keyed by the filter's identifier, ignoring case. The **Orders** data source reads it in `Where`:

<!-- sample: SqlDataSources.cs#orders-where -->
```csharp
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
    if (query.Context.Filters.TryGetValue(PaymentMethodFilter.Identifier, out string? paymentMethod))
    {
        where.WhereEquals($"o.{nameof(OrderInfo.OrderPaymentMethodID)}", int.Parse(paymentMethod, CultureInfo.InvariantCulture));
    }
}
```

What you can rely on:

| Case | `Filters` |
|---|---|
| The filter is at **All** | Has no entry for it. |
| A value is selected | Has the value, which is always one of `GetOptions`' values. The library refuses any other value before your code runs, and the tile shows "A filter value is not one of the filter's options." |
| A filter you didn't name in `Filters` | Never has an entry, even when it's selected on the dashboard. |

Still pass the value as a parameter, as `WhereEquals` does above, and parse it with the invariant culture.

Cached results are kept per filter value, for the filters the registration reads ([Caching and limits](caching-and-limits.md)).

### Related pages

- [Report context](report-context.md)
- [SQL data sources](sql-data-sources.md)
- [Reading a dashboard › Filter the whole dashboard](reading-a-dashboard.md#filter-the-whole-dashboard)
