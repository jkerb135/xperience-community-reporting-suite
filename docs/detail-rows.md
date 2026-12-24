---
title: Detail rows
parent: Developers
nav_order: 50
---

# Detail rows

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Let marketers see a data source's records one by one, with the **Rows** view, and export them. You can also list the records [behind a number](#offer-the-records-behind-a-number). Rows, their export and the records behind a number are all single records: only people with the permissions you name in `[RecordsPermission]` get them. Keep personal data that no tile should show [to records only](#personal-data-only-as-records).

## Offer detail rows

1. Call `Rows()` in `Describe`.
2. Override `GetRowColumns(settings, cancellationToken)` to return the columns.
3. Put `[RecordsPermission]` on the class to say who may see the rows ([Offer the records behind a number](#offer-the-records-behind-a-number) lists its members). A data source with a Rows view and without the attribute stops the site at startup.

On a [row source](writing-a-data-source.md#write-a-row-source), declare each column in `Describe` instead, with `Column(identifier, displayName, value, format)`; `format` is text by default, which also fits dates and times. That turns on the Rows view, and `GetRowColumns` returns the declared columns in order. Override it only to offer some of them for a tile's settings. A Rows view shows one line per row that `Load` returned, in range and matching the filters.

Someone who sees a Rows tile but lacks the permission gets "You don't have permission to see these records." instead of rows, and can't export them.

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
| `Identifier` | For an [SQL data source](sql-data-sources.md), it is a column name of the tables in `From`. For a row source, it is a column declared with `Column`. For any other data source, it is the identifier your `Query` receives in `query.Columns`. |
| `DisplayName` | This is the column header on the tile and in the export. |
| `Format` | It sets how values show. Use `ReportFormat.Text` for text, dates and times. |

Return a date or time as a `DateTime` or `DateOnly`, not as text you formatted:

- A `DateTime` is in the server's time zone, unless its `Kind` is `Utc`. Each person sees it in their own time zone, with its offset. A time in the year 1 shows empty.
- A column whose values are all days, `DateOnly` values or times at midnight, shows the days alone, the same in every time zone.
- A column with `Labels` shows the label's text.

A Rows query has `Kind` `ReportQueryKind.Rows`, the columns in `Columns`, no groupings or measures, and asks for exactly the columns `GetRowColumns` returned, then those [extenders](extending-data-sources.md#add-columns-to-the-records) of an SQL data source add. A tile shows at most 10 columns of the data source, and 5 of its extenders.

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

Let people open the records a figure counts ([Reading a dashboard › Show the records behind a number](reading-a-dashboard.md#show-the-records-behind-a-number)). Two things make this possible:

1. The data source declares detail rows with `Rows()` or [`RecordsOnly()`](#personal-data-only-as-records), and gives their columns as described above.
2. The data source class has `[RecordsPermission]`, which names who may see the records.

The attribute covers the Rows view, its export and the records behind a number. Without it, a data source with `RecordsOnly()` offers its records to nobody, not even administrators, and one with a Rows view doesn't start. The example site's **Orders** source has `[RecordsPermission(OrdersApplication.IDENTIFIER)]` ([SQL data sources](sql-data-sources.md#declare-the-expressions)).

| Member of `RecordsPermissionAttribute` | Meaning |
|---|---|
| The constructor argument | It is the identifier of an application of Kentico or of your own, such as `OrdersApplication.IDENTIFIER`. People need the permission in that application. For one whose permissions are given per workspace, such as Forms, they need it in every workspace of it that `GetWorkspaces` names. For one Kentico creates for each channel (`EmailChannelApplication.IDENTIFIER`, `WebPagesApplication.IDENTIFIER` or `HeadlessChannelApplication.IDENTIFIER`), they need it in every channel that `GetWorkspaces` names, or, when it names no channel, in every channel of that type; for website channels, with access to all pages. |
| No argument | Only the workspaces and channels `GetWorkspaces` names count. The class must override `GetWorkspaces`, and when it returns none, nobody can see the records. |
| `Permission` | It is the permission's name. The default is `SystemPermissions.VIEW`, and you can name any other permission the application declares. |
| `Availability` | The default is `ReportAvailability.Always`. `WithoutCustomerDataPlatform` or `WithCustomerDataPlatform` makes the attribute count only on such a site. When none of a class's attributes counts, nobody can see the records. |

Repeat the attribute to ask for several permissions; all of them are needed. A derived class doesn't inherit it. Whatever it names, people also need **View** in every workspace and channel that `GetWorkspaces` returns, unless the data source [says which one each row belongs to](#filter-records-by-workspace-or-channel). An application that isn't registered logs a warning at startup, and nobody can see the records ([Troubleshooting](troubleshooting.md#records-problems)). Name the applications Kentico creates for each channel by the identifiers in the table, not by those of one channel.

Records behind a number use the columns of `GetRowColumns`, respect the tile's settings, filters, filter limits and date, and aren't cached. The library shows up to 500 of them, newest first by the date the tile follows, or else the source's first date.

### Personal data only as records

Rows and records need the same permissions of `[RecordsPermission]`. The difference is only whether a tile of rows can be built. For names, email addresses and other personal data that shouldn't sit on a dashboard or go into a file, call `RecordsOnly()` instead of `Rows()`: the data source offers no Rows view, only the records behind a number. On a row source, declare the columns with `Column` and add `RecordsOnly()`. An [extender](extending-data-sources.md) can't call it.

The example site's **New customers** source does this: it names Kentico's Customers application and keeps names and email addresses to records ([Writing a data source › Write a row source](writing-a-data-source.md#write-a-row-source)).

## Filter records by workspace or channel

By default, single records are all or nothing: a person needs **View** in every workspace and channel that `GetWorkspaces` returns. When the rows of one tile belong to different workspaces or channels, say in `Describe` which one each row belongs to. People then get the records of those they can view.

| Data source | Workspace | Channel |
|---|---|---|
| [SQL data source](sql-data-sources.md) | `InWorkspace(Type applicationType, string sql)` | `InChannel(string sql)` |
| [Row source](writing-a-data-source.md#write-a-row-source) | `InWorkspace(Type applicationType, Func<TRow, int?> workspaceId)` | `InChannel(Func<TRow, int?> channelId)` |

`applicationType` is the application that owns the workspaces, such as `typeof(FormsApplication)`. The text or function gives the workspace's ID, or the channel's `ChannelInfo.ChannelID`. The library's **Content items** data source chains both calls: `.InWorkspace(typeof(ContentHubApplication), "i.ContentItemWorkspaceID").InChannel("i.ContentItemChannelID")`.

The library has to know which workspaces and channels the tile reads:

- `InWorkspace` needs an override of `GetWorkspaces` that returns them.
- `InChannel` needs `GetWorkspaces` too, or a channel application in `[RecordsPermission]`: `EmailChannelApplication.IDENTIFIER`, `WebPagesApplication.IDENTIFIER` or `HeadlessChannelApplication.IDENTIFIER`. When `GetWorkspaces` names no channel, the application stands for every channel of its type.
- Call `InWorkspace` once for each application, and `InChannel` once. A missing override or a second call stops the site at startup ([Troubleshooting](troubleshooting.md#records-problems)). An [extender](extending-data-sources.md) can't call either.

The same rules decide what a person gets in the Rows view, behind a number and in an export:

- They get the records of each workspace and channel where they can view everything and have the permissions of `[RecordsPermission]`. Viewing everything means **View** in the workspace, and for a website channel also all of its pages.
- A row is included when its workspace or its channel is one of those.
- A row that belongs to none of the declared workspaces and channels shows only to people who can view them all.
- Someone who can view none of them is refused.
- A workspace or channel from `GetWorkspaces` that no call covers, such as one of another application, still needs **View**.

Totals, charts and tables of groups aren't filtered: they're the same for everyone who sees the tile. So a total can be larger than the number of records a person gets. When the records panel leaves records out, it says how many ([Reading a dashboard](reading-a-dashboard.md#show-the-records-behind-a-number)). For that, the data source is asked one or two more times when the panel opens, within the tile's time limit. A count that fails is logged as `COUNT_FAILED`, and the panel says only **Filtered by your permissions**. When a person gets only some of the workspaces or channels, the info icon of a Rows tile says **Shows only the rows your permissions let you see**. The CSV file of that Rows tile holds only those rows and doesn't say so.

Data sources that [answer queries themselves](#data-sources-that-answer-queries-themselves) and [custom widgets](custom-widgets.md#show-records) can't filter this way. Their records need **View** in every workspace and channel named.

## Data sources that answer queries themselves

For SQL data sources and row sources, the library narrows the records to what was selected. A source with `Rows()` needs `[RecordsPermission]`, so this applies to every such source. A source that [answers queries itself](writing-a-data-source.md#answer-the-query) must do it in `Query` and say so with `AppliesSelection()` in `Describe`, or the site doesn't start.

- `query.Selection` lists conditions as `ReportSelectedValue(Identifier, Value)`. Keep only rows where every dimension `Identifier` has that value. It is empty for a figure that isn't grouped, such as that of a Number tile.
- `Value` is the raw value as text in the invariant culture, not its label; null means rows without a value. It comes from the browser, so pass it on only as a parameter.
- A selected day, week or month arrives as the range in `query.Context`, not in `Selection`.
- The query is a Rows query without a `Sort`. Return the newest rows first, at most `query.Limit`.

Custom widgets offer records in their own way ([Custom widgets › Show records](custom-widgets.md#show-records)).

## Rows and records with personal data

A form submission holds a name and an email address. What protects it depends on how you offer it:

- Rows and records need the permissions of `RecordsPermission` ([Permissions › Who can show records](permissions.md#who-can-show-records)). Name an application whose users are allowed to see this data.
- The tile's figures need only its `Permission` ([Permissions in code](developer-permissions.md)).
- When the records belong to a workspace, such as a form's submissions, name it in `GetWorkspaces`, so that adding or changing the tile needs **View** there too ([Permissions in code › Workspaces](developer-permissions.md#workspaces)). Use `InWorkspace` or `InChannel` when one tile reads several.
- Return only the columns marketers need.

People with the **Export** permission can download the rows they may see in a Rows view. The records panel can't be exported. Every export is logged with the user, tile, range and row count, never the values ([Permissions › Audit of exports](permissions.md#audit-of-exports)).

AIRA and the MCP server never get rows or records. [Dashboards sent by email](email-reports-setup.md#privacy) never contain them either; a Rows tile in an email says to open the dashboard. The emails do contain totals with the names of their groups. Don't offer a dimension that identifies people, such as an email address.

### Related pages

- [Permissions in code](developer-permissions.md)
- [Views › Rows](views.md#rows)
- [Exporting](exporting.md)
