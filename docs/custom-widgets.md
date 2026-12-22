---
title: Custom widgets
parent: Developers
nav_order: 70
---

# Custom widgets

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Build a tile that dimensions and measures can't express: a funnel from two tables, a figure from an outside service, a ratio of two queries. A custom widget returns a finished result in one of five shapes, and the library draws it. Marketers find it under **Custom widgets** in the **Add tile** dialog; it has no view to choose.

Prefer a data source when you can: one data source gives marketers every view, grouping and measure, while a widget shows one thing.
{: .developer }

## Register a widget

<!-- sample: CustomWidgets.cs#carts-and-orders-registration -->
```csharp
[assembly: RegisterReportWidget<CartsAndOrdersWidget>(
    "DancingGoat.CartsAndOrders",
    "Carts and orders",
    Description = "Shopping carts changed in the range next to the orders placed and fulfilled.",
    IconName = Icons.Funnel,
    DefaultWidth = 6,
    DefaultHeight = 4)]
```

`RegisterReportWidget<TWidget>` takes the same arguments and members as `RegisterReportDataSource` ([Writing a data source › Register it](writing-a-data-source.md#register-it)), and the identifier is unique across data sources and widgets. Here the tile starts 6 columns wide and 4 rows high.

## Write a widget

Derive from `ReportWidget`, or from `ReportWidget<TProperties>` for a widget marketers configure, and override `Load`:

<!-- sample: CustomWidgets.cs#carts-and-orders-widget -->
```csharp
/// <summary>The properties marketers set on a Carts and orders tile.</summary>
public sealed class CartsAndOrdersProperties : IReportWidgetProperties
{
    /// <summary>Gets or sets whether the tile draws a donut instead of bars.</summary>
    [CheckBoxComponent(Label = "Show as a donut")]
    public bool Donut { get; set; }
}

/// <summary>
/// Three counts from two tables that no single data source describes: carts changed in the range, orders placed, and orders fulfilled.
/// </summary>
/// <param name="carts">Reads shopping carts.</param>
/// <param name="orders">Reads orders.</param>
/// <param name="statuses">Reads order statuses.</param>
public sealed class CartsAndOrdersWidget(IInfoProvider<ShoppingCartInfo> carts, IInfoProvider<OrderInfo> orders, IInfoProvider<OrderStatusInfo> statuses)
    : ReportWidget<CartsAndOrdersProperties>
{
    /// <summary>Counts carts and orders in the selected range. Reads the database.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="properties">The tile's properties.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>Three bars or slices, or the no-data message when all three counts are 0.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CartsAndOrdersProperties properties, CancellationToken cancellationToken)
    {
        // Whole days: from the first day, up to but not including the day after the last.
        var from = context.From.ToDateTime(TimeOnly.MinValue);
        var to = context.To.AddDays(1).ToDateTime(TimeOnly.MinValue);

        int cartCount = await carts.Get()
            .WhereGreaterOrEquals(nameof(ShoppingCartInfo.ShoppingCartModifiedWhen), from)
            .WhereLessThan(nameof(ShoppingCartInfo.ShoppingCartModifiedWhen), to)
            .GetCountAsync(cancellationToken);
        var placed = orders.Get()
            .WhereGreaterOrEquals(nameof(OrderInfo.OrderCreatedWhen), from)
            .WhereLessThan(nameof(OrderInfo.OrderCreatedWhen), to);
        int orderCount = await placed.GetCountAsync(cancellationToken);
        int fulfilledCount = await placed
            .WhereIn(nameof(OrderInfo.OrderOrderStatusID), statuses.Get()
                .WhereEquals(nameof(OrderStatusInfo.OrderStatusName), "Fulfilled")
                .Column(nameof(OrderStatusInfo.OrderStatusID)))
            .GetCountAsync(cancellationToken);

        if (cartCount + orderCount == 0)
        {
            return ReportResult.Empty("No carts or orders in this range.");
        }

        return new BreakdownResult(
            [new("Carts changed", cartCount), new("Orders placed", orderCount), new("Orders fulfilled", fulfilledCount)],
            ReportFormat.Number,
            properties.Donut ? BreakdownDisplay.Donut : BreakdownDisplay.Bar);
    }
}
```

- `Load(context, properties, cancellationToken)` receives the range, the previous period, the selected filter values and whether Customer Data Platform is on ([Report context](report-context.md)), and the tile's properties.
- The properties class implements `IReportWidgetProperties` and is written like [data source settings](data-source-settings.md): form component attributes, validation rules, visibility conditions, defaults from property initializers. Its fields follow **Title** in the properties panel.
- A widget without properties derives from `ReportWidget` and overrides `Load(context, cancellationToken)` ([Report context](report-context.md) shows one).
- The widget is created through dependency injection, scoped to the request.
- Pass `cancellationToken` to every call that takes one; it's canceled at the tile's timeout.

## Result shapes and their limits

Return one of these from `Load`. A result over its limits is refused, not cut: the tile shows an error and the refusal is logged with the reason ([Troubleshooting › When a tile fails](troubleshooting.md#when-a-tile-fails)).

| Shape | Constructor | Drawn as | Limits |
|---|---|---|---|
| Number | `KpiResult(value, previousValue, format)` | A big figure; with `previousValue`, the change against it | `format` isn't `ReportFormat.Text`. Pass null as `previousValue` for no comparison. |
| Series | `SeriesResult(series, format)` with `ReportSeries(Name, Points)` and `ReportPoint(Day, Value)` | A line chart, one line per series | 1 to 6 series (`SeriesResult.MaxSeries`); each named, with no more points than the range has days; `format` isn't text. |
| Breakdown | `BreakdownResult(rows, format, display)` with `ReportBreakdownRow(Label, Value)` | `BreakdownDisplay.Bar` (the default), `Donut`, `Map` or `Funnel` | Each row labeled; `format` isn't text. Bar and Donut: at most 50 rows (`BreakdownResult.MaxRows`). Map and Funnel: [below](#map-and-funnel). |
| Table | `TableResult(columns, rows)` with `ReportTableColumn(Header, Format)` | A table | 1 to 10 columns (`TableResult.MaxColumns`), at most 500 rows (`TableResult.MaxRows`), one cell per column. A text column holds strings; other columns hold `int`, `long`, `decimal` or finite `double`. Null fits anywhere. |
| No data | `ReportResult.Empty(message)` | The no-data message, with your text | |

Values are `decimal`. Formats: `ReportFormat.Number`, `Percent` (0.25 shows as 25 %), `Duration` (seconds), `Currency("USD")` with a three-letter code, and `Text` for table columns only.

Return `Empty` with a message that says what's missing, as the sample does, rather than a chart of zeros.

## Map and funnel

A `BreakdownResult` can also be drawn as a world map or as a funnel.

![The Coffee sampler funnel tile: a two-step funnel with each step's value and the second step's rates](assets/images/views/funnel.png)

The example site's **Coffee sampler funnel** widget (`Reporting/Examples/CoffeeSamplerFunnelWidget.cs`) returns this funnel unless **Show conversion rates** is checked, which returns a table.

**Funnel.** Return `new BreakdownResult(rows, format, BreakdownDisplay.Funnel)`.

- Steps are drawn top to bottom in the order you return them, never sorted.
- Each step lists its value; from the second step on, also "X% of the first · Y% from the previous". There is no rate against a step of 0; the table shows "–".
- 2 to 8 steps (`BreakdownResult.MinFunnelSteps`, `MaxFunnelSteps`) and no negative values, otherwise the tile shows an error.
- **Show as table**, CSV and emails have the columns **Step**, **Value**, **Of the first step** and **From the step before**.
- Data sources have no Funnel view, because each step is usually a different question.

**Map.** Return `new BreakdownResult(rows, format, BreakdownDisplay.Map)` and set each row's country as the optional last argument of `ReportBreakdownRow`, `CountryCode`, after `FilterValue`: two capital letters, such as `new("Germany", 12, CountryCode: "DE")`.

- A row with a null `CountryCode`, or a code the world map doesn't have, is listed under the map after **Not on the map:**. The library doesn't add such rows up or sort your rows.
- At most 300 rows (`BreakdownResult.MaxMapRows`). A code that isn't two letters A to Z, lowercase included, makes the tile show an error.
- Return one row per country.

## Link chart items to a filter

A Series or Breakdown result can link its lines, bars, slices, countries or funnel steps to a dashboard filter, so selecting one sets that filter to its value alone:

| Member | What to set |
|---|---|
| `BreakdownResult.Filter`, `SeriesResult.Filter` | The filter's identifier, such as `ReportingFilters.Country`. Set it in an object initializer. Null, the default, means no links. |
| `ReportBreakdownRow.FilterValue`, `ReportSeries.FilterValue` | The value of that filter the item stands for, passed as the optional last constructor argument. It must be one of the `Value`s of the filter's options. Null, the default, means the item has no link. |

Name the filter in the registration's `Filters`, and read the selected values from `ReportContext.Filters` in `Load`, so the tile follows the filter it sets. Each filter has a list of values, and data that matches any of them belongs in the result, so use `WhereIn` rather than `WhereEquals` ([Filters › Read the selected values](filters.md#read-the-selected-values)). A widget written for one value per filter must change ([Upgrade code that reads a filter](filters.md#upgrade-code-that-reads-a-filter)). Without the filter in `Filters`, or while the dashboard [hides](dashboards.md#hide-filters) it, the tile shows no links.

## Widgets and the result cache

The result is cached for `CacheMinutes` (5 by default) per range, filter values, properties and Customer Data Platform mode, and shared by every user allowed to see it. Don't return anything that depends on who is looking. Set `CacheMinutes = 0` for a widget whose result must always be fresh ([Caching and limits](caching-and-limits.md)).

### Related pages

- [Report context](report-context.md)
- [Data source settings](data-source-settings.md)
- [Customer Data Platform in code](developer-customer-data-platform.md)
