---
title: Detail rows
parent: Developers
nav_order: 50
---

# Detail rows

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Let marketers see a data source's records one by one, with the **Rows** view, and export them. Everyone who may use the data source sees its rows, so think about who that is before you offer rows with personal data.

## Offer detail rows

1. Call `Rows()` in `Describe`.
2. Override `GetRowColumns(settings, cancellationToken)` to return the columns.

On a [row source](writing-a-data-source.md#write-a-row-source), declare each column in `Describe` instead, with `Column(identifier, displayName, value, format)`; `format` is text by default, which also fits dates. That turns on the Rows view, and `GetRowColumns` returns the declared columns in order. Override it only to offer some of them for a tile's settings. A Rows view shows one line per row that `Load` returned, in range and matching the filters.

The **Orders** data source returns the same four columns for every tile:

<!-- sample: SqlDataSources.cs#orders-row-columns -->
```csharp
/// <summary>Gives the detail columns of the Rows view.</summary>
/// <param name="settings">The tile's settings; the columns don't depend on them.</param>
/// <param name="cancellationToken">Not used: the columns are fixed.</param>
/// <returns>The columns, each a column name of the tables in <c>From</c>.</returns>
public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(OrdersSettings settings, CancellationToken cancellationToken) =>
    Task.FromResult<IReadOnlyList<ReportColumn>>(
    [
        new(nameof(OrderInfo.OrderNumber), "Order number", ReportFormat.Text),
        new(nameof(OrderInfo.OrderCreatedWhen), "Order date", ReportFormat.Text),
        new(nameof(OrderInfo.OrderGrandTotal), "Grand total", ReportFormat.Currency("USD")),
        new(nameof(CustomerInfo.CustomerEmail), "Customer email", ReportFormat.Text),
    ]);
```

`ReportColumn(Identifier, DisplayName, Format)`:

| Member | Meaning |
|---|---|
| `Identifier` | For an [SQL data source](sql-data-sources.md), a column name of the tables in `From`. For a row source, one declared with `Column`. For any other data source, the identifier your `Query` receives in `query.Columns`. |
| `DisplayName` | The column header on the tile and in the export. |
| `Format` | How values show; `ReportFormat.Text` for text and dates. |

A Rows query has `Kind` `ReportQueryKind.Rows`, the columns in `Columns`, no groupings or measures, and asks for exactly the columns `GetRowColumns` returned. A tile shows at most 10 columns.

### Columns that depend on the settings

The columns can follow the tile's settings. The form submissions sample returns the date and then the chosen form's fields:

<!-- sample: SqlDataSources.cs#form-entries-row-columns -->
```csharp
/// <summary>Gives the submission date and the chosen form's fields, at most 10 columns in all. Reads the database.</summary>
/// <param name="settings">The tile's settings.</param>
/// <param name="cancellationToken">Not used: the form's definition is read synchronously.</param>
/// <returns>The columns; only the submission date when no form is chosen.</returns>
public override Task<IReadOnlyList<ReportColumn>> GetRowColumns(FormEntriesSettings settings, CancellationToken cancellationToken)
{
    // A table tile holds at most 10 columns: the date, then the form's first 9 fields.
    var fields = FindFormClass(settings) is { } formClass
        ? FormHelper.GetFormInfo(formClass.ClassName, false).GetFields(true, true)
            .Where(field => !field.PrimaryKey && !field.System)
            .Take(9)
            .Select(field => new ReportColumn(field.Name, field.GetDisplayName(null) ?? field.Name, ReportFormat.Text))
        : [];

    return Task.FromResult<IReadOnlyList<ReportColumn>>(
        [new("FormInserted", "Submitted", ReportFormat.Text), .. fields]);
}
```

`GetRowColumns` runs for every Rows query and may read the database.

## Rows with personal data

A form submission holds a name and an email address. The library has no separate permission for personal data: as in Kentico's own applications, whoever may see the data sees all of it. The access to your data source is what protects it:

- Register the data source with a `Permission` that only the right roles have ([Permissions in code](developer-permissions.md)).
- When the records belong to a workspace, such as a form's submissions, name it in `GetWorkspaces`, so that adding or changing the tile needs **View** there too ([Permissions in code › Workspaces](developer-permissions.md#workspaces)).
- Return only the columns marketers need.

People with the **Export** permission can download the rows they see. Every export is logged with the user, tile, range and row count, never the values ([Permissions › Audit of exports](permissions.md#audit-of-exports)).

[Dashboards sent by email](email-reports-setup.md#privacy) never contain detail rows, but they do contain totals with the names of their groups. Don't offer a dimension that identifies people, such as an email address.

### Related pages

- [Permissions in code](developer-permissions.md)
- [Views › Rows](views.md#rows)
- [Exporting](exporting.md)
