---
title: Data source settings
parent: Developers
nav_order: 40
---

# Data source settings

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Give a data source settings that marketers set per tile, such as which order status or which form to count. Write a class with Kentico's form component attributes; the tile's properties panel draws it with the administration's own controls, runs its validation rules and visibility conditions, and stores the values with the tile. Your `Query` or `Where` receives them typed.

## Write the settings class

The **Orders** data source from [SQL data sources](sql-data-sources.md) lets marketers count one order status, some payment methods, or only large orders:

<!-- sample: DataSourceSettings.cs#orders-settings -->
```csharp
/// <summary>
/// The settings marketers set on an Orders tile. Kentico draws the form from these attributes, runs the validation rules when the dialog is
/// applied, and the tile stores the values as JSON.
/// </summary>
[FormCategory(Label = "Orders", Order = 0)]
public sealed class OrdersSettings : IReportSettings
{
    /// <summary>Gets or sets the code name of the order status to count; empty for every status.</summary>
    [DropDownComponent(Label = "Order status", DataProviderType = typeof(OrderStatusOptionsProvider), Placeholder = "All statuses", Order = 1)]
    public string? OrderStatus { get; set; }

    /// <summary>Gets or sets the IDs of the payment methods to count; empty for every method.</summary>
    [ObjectIdSelectorComponent(PaymentMethodInfo.OBJECT_TYPE, Label = "Payment methods", MaximumItems = 0, Order = 2)]
    public IEnumerable<int> PaymentMethods { get; set; } = [];

    /// <summary>Gets or sets whether to count only orders with a grand total of at least <see cref="MinimumTotal"/>.</summary>
    [CheckBoxComponent(Label = "Only large orders", Order = 3)]
    public bool OnlyLargeOrders { get; set; }

    /// <summary>Gets or sets the smallest grand total counted; asked for, and required, only while <see cref="OnlyLargeOrders"/> is checked.</summary>
    [NumberInputComponent(Label = "Minimum grand total", Order = 4)]
    [VisibleIfTrue(nameof(OnlyLargeOrders))]
    [RequiredValidationRule(ErrorMessage = "Enter the smallest grand total to count.")]
    [MinimumIntegerValueValidationRule(1, ErrorMessage = "Enter a grand total of 1 or more.")]
    public int? MinimumTotal { get; set; }
}

/// <summary>Lists the store's order statuses for the Order status drop-down, in the order the store uses them.</summary>
/// <param name="statuses">Reads order statuses.</param>
public sealed class OrderStatusOptionsProvider(IInfoProvider<OrderStatusInfo> statuses) : IDropDownOptionsProvider
{
    /// <summary>Gives one option per order status. Reads the database.</summary>
    /// <returns>The options; the value is the status's code name.</returns>
    public async Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        (await statuses.Get().OrderBy(nameof(OrderStatusInfo.OrderStatusOrder)).GetEnumerableTypedResultAsync())
            .Select(status => new DropDownOptionItem { Value = status.OrderStatusName, Text = status.OrderStatusDisplayName });
}
```

The class must meet these requirements:

- It implements `IReportSettings`, a marker interface with no members.
- It is a `public` class with a public parameterless constructor, because the type constraint is `class, IReportSettings, new()`.
- It has one property per field, with a form component attribute from `Kentico.Xperience.Admin.Base.FormAnnotations`, such as `DropDownComponent`, `ObjectIdSelectorComponent`, `CheckBoxComponent`, `NumberInputComponent`, `TextInputComponent` or `RadioGroupComponent`.
- Its property defaults are the values of a new tile.

Use it as the type argument of the data source's base class, `ReportDataSource<OrdersSettings>`, `SqlReportDataSource<OrdersSettings>` or `RowReportDataSource<TRow, OrdersSettings>`. The settings then arrive in `Query(query, settings, cancellationToken)`, `Load(context, settings, cancellationToken)`, `Where(where, query, settings)`, `From(settings)` and `GetRowColumns(settings, cancellationToken)`.

A data source without settings doesn't need a class of its own: derive from `SqlReportDataSource` or `RowReportDataSource<TRow>`, which use the library's empty `NoReportSettings`. For `ReportDataSource`, derive from the class without a type argument.

### Where they appear

In the properties panel, the settings come after **Title**, **Description**, **View** and the view's fields. A `FormCategory` attribute on the class puts them under a heading: here **Orders**. Without one they follow the view's fields directly.

An [extender](extending-data-sources.md#add-settings) can add settings to a data source someone else wrote. They follow the data source's own.

A custom widget's properties are written the same way, implementing `IReportWidgetProperties` ([Custom widgets](custom-widgets.md)).

## Options providers

A `DropDownComponent` fills its list from a class implementing Kentico's `IDropDownOptionsProvider`, named in `DataProviderType`. The provider is created through dependency injection, so it can read the database, as `OrderStatusOptionsProvider` above does. Store a value that stays valid when the dashboard moves to another environment: a code name, as here, rather than an ID ([Deployment](deployment.md#what-to-check-after-the-move)).

`Placeholder` is the text of the empty choice; here "All statuses" is stored as null or an empty string, which `Where` treats as every status.

### Pick Kentico objects by code name

To let marketers choose Kentico objects, such as content types or workflow steps, derive from `CodeNameOptions<TInfo>`, in the `XperienceCommunity.Reporting` namespace, and give your class to Kentico's `GeneralSelectorComponent` attribute, as in `[GeneralSelectorComponent(typeof(YourOptions), Label = "...")]` on an `IEnumerable<string>` property. The list shows display names, and the tile stores code names, which are the same on every environment.

| Member | Default | What to do |
|---|---|---|
| Constructor `CodeNameOptions<TInfo>(IInfoProvider<TInfo> objects)` | | Pass the provider of the object type. Your constructor can take other services. |
| `protected virtual Task<List<TInfo>> Offered(List<TInfo> all)` | Every object | Return the ones the marketer may choose. |
| `protected virtual string DisplayName(TInfo item)` | The object's display name | Return the name to show, for example one that tells apart objects with the same name. |

`TInfo` is an Info class (`where TInfo : AbstractInfoBase<TInfo>, IInfo, new()`) whose objects have a code name and a display name. The class reads every object of the type on each request and returns them in one page, searched and sorted by display name, so use it for lists short enough for that. A chosen object that `Offered` leaves out still shows by name; one that was deleted shows its code name as an invalid choice. In `Where`, compare the chosen values with the object's code name column.

## Validation rules

Add Kentico's validation rule attributes to a property, with an `ErrorMessage` that tells the marketer what to enter:

| In the sample | Rule | Message shown under the field |
|---|---|---|
| `MinimumTotal` | `RequiredValidationRule` | "Enter the smallest grand total to count." |
| `MinimumTotal` | `MinimumIntegerValueValidationRule(1)` | "Enter a grand total of 1 or more." |

Use `MinimumIntegerValueValidationRule` and `MaximumIntegerValueValidationRule` together for a range of whole numbers; Kentico 32.0.2 has no single min-max rule. Custom rules written for Kentico's admin forms work too.

## Visibility conditions

`VisibleIfTrue(nameof(OnlyLargeOrders))` shows **Minimum grand total** only while **Only large orders** is checked. Kentico's other visibility condition attributes, and your own, work the same way.

A hidden field's rules don't run: the `RequiredValidationRule` of **Minimum grand total** only applies while the field is shown. Check in your code that a hidden field's value is used only when its condition holds, as `Where` checks `OnlyLargeOrders` before reading `MinimumTotal`.

## How it looks

![The Orders settings in the properties panel, with Minimum grand total shown while Only large orders is checked](assets/images/data-source-settings/orders-settings.png)

## What is checked on save and on load

Settings are checked twice, by Kentico's form engine on the server, the same way both times:

| When | What happens when a rule fails |
|---|---|
| The marketer selects **Apply** | The panel stays open with the message under the field; nothing is saved. Rules that Kentico can also check in the browser, such as a required field, show their message earlier and keep **Apply** unavailable. |
| Every time the tile loads | The tile shows "Configure this tile" to editors and "This tile can't be shown" to everyone else, and no query runs ([Tile messages › Configure this tile](tile-messages.md#configure-this-tile)). |

The check on load catches settings that were valid when saved but no longer are: you added a rule, or stored JSON no longer reads into the class. Settings a tile never saved are checked at the class's defaults, so a required field without a default makes a new tile ask for configuration before it runs any query. The check on load is skipped in scheduled emails, and for someone who sees the tile only because they can see its dashboard or view, without access to what it reads ([Views of a dashboard](dashboard-views.md#what-seeing-a-dashboard-opens)): a drop-down offers only what the signed-in user may view.

Settings are stored as JSON with the tile. Renaming or retyping a property loses its value on existing tiles; they then fail the check and ask for configuration if the field is required.

### Related pages

- [SQL data sources](sql-data-sources.md)
- [Custom widgets](custom-widgets.md)
- [Building a dashboard › Validation messages](building-a-dashboard.md#validation-messages)
