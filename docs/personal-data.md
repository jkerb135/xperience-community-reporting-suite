---
title: Personal data
parent: Developers
nav_order: 50
---

# Personal data

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Offer detail rows, the **Rows** view, and say which of their columns identify a person. The library then keeps those rows from users without the personal data permissions. Every column is personal data unless you say otherwise, so a column you forget to mark is protected, not exposed.

## Offer detail rows

1. Call `Rows()` in `Describe`.
2. Override `GetRowColumns(settings, cancellationToken)` to return the columns.

The **Orders** data source returns the same four columns for every tile:

<!-- sample: SqlDataSources.cs#orders-row-columns -->
```csharp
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
```

`ReportColumn(Identifier, DisplayName, Format)`:

| Member | Meaning |
|---|---|
| `Identifier` | For an [SQL data source](sql-data-sources.md), a column name of the tables in `From`. For any other data source, the identifier your `Query` receives in `query.Columns`. |
| `DisplayName` | The column header on the tile and in the export. |
| `Format` | How values show; `ReportFormat.Text` for text and dates. |
| `IsPersonalData` | `true` by default. Set `false` only for columns that can't identify anyone, alone or together with the other columns. |

A Rows query has `Kind` `ReportQueryKind.Rows`, the columns in `Columns`, no groupings or measures, and asks for exactly the columns `GetRowColumns` returned. A tile shows at most 10 columns.

### Columns that depend on the settings

The columns can follow the tile's settings. The form submissions sample returns the date and then the chosen form's fields, all personal:

<!-- sample: SqlDataSources.cs#form-entries-row-columns -->
```csharp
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
```

`GetRowColumns` runs for every Rows query and may read the database.

## What the library does with personal data

This prerelease marks columns but doesn't check the personal data permissions yet: any user with the data source's permission sees personal columns in a Rows view. Until the checks arrive, require a narrow permission on data sources that offer personal rows ([Known limitations](known-limitations.md)).
{: .warning }

When any column of a tile's rows has `IsPersonalData` set: <!-- verify in WP-6b -->

| Without | The library |
|---|---|
| **View personal data** | Doesn't offer the Rows view, and a Rows tile shows "You don't have permission to view personal data" without running `Query`. |
| **Export personal data** | Doesn't offer **Export CSV** on the tile, and refuses an export request. |

Every export of rows is logged with the user, tile, range and row count, never the values ([Permissions › Audit of exports](permissions.md#audit-of-exports)). Totals, from every other view, need neither permission.

[Dashboards sent by email](email-reports-setup.md#privacy) never contain detail rows, but they do contain totals with the names of their groups. Don't offer a dimension that identifies people, such as an email address.

Both permissions belong to the Dashboards application: `ReportingPermissions.ViewPersonalData` and `ReportingPermissions.ExportPersonalData`. Administrators grant them in **Role management** ([Permissions › Personal data](permissions.md#personal-data)).

### Related pages

- [Permissions in code](developer-permissions.md)
- [Views › Rows](views.md#rows)
- [Exporting](exporting.md)
