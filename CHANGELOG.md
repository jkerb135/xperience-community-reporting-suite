# Release notes

While the version is below 1.0, any release can contain breaking changes; they are listed here first.

## 0.1.0-preview.1

The first preview. It isn't meant for production sites. Built against Xperience by Kentico 32.0.2 on .NET 10.

### XperienceCommunity.Reporting

- **Dashboards** in the Xperience administration: tiles on a grid, views, access per role or user for each dashboard and view (a new dashboard made in the admin is for its creator and administrators; in code, `IsRestricted` starts one for administrators only), the same totals for everyone who can open it, warnings to editors about who misses access, workspaces, cloning, printing and saving as PDF.
- **Tiles**: numbers compared with the previous period, the same period last year or a target, lines, bars, columns, donuts, world maps, tables and detail rows, plus funnels from custom widgets. Bars and columns grouped by date show every day, week or month in date order. They can be split by a second field, side by side, stacked or stacked to 100%, and custom widgets can return the same shape (`GroupedResult`). A **Text** tile holds plain text you write, such as how to read the dashboard. Ready-made tiles cover common reports.
- **Data sources** that come with the library: contacts, activities, form submissions and content items (also by the day they were created or last modified), and, switched on in code, orders, products sold, emails and members. They work with and without Customer Data Platform. Contacts and activities can be grouped, split and filtered by **Contact status**: whether the site knows the person now (an email address, or with Customer Data Platform a verified profile).
- **Show records**: list the records behind a number, chart item or point, in pages you can sort by column.
- **Single records** (rows tiles, their CSV export and **Show records**) are only for people with the permission the data source or widget names. **Form submissions**, **Content items** and **Emails** show each person the records of the workspaces or channels they can view, and the records panel says how many they can't; totals count every record.
- **Filters** with one or more values, date ranges, a tile following another date of its data source or none, and filters preset or locked by whoever builds the dashboard. Each dashboard has its own list of filters. Editors add them in edit mode with the round **Manage filters** button or from a tile, see which tiles each filter changes, choose the values the dashboard opens with, and publish all of it with the rest of their changes. The **Country**, **State**, **Channel** and **Form** filters store code names, so filter values in views and tiles keep their meaning on another environment. The round button is there at all times: outside edit mode, everyone chooses filter values with it. A new dashboard starts without any, and selecting a chart item filters the other tiles all the same, unless an editor turns that off. For each view, the same button sets what the view does with each filter: it opens with values of its own or with all of them, shows only some, or doesn't have the filter. The **Form** filter offers every form. A bar names the filters in use and can save them as a view.
- **Filters from the data**: fields such as order status, content type, member status or contact status are filters editors can choose too; developers offer their own with `OffersFilter`, and `DashboardDefinition.Filters` and `FilterValues` name a dashboard's filters and the values it opens with in code.
- **Test traffic**: one rule for the whole site says which activities every Activities tile leaves out, such as those of a staging site or of testers, with the new **Visited site** field, the **Manage test traffic** permission and `TestTraffic.LeaveOut` for your own queries.
- **Times** in tables, the records panel and CSV files are in each user's time zone; ranges and charts follow the server's days.
- **CSV export**, and **dashboards by email** on a schedule. Emails are off by default.
- **For developers**: data sources over SQL, over rows loaded from anywhere, or that answer queries themselves; custom widgets, which can also compare a number with last year or a target, show text and be marked as the same for every range and filter, and custom filters; extenders that add fields, filters, settings and record columns to an SQL data source someone else wrote; dashboards declared in code; permissions per data source or widget. A data source with a Rows view must carry `[RecordsPermission]`, and `InWorkspace` and `InChannel` say which workspace or channel a row belongs to.
- **System dashboards**: a site or package registers a dashboard the library creates when it is missing, which can be reset to the original but not deleted in the admin; **Marketing overview** is one.
- **Translatable texts**: the dashboards, tiles and emails use Kentico's localization, so a site can change the English texts or add a language, and translate the names it registers.

### Before you install

- The library adds its own database tables at startup. A later preview can change them.
- Read the [known limitations](https://jkerb135.github.io/xperience-community-reporting-suite/known-limitations).
