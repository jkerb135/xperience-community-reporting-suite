---
title: Detail rows
parent: Developers
nav_order: 50
---

# Detail rows

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Let marketers see a data source's records one by one, with the **Rows** view, and export them. You can also list the records [behind a number](#offer-the-records-behind-a-number), for people with a permission you name. Everyone who sees a Rows tile sees its rows, so keep personal data [to records only](#personal-data-only-as-records).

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

## Offer the records behind a number

Let people open the records a figure counts ([Reading a dashboard › Show the records behind a number](reading-a-dashboard.md#show-the-records-behind-a-number)). It takes two things:

1. Detail rows: `Rows()`, or [`RecordsOnly()`](#personal-data-only-as-records), with their columns as above.
2. `[RecordsPermission]` on the data source class, naming who may list them.

Without the attribute nobody is offered records, not even administrators, also when the source has a Rows view. The example site's **Orders** source has `[RecordsPermission(OrdersApplication.IDENTIFIER)]` ([SQL data sources](sql-data-sources.md#declare-the-expressions)).

| Member of `RecordsPermissionAttribute` | Meaning |
|---|---|
| The constructor argument | The identifier of an application of Kentico or of your own, such as `OrdersApplication.IDENTIFIER`. People need the permission in that application. For one whose permissions are given per workspace, such as Forms, they need it in every workspace of it that `GetWorkspaces` names. For one Kentico creates for each channel (`EmailChannelApplication.IDENTIFIER`, `WebPagesApplication.IDENTIFIER` or `HeadlessChannelApplication.IDENTIFIER`), they need it in every channel of that type; for website channels, with access to all pages. |
| No argument | Only the workspaces and channels `GetWorkspaces` names count. The class must override `GetWorkspaces`, and when it returns none, nobody can list the records. |
| `Permission` | The permission's name. `SystemPermissions.VIEW` by default, or any other the application declares. |
| `Availability` | `ReportAvailability.Always` by default. `WithoutCustomerDataPlatform` or `WithCustomerDataPlatform` makes the attribute count only on such a site. When none of a class's attributes counts, nobody can list the records. |

Repeat the attribute to ask for several permissions; all of them are needed. A derived class doesn't inherit it. Whatever it names, people also need **View** in every workspace and channel that `GetWorkspaces` returns. An application that isn't registered logs a warning at startup, and nobody can list the records ([Troubleshooting](troubleshooting.md#records-problems)). Name the applications Kentico creates for each channel by the identifiers in the table, not by those of one channel.

Records use the columns of `GetRowColumns`, respect the tile's settings, filters, filter limits and date, and aren't cached. The library shows up to 500 of them, newest first by the date the tile follows, or else the source's first date.

### Personal data only as records

A Rows view can be read by everyone who sees the dashboard. For names, email addresses and other personal data, call `RecordsOnly()` instead of `Rows()`: the data source offers no Rows view, only the records, to people with the permissions of the attribute. On a row source, declare the columns with `Column` and add `RecordsOnly()`. An [extender](extending-data-sources.md) can't call it.

The example site's **New customers** source does this: it names Kentico's Customers application and keeps names and email addresses to records ([Writing a data source › Write a row source](writing-a-data-source.md#write-a-row-source)).

### Data sources that answer queries themselves

For SQL data sources and row sources, the library narrows the records to what was selected. A source that [answers queries itself](writing-a-data-source.md#answer-the-query) must do it in `Query` and say so with `AppliesSelection()` in `Describe`, or the site doesn't start.

- `query.Selection` lists conditions as `ReportSelectedValue(Identifier, Value)`. Keep only rows where every dimension `Identifier` has that value. It is empty for a whole number.
- `Value` is the raw value as text in the invariant culture, not its label; null means rows without a value. It comes from the browser, so pass it on only as a parameter.
- A selected day, week or month arrives as the range in `query.Context`, not in `Selection`.
- The query is a Rows query without a `Sort`. Return the newest rows first, at most `query.Limit`.

Custom widgets offer records in their own way ([Custom widgets › Show records](custom-widgets.md#show-records)).

## Rows and records with personal data

A form submission holds a name and an email address. What protects it depends on how you offer it:

- A Rows view shows to everyone who may see the tile. Register the data source with a `Permission` that only the right roles have ([Permissions in code](developer-permissions.md)), or use `RecordsOnly()`.
- Records need the permissions of `RecordsPermission` as well ([Permissions › Who can show records](permissions.md#who-can-show-records)).
- When the records belong to a workspace, such as a form's submissions, name it in `GetWorkspaces`, so that adding or changing the tile needs **View** there too ([Permissions in code › Workspaces](developer-permissions.md#workspaces)).
- Return only the columns marketers need.

People with the **Export** permission can download the rows of a Rows view they see. Records can't be exported. Every export is logged with the user, tile, range and row count, never the values ([Permissions › Audit of exports](permissions.md#audit-of-exports)).

[Dashboards sent by email](email-reports-setup.md#privacy) never contain detail rows or records, but they do contain totals with the names of their groups. Don't offer a dimension that identifies people, such as an email address.

### Related pages

- [Permissions in code](developer-permissions.md)
- [Views › Rows](views.md#rows)
- [Exporting](exporting.md)
