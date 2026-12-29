---
title: Custom widgets
parent: Developers
nav_order: 70
---

# Custom widgets

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Build a tile that dimensions and measures can't express: a funnel from two tables, a figure from an outside service, a ratio of two queries, a note on how a figure is counted. A custom widget returns a finished result in one of six shapes, and the library draws it. Marketers find it under **Widgets** in the **Add tile** dialog, beside the library's [**Text** tile](building-a-dashboard.md#add-a-text); it has no view to choose.

Prefer a data source when you can: one data source gives marketers every view, grouping and measure, while a widget shows one thing.
{: .developer }

## Register a widget

<!-- sample: CustomWidgets.cs#carts-and-orders-registration -->
```csharp
[assembly: RegisterReportWidget<CartsAndOrdersWidget>(
    "DancingGoat.CartsAndOrders",
    "Carts and orders",
    Description = "This tile shows the shopping carts changed in the range next to the orders placed and fulfilled.",
    IconName = Icons.Funnel,
    DefaultWidth = 6,
    DefaultHeight = 4)]
```

`RegisterReportWidget<TWidget>` takes the same arguments and members as `RegisterReportDataSource` ([Writing a data source › Register it](writing-a-data-source.md#register-it)), plus [`IsStatic`](#show-text), and the identifier is unique across data sources and widgets. Here the tile starts 6 columns wide and 4 rows high.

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
[RecordsPermission(OrdersApplication.IDENTIFIER)]
public sealed class CartsAndOrdersWidget(IInfoProvider<ShoppingCartInfo> carts, IInfoProvider<OrderInfo> orders, IInfoProvider<OrderStatusInfo> statuses)
    : ReportWidget<CartsAndOrdersProperties>
{
    /// <summary>The records key of the orders placed.</summary>
    private const string Placed = "placed";

    /// <summary>The records key of the orders fulfilled.</summary>
    private const string Fulfilled = "fulfilled";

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
        int orderCount = await Orders(context, onlyFulfilled: false).GetCountAsync(cancellationToken);
        int fulfilledCount = await Orders(context, onlyFulfilled: true).GetCountAsync(cancellationToken);

        if (cartCount + orderCount == 0)
        {
            return ReportResult.Empty("No carts or orders in this range.");
        }

        return new BreakdownResult(
            [
                // No key, so no records: people who can view orders can't open carts anywhere in the administration.
                new("Carts changed", cartCount),
                new("Orders placed", orderCount) { RecordsKey = Placed },
                new("Orders fulfilled", fulfilledCount) { RecordsKey = Fulfilled },
            ],
            ReportFormat.Number,
            properties.Donut ? BreakdownDisplay.Donut : BreakdownDisplay.Bar);
    }

    /// <summary>Lists the orders of a bar. Reads the database.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="recordsKey">The bar's key.</param>
    /// <param name="properties">Not used: the donut has the same orders.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The orders, newest first, with one row more than a table shows when there are others.</returns>
    /// <exception cref="ArgumentException">When the key isn't one the widget gave.</exception>
    public override async Task<TableResult> LoadRecords(ReportContext context, string recordsKey, CartsAndOrdersProperties properties, CancellationToken cancellationToken)
    {
        if (recordsKey is not (Placed or Fulfilled))
        {
            throw new ArgumentException("The tile has no such bar.", nameof(recordsKey));
        }

        var found = await Orders(context, onlyFulfilled: recordsKey == Fulfilled)
            .OrderByDescending(nameof(OrderInfo.OrderCreatedWhen))
            .TopN(TableResult.MaxRows + 1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);

        return new TableResult(
            [new("Order date", ReportFormat.Text), new("Number", ReportFormat.Text), new("Total", ReportFormat.Currency("USD"))],
            [.. found.Select(order => new object?[]
            {
                order.OrderCreatedWhen, order.OrderNumber, order.OrderGrandTotal,
            })]);
    }

    /// <summary>Builds the query of the orders placed in the range.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="onlyFulfilled">Whether to keep only the fulfilled ones.</param>
    /// <returns>The query, not yet run.</returns>
    private ObjectQuery<OrderInfo> Orders(ReportContext context, bool onlyFulfilled)
    {
        var placed = orders.Get()
            .WhereGreaterOrEquals(nameof(OrderInfo.OrderCreatedWhen), context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(nameof(OrderInfo.OrderCreatedWhen), context.To.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return onlyFulfilled
            ? placed.WhereIn(nameof(OrderInfo.OrderOrderStatusID), statuses.Get()
                .WhereEquals(nameof(OrderStatusInfo.OrderStatusName), "Fulfilled")
                .Column(nameof(OrderStatusInfo.OrderStatusID)))
            : placed;
    }
}
```

- `Load(context, properties, cancellationToken)` receives the range, the previous period, the selected filter values and whether Customer Data Platform is on ([Report context](report-context.md)), and the tile's properties.
- The properties class implements `IReportWidgetProperties` and is written like [data source settings](data-source-settings.md), with form component attributes, validation rules, visibility conditions and defaults from property initializers. Its fields follow **Title** in the properties panel.
- A widget without properties derives from `ReportWidget` and overrides `Load(context, cancellationToken)` ([Report context](report-context.md) shows one).
- The widget is created through dependency injection, scoped to the request.
- Pass `cancellationToken` to every call that takes one; it's canceled at the tile's timeout.

## Shape rows with ReportData

Use `ReportData` when your widget has rows and needs grouping, week or month buckets, top N, **Other** or totals. You describe the rows' fields, name a view, and get the result a [row source](writing-a-data-source.md#write-a-row-source) tile would give for the same rows, fields, range and filter values. When marketers should choose the view themselves, write a row source instead. A result with a few fixed numbers is simpler to build by hand, as **Carts and orders** does.

The example site's **Orders and new customers** widget loads orders and customers with two queries, turns both into one kind of row, and shows them as two lines per week:

<!-- sample: OrdersAndCustomers.cs#orders-and-customers-widget -->
```csharp
/// <summary>Orders and new customers per week on one chart, from two queries that the library shapes together.</summary>
/// <param name="orders">Reads orders.</param>
/// <param name="customers">Reads customers.</param>
public sealed class OrdersAndCustomersWidget(IInfoProvider<OrderInfo> orders, IInfoProvider<CustomerInfo> customers) : ReportWidget
{
    /// <summary>Loads the dates of the range's orders and new customers, and shows them per week. Reads the database.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>Two lines, or the no-data message when there are neither orders nor customers.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken)
    {
        // Whole days: from the first day, up to but not including the day after the last.
        var from = context.From.ToDateTime(TimeOnly.MinValue);
        var to = context.To.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var placed = await orders.Get()
            .Columns(nameof(OrderInfo.OrderCreatedWhen))
            .WhereGreaterOrEquals(nameof(OrderInfo.OrderCreatedWhen), from)
            .WhereLessThan(nameof(OrderInfo.OrderCreatedWhen), to)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);
        var created = await customers.Get()
            .Columns(nameof(CustomerInfo.CustomerCreatedWhen))
            .WhereGreaterOrEquals(nameof(CustomerInfo.CustomerCreatedWhen), from)
            .WhereLessThan(nameof(CustomerInfo.CustomerCreatedWhen), to)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);

        // Both queries become the same kind of row, so one chart can count them.
        var rows = placed.Select(order => new StoreEvent(order.OrderCreatedWhen, Orders: 1, Customers: 0))
            .Concat(created.Select(customer => new StoreEvent(customer.CustomerCreatedWhen, Orders: 0, Customers: 1)));

        return ReportData.From(rows, source => source
                .TimeDimension("When", "Date", row => row.When)
                .Sum("Orders", "Orders", row => row.Orders, ReportFormat.Number)
                .Sum("Customers", "New customers", row => row.Customers, ReportFormat.Number))
            .Show(ReportView.Line(["Orders", "Customers"], ReportGrain.Week), context);
    }

    /// <summary>One order or one new customer.</summary>
    /// <param name="When">When it was created.</param>
    /// <param name="Orders">1 for an order, otherwise 0.</param>
    /// <param name="Customers">1 for a customer, otherwise 0.</param>
    private sealed record StoreEvent(DateTime When, int Orders, int Customers);
}
```

`ReportData.From(rows, source => ...)` reads all the rows into memory and takes the fields you describe. `Show(view, context)` returns the result for one [`ReportView`](provisioning-dashboards.md#views).

- **Fields.** `source` is the `RowReportDataSourceBuilder<TRow>` of a row source. Declare fields as in [Describe the fields](writing-a-data-source.md#describe-the-fields). Rows are grouped by the [same rules](writing-a-data-source.md#rules-the-library-applies).
- **Range.** With a `TimeDimension`, rows outside the range and rows without a date are left out. Without one, the range is ignored.
- **Filters.** `FilterBy` works only for a filter named in the widget registration's `Filters`. Nothing checks this at startup, unlike for a data source, so a missing name leaves the tile unfiltered without a warning.
- **Links.** `LinksTo` also needs the filter in `Filters`. Without it the tile shows no links, and nothing warns you ([Link chart items to a filter](#link-chart-items-to-a-filter)).
- **Comparisons.** A Number view reads the other period from the same rows, so load them from `context.PreviousFrom` on for the previous period, or from `context.LastYearFrom` on for the same period last year. Otherwise a count or a sum shows 0 for that period, and an average has no comparison. A target needs no other rows.
- **Row limit.** There is no `MaxRows` check. The widget holds every row you loaded in memory. When you limit a query, detect a cut-off yourself: ask for one row more than your limit, and throw when you get it, so the tile doesn't show a partial total.
- **Errors.** An invalid description, such as one without a measure, or a view that doesn't fit the fields throws `ArgumentException`. The tile shows an error and the exception is logged ([Troubleshooting](troubleshooting.md#when-a-tile-fails)).
- **One result.** You can show one `ReportData` in several views, but a widget returns one result.
- **Split bars.** A Bar or Column view with `splitBy` gives a `GroupedResult`, by the [rules of split bars](views.md#split-bars-and-columns).
- **Top N.** The ranges are those of `ReportView`: Bar, Column and Donut keep 5 to 50 groups, including **Other**. A Bar or Column grouped by the date ignores `topN` and `other` and shows every period; with more than 50, the tile shows [a message](tile-messages.md#too-many-periods-for-a-chart). Table and Rows show 1 to 500 rows.
- **Export.** The CSV file of a widget holds the rows of its result, so a Table or Rows view exports only the rows within its top N.

## Result shapes and their limits

Return one of these from `Load`. A result over its limits is refused, not cut: the tile shows an error and the refusal is logged with the reason ([Troubleshooting › When a tile fails](troubleshooting.md#when-a-tile-fails)).

| Shape | Constructor | Drawn as | Limits |
|---|---|---|---|
| Number | `KpiResult(value, previousValue, format)` | A big figure. With `previousValue`, it also shows a [comparison](#compare-a-number). | `format` can't be `ReportFormat.Text`. Pass null as `previousValue` for no comparison. A target must be greater than 0. |
| Series | `SeriesResult(series, format)` with `ReportSeries(Name, Points)` and `ReportPoint(Day, Value)` | A line chart with one line per series | It takes 1 to 6 series (`SeriesResult.MaxSeries`). Each series has a name and no more points than the range has days, and `format` can't be text. For points per week or month, set `Grain` to `ReportGrain.Week` or `ReportGrain.Month` in an object initializer, and date each point on the Monday or the first day of the month; otherwise the line breaks between the points. `ReportData` does both. |
| Breakdown | `BreakdownResult(rows, format, display)` with `ReportBreakdownRow(Label, Value)` | `BreakdownDisplay.Bar` (the default), `Column`, `Donut`, `Map` or `Funnel` | Each row needs a label, and `format` can't be text. Bar, Column and Donut take at most 50 rows (`BreakdownResult.MaxRows`). See below for [rows that are dates](#rows-that-are-dates) and for [Map and Funnel](#map-and-funnel). |
| Grouped | `GroupedResult(categories, parts, format, arrangement, display)` with `ReportCategory(Label)` and `ReportPart(Name, Values)` | Bars or columns [split into parts](#split-bars-and-columns) | It takes 1 to 50 categories (`GroupedResult.MaxCategories`), each with a label, and 1 to 6 parts (`GroupedResult.MaxParts`), each with a name and one value per category. `format` can't be text. With `ReportArrangement.Stacked100`, no value can be below 0. |
| Table | `TableResult(columns, rows)` with `ReportTableColumn(Header, Format)` | A table | It takes 1 to 10 columns (`TableResult.MaxColumns`) and at most 500 rows (`TableResult.MaxRows`), with one cell per column in each row. A text column holds strings, times or days ([below](#times-and-days-in-a-table)); other columns hold `int`, `long`, `decimal` or finite `double`. Null fits anywhere. |
| Text | `TextResult(text)` | The [text](#show-text) with its line breaks. Markup shows as typed. | The text can't be blank and has at most 10,000 characters (`TextResult.MaxLength`). |
| No data | `ReportResult.Empty(message)` | The no-data message, which shows your text | |

Values are `decimal`. The formats are `ReportFormat.Number`, `Percent` (0.25 shows as 25 %), `Duration` (seconds), `Currency("USD")` with a three-letter code, and `Text` for table columns only.

### Times and days in a table

Give a date or time to a `ReportFormat.Text` column as it is. Don't format it to text.

| Cell | What people see |
|---|---|
| `DateTime` | They see the time in their own time zone, with its offset. It counts as the server's time, as Xperience stores it, unless its `Kind` is `Utc`. A time in the year 1 shows empty. |
| `DateOnly` | They see the day, which is the same in every time zone. |

A `DateTimeOffset` works too. In the table of a widget, a `DateTime` at midnight is a time like any other, so return a `DateOnly` for a day. A table shaped with [`ReportData`](#shape-rows-with-reportdata), in `Records`, shows a column whose values are all midnight as days.

Return `Empty` with a message that says what's missing, as the sample does, rather than a chart of zeros.

### Rows that are dates

When each row of a Breakdown is a day, week or month, set these so the chart names the rows by date:

| Member | Default | What to set |
|---|---|---|
| `ReportBreakdownRow.Day` | null | Set it to the first day of the row's period, which is a Monday for a week and the first of the month for a month. Set it in an object initializer. |
| `BreakdownResult.Grain` | `ReportGrain.Day` | Set it to the period that a `Day` stands for. |

Give the rows in date order. The chart names a row by its date in the person's language instead of by `Label`, which is still required. A Bar or Column keeps a gap for a period without a row between the first and the last, uses one color, and notes the grain and incomplete periods. **Show as table** names the period too; CSV files and emails give its first day. `ReportData` sets both members for a view grouped by the date.

### Compare a number

`Comparison` on a `KpiResult` says what you passed as `previousValue`. Set it in an object initializer:

| `Comparison` | `previousValue` is | The tile shows |
|---|---|---|
| `ReportComparison.PreviousPeriod` (the default) | The figure of the previous period | The change with "vs previous period" |
| `ReportComparison.LastYear` | The figure of the same period last year | The change with "vs last year" |
| `ReportComparison.Target` | The target for the range, which must be greater than 0 | How much of the target is reached, with "of target" |

Don't pass `ReportComparison.None` with a `previousValue`: the tile shows an error. This widget measures the sign-ups of a newsletter service against 3,000 a month:

<!-- sample: CustomWidgets.cs#monthly-target-widget -->
```csharp
/// <summary>A newsletter service of your own.</summary>
public interface INewsletterClient
{
    /// <summary>Counts the sign-ups between two days, both included.</summary>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The number of sign-ups.</returns>
    public Task<int> CountSignUps(DateOnly from, DateOnly to, CancellationToken cancellationToken);
}

/// <summary>The newsletter sign-ups of the range, measured against a target per month.</summary>
/// <param name="newsletter">Counts the sign-ups.</param>
public sealed class SignUpTargetWidget(INewsletterClient newsletter) : ReportWidget
{
    /// <summary>The sign-ups wanted in a month.</summary>
    private const decimal TargetPerMonth = 3000;

    /// <summary>Counts the sign-ups in the range. Calls the newsletter service.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The count, compared with the range's share of the monthly target.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken)
    {
        int signUps = await newsletter.CountSignUps(context.From, context.To, cancellationToken);
        return new KpiResult(signUps, context.ShareOfMonthly(TargetPerMonth), ReportFormat.Number)
        {
            Comparison = ReportComparison.Target,
        };
    }
}
```

`INewsletterClient` stands for your own service; register it in dependency injection. `ShareOfMonthly` gives the range's share of the monthly amount ([Report context](report-context.md)). For an average or a rate, pass the target as it is.

### Split bars and columns

Return a `GroupedResult` when each bar has several parts. For one value per bar, use `BreakdownResult`.

| Member | Default | What to set |
|---|---|---|
| `categories` | | Pass the bars in display order, as `ReportCategory(Label)`. |
| `parts` | | Pass the parts in legend order, as `ReportPart(Name, Values)`. `Values` holds one `decimal?` per category, in the same order; null where the part has none. |
| `arrangement` | `ReportArrangement.Clustered` | `Clustered` puts the parts side by side. `Stacked` puts them on top of each other. `Stacked100` does the same, with each part as its share of the bar's total; a bar whose total is 0 stays empty, and a value below 0 is refused. Stack only values that add up: the library can't check this for a widget. |
| `display` | `BreakdownDisplay.Bar` | `BreakdownDisplay.Bar` or `Column`. |
| `ReportCategory.Day` and `GroupedResult.Grain` | null, `ReportGrain.Day` | Set these for bars by date, as you do for [rows that are dates](#rows-that-are-dates). |
| `ReportPart.IsOther` | `false` | Set it to draw the part for the rest of the values in gray. |
| `ReportCategory.IsOther` | `false` | Set it to mark the bar that adds up the other groups. |

Set `Day`, `Grain` and `IsOther` in object initializers.

Parts don't have to be groups of one field. The example site's **Carts and orders by month** widget shows two measures side by side in each month. Both are counts, so they share one format. Each part holds one value per category, in the same order, and `Day` with `Grain` names the bars by date:

<!-- sample: CustomWidgets.cs#carts-and-orders-by-month-widget -->
```csharp
/// <summary>Two measures side by side in each month: the carts changed and the orders placed.</summary>
/// <param name="carts">Reads shopping carts.</param>
/// <param name="orders">Reads orders.</param>
public sealed class CartsAndOrdersByMonthWidget(IInfoProvider<ShoppingCartInfo> carts, IInfoProvider<OrderInfo> orders) : ReportWidget
{
    /// <summary>Counts carts and orders in each month of the selected range. Reads the database.</summary>
    /// <param name="context">The selected range.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>A group of two columns per month, or a message when there is nothing to show or the range has too many months.</returns>
    public override async Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken)
    {
        // The first day of every month of the range.
        var first = new DateOnly(context.From.Year, context.From.Month, 1);
        int count = ((context.To.Year - first.Year) * 12) + context.To.Month - first.Month + 1;
        if (count > GroupedResult.MaxCategories)
        {
            return ReportResult.Empty($"Pick a range of up to {GroupedResult.MaxCategories} months.");
        }

        DateOnly[] months = [.. Enumerable.Range(0, count).Select(first.AddMonths)];
        var cartsChanged = await CountByMonth(carts, nameof(ShoppingCartInfo.ShoppingCartModifiedWhen), context, cancellationToken);
        var ordersPlaced = await CountByMonth(orders, nameof(OrderInfo.OrderCreatedWhen), context, cancellationToken);
        if (cartsChanged.Count + ordersPlaced.Count == 0)
        {
            return ReportResult.Empty("No carts or orders in this range.");
        }

        return new GroupedResult(
            [.. months.Select(month => new ReportCategory($"{month:yyyy-MM}") { Day = month })],
            [
                // One value per month, in the order of the months.
                new("Carts changed", [.. months.Select(month => (decimal?)cartsChanged.GetValueOrDefault(month))]),
                new("Orders placed", [.. months.Select(month => (decimal?)ordersPlaced.GetValueOrDefault(month))]),
            ],
            ReportFormat.Number,
            ReportArrangement.Clustered,
            BreakdownDisplay.Column)
        {
            Grain = ReportGrain.Month,
        };
    }

    /// <summary>Counts the objects of each month of the range. Reads the database.</summary>
    /// <typeparam name="TInfo">The object type.</typeparam>
    /// <param name="objects">Reads the objects.</param>
    /// <param name="dateColumn">The column with the time that places an object in a month.</param>
    /// <param name="context">The selected range.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The count by the first day of the month; months without objects are missing.</returns>
    private static async Task<Dictionary<DateOnly, int>> CountByMonth<TInfo>(IInfoProvider<TInfo> objects, string dateColumn, ReportContext context, CancellationToken cancellationToken)
        where TInfo : AbstractInfoBase<TInfo>, IInfo, new()
    {
        // Whole days: from the first day, up to but not including the day after the last.
        var found = await objects.Get()
            .Column(dateColumn)
            .WhereGreaterOrEquals(dateColumn, context.From.ToDateTime(TimeOnly.MinValue))
            .WhereLessThan(dateColumn, context.To.AddDays(1).ToDateTime(TimeOnly.MinValue))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);
        return found.Select(item => (DateTime)item.GetValue(dateColumn))
            .GroupBy(time => new DateOnly(time.Year, time.Month, 1))
            .ToDictionary(month => month.Key, month => month.Count());
    }
}
```

### A rest row and the donut's total

When a chart shows only some groups and adds the others up, tell the library which item is the rest, and what the whole is:

| Member | Default | What it does |
|---|---|---|
| `ReportBreakdownRow.IsOther` | `false` | It draws the bar, column, slice or funnel step in gray, as the library's **Other** row. Set it in an object initializer, such as `new ReportBreakdownRow("Other", rest) { IsOther = true }`. A map doesn't use it. |
| `ReportSeries.IsOther` | `false` | It draws the line in gray. The 6-series limit includes that line. |
| `BreakdownResult.Total` | For a donut, the sum of the rows; otherwise null | It is the whole that a donut shows in its center and that its slices are shares of. Set a larger value when your rows leave some groups out, or null when the values don't add up, such as averages and unique counts: the donut then shows no total and no shares. |

`ReportData` and data source tiles set these themselves. Leave `Total` null on other charts: a value there adds a **Share** column to **Show as table**.

## Show text

Return a `TextResult` to put words on a dashboard that your code writes. Marketers who want to write their own use the library's [**Text** tile](building-a-dashboard.md#add-a-text), so you don't need a widget for that. The example site's **How revenue is counted** widget shows a fixed note:

<!-- sample: CustomWidgets.cs#revenue-note-registration -->
```csharp
[assembly: RegisterReportWidget<RevenueNoteWidget>(
    "DancingGoat.RevenueNote",
    "How revenue is counted",
    Description = "This tile explains what the revenue figures include.",
    IconName = Icons.Paragraph,
    CacheMinutes = 0,
    IsStatic = true)]
```

<!-- sample: CustomWidgets.cs#revenue-note-widget -->
```csharp
/// <summary>Says how the revenue figures on a dashboard are counted.</summary>
public sealed class RevenueNoteWidget : ReportWidget
{
    /// <summary>Gives the note.</summary>
    /// <param name="context">Not used: the note is the same for every range and filter.</param>
    /// <param name="cancellationToken">Not used.</param>
    /// <returns>The note, on two lines.</returns>
    public override Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken) =>
        Task.FromResult<ReportResult>(new TextResult(
            "Revenue is what orders add up to, with tax and shipping.\nOrders of every status count."));
}
```

- **The text.** `TextResult(text)` takes 1 to 10,000 characters (`TextResult.MaxLength`), not only white space. It is plain text: line breaks are kept, and markup shows as typed. A blank or longer text is refused: the tile shows an error and the reason is logged.
- **`IsStatic`.** False by default. Set it to true on a widget that shows the same whatever the range and filters are, such as a text. Its tiles don't say which filters they ignore or that they aren't filtered by date, on the dashboard or in emails. A static widget can't read filters: a registration that also names `Filters` [stops the site](troubleshooting.md#registration-problems).
- **What the tile offers.** A text has no **Show as table**, **Export CSV** or **Show records**. A text longer than its tile scrolls, and prints in full. Emails hold the whole text.
- **Who sees it.** The widget's `Permission` applies as usual. The AIRA analyst doesn't read the text of a widget, even with `AllowAssistant`.
- **Without the Text tile.** To stop marketers from adding the library's **Text** tile, call `options.Exclude("XperienceReporting.Text")` ([Getting started](getting-started.md#leave-data-sources-and-widgets-out)).

## Map and funnel

A `BreakdownResult` can also be drawn as a world map or as a funnel.

![The Coffee sampler funnel tile: a two-step funnel with each step's value and the second step's rates](assets/images/views/funnel.png)

The example site's **Coffee sampler funnel** widget (`Reporting/Examples/CoffeeSamplerFunnelWidget.cs`) returns this funnel unless **Show conversion rates** is checked, which returns a table.

**Funnel.** Return `new BreakdownResult(rows, format, BreakdownDisplay.Funnel)`.

- Steps are drawn top to bottom in the order you return them, never sorted.
- Each step lists its value, and from the second step on it also lists "X% of the first · Y% from the previous". There is no rate against a step of 0; the table shows "–".
- A funnel needs 2 to 8 steps (`BreakdownResult.MinFunnelSteps`, `MaxFunnelSteps`) and no negative values, otherwise the tile shows an error.
- **Show as table**, CSV and emails have the columns **Step**, **Value**, **Of the first step** and **From the step before**.
- Data sources have no Funnel view, because each step is usually a different question.

**Map.** Return `new BreakdownResult(rows, format, BreakdownDisplay.Map)` and set each row's country as the optional last argument of `ReportBreakdownRow`, `CountryCode`, after `FilterValue`: two capital letters, such as `new("Germany", 12, CountryCode: "DE")`.

- A row with a null `CountryCode`, or a code the world map doesn't have, is listed under the map after **Not on the map:**. The library doesn't add such rows up or sort your rows.
- A map takes at most 300 rows (`BreakdownResult.MaxMapRows`). A code that isn't two letters A to Z, lowercase included, makes the tile show an error.
- Return one row per country.

## Link chart items to a filter

A Series, Breakdown or Grouped result can link its lines, bars, columns, parts, slices, countries or funnel steps to a dashboard filter, so selecting one sets that filter to its value alone:

| Member | What to set |
|---|---|
| `BreakdownResult.Filter`, `SeriesResult.Filter` | Set the filter's identifier, such as `ReportingFilters.Country`, in an object initializer. Null, the default, means no links. |
| `ReportBreakdownRow.FilterValue`, `ReportSeries.FilterValue` | Pass the value of that filter that the item stands for as the optional last constructor argument. It must be one of the `Value`s of the filter's options. Null, the default, means the item has no link. |
| `GroupedResult.Filter` with `ReportCategory.FilterValue` | Set these to give each bar a filter value. Selecting any part of the bar sets the filter to that value. |
| `GroupedResult.PartFilter` with `ReportPart.FilterValue` | Set these to give each part a filter value. Selecting the part's legend entry sets the filter to that value. |

Name the filter in the registration's `Filters`, and read the selected values from `ReportContext.Filters` in `Load`, so the tile follows the filter it sets. Each filter has a list of values, and data that matches any of them belongs in the result, so use `WhereIn` rather than `WhereEquals` ([Filters › Read the selected values](filters.md#read-the-selected-values)). A widget written for one value per filter must change ([Upgrade code that reads a filter](filters.md#upgrade-code-that-reads-a-filter)). Without the filter in `Filters`, or on a dashboard that [doesn't have it](dashboards.md#choose-the-filters) while **Filter by any chart item** is off, the tile shows no links.

## Show records

A widget can list the records behind its figures, as data source tiles do. Do these three things:

1. Put `[RecordsPermission]` on the class to say who may see the records ([Detail rows › Offer the records behind a number](detail-rows.md#offer-the-records-behind-a-number)).
2. Set `RecordsKey` on what people can select, which is a `KpiResult`, `ReportBreakdownRow` or `ReportSeries`. Set it in an object initializer. It's a string of your choice, null by default for no records. On a `GroupedResult`, set `ReportPart.RecordsKeys` instead: a list with one key or null per category.
3. Override `LoadRecords(context, recordsKey, cancellationToken)`, or `LoadRecords(context, recordsKey, properties, cancellationToken)` on a `ReportWidget<TProperties>`, and return a `TableResult`.

The browser of everyone who may list the records gets the key, so put nothing secret in it. It comes back from the browser, so check it in `LoadRecords`, and pass it on only as a parameter. For a point of a line, or a bar or part with a `Day`, `context` covers only that period.

The [**Carts and orders** widget](#write-a-widget) above lists the orders of its two order bars. Its first bar has no key, because no application of Kentico shows carts, so there is no permission to ask for. The example site's **Active contacts** and **Coffee sampler funnel** widgets list the contacts they count, through a shared method (`Reporting/Examples/ContactRecords.cs`).

Return at most 500 rows (`TableResult.MaxRows`), newest first, or one more to say that there are others. The panel keeps your order. Records aren't cached. The library removes the keys for people who may not list the records. A widget's records aren't filtered by workspace or channel: a person needs **View** in every one that `GetWorkspaces` returns.

A widget that shapes its result with [`ReportData`](#shape-rows-with-reportdata) gets the keys from `Show`. Declare the columns with `Column` in `From`, and return `Records(view, context, recordsKey)` from `LoadRecords`, with the same rows, fields and view as in `Load`.

## Widgets and the result cache

The result is cached for `CacheMinutes` (5 by default) per range, filter values, properties and Customer Data Platform mode, and shared by every user allowed to see it. Don't return anything that depends on who is looking. Set `CacheMinutes = 0` for a widget whose result must always be fresh ([Caching and limits](caching-and-limits.md)).

A widget that reads `OM_Activity` doesn't follow the site's [test traffic rule](test-traffic.md) by itself. Call [`TestTraffic.LeaveOut`](sql-data-sources.md#leave-test-traffic-out-of-your-own-queries) in `Load`.

### Related pages

- [Report context](report-context.md)
- [Data source settings](data-source-settings.md)
- [Customer Data Platform in code](developer-customer-data-platform.md)
