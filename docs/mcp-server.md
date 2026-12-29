---
title: Building dashboards with a coding agent
parent: Developers
nav_order: 77
---

# Building dashboards with a coding agent

> **Not released yet:** The package `XperienceCommunity.Reporting.Mcp` isn't on nuget.org, so the install step below doesn't work yet.

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Let a coding agent such as Claude Code, Copilot or Cursor build dashboards on your local site. The package `XperienceCommunity.Reporting.Mcp` is a local MCP server: the agent sees which data sources the site has, saves a dashboard, checks that every tile loads, and turns the finished dashboard into C# for your repository.

It is for a developer's own machine only. Marketers build dashboards in the admin ([Building a dashboard](building-a-dashboard.md)).

## Set it up

1. Install the package next to `XperienceCommunity.Reporting`, in the same version:

   ```powershell
   dotnet add package XperienceCommunity.Reporting.Mcp --prerelease
   ```

2. Add the server and map its endpoint. Create a file `McpServer.cs` in the site's project, starting with these lines. Kentico's project template doesn't add them for you:

<!-- sample: McpServer.cs#mcp-server-usings -->
```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
```

   Below them, add the class:

<!-- sample: McpServer.cs#mcp-server -->
```csharp
/// <summary>The MCP server a coding agent builds dashboards with, on a developer's own machine and only when a secret is configured.</summary>
public static class McpServer
{
    /// <summary>Adds the server. Call it next to <c>AddXperienceReporting</c>.</summary>
    /// <param name="builder">The application's builder.</param>
    public static void AddReportingMcp(this WebApplicationBuilder builder)
    {
        // Never put the secret in appsettings.json: use user secrets or the ReportingMcp__Secret environment variable.
        if (builder.Environment.IsDevelopment() && builder.Configuration["ReportingMcp:Secret"] is { Length: > 0 } secret)
        {
            builder.Services.AddXperienceReportingMcp(options => options.Secret = secret);
        }
    }

    /// <summary>Maps the server's endpoint. Call it where the application maps its other endpoints.</summary>
    /// <param name="app">The application.</param>
    public static void MapReportingMcp(this WebApplication app)
    {
        if (app.Environment.IsDevelopment() && app.Configuration["ReportingMcp:Secret"] is { Length: > 0 })
        {
            app.MapXperienceReportingMcp("/reporting/mcp");
        }
    }
}
```

   In `Program.cs`, call `builder.AddReportingMcp()` after `AddXperienceReporting`, and `app.MapReportingMcp()` next to the other endpoints.

3. Create a secret of at least 32 characters. Keep it in user secrets for the site and in an environment variable for the agent, never in the repository. In the site's project folder:

   ```powershell
   $Secret = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
   ```

   ```powershell
   dotnet user-secrets set 'ReportingMcp:Secret' $Secret
   ```

   ```powershell
   [Environment]::SetEnvironmentVariable('REPORTING_MCP_SECRET', $Secret, 'User')
   ```

4. Tell the agent where the server is. For Claude Code, put this in `.mcp.json` in the folder you start it from, with your site's port. It holds the variable's name, not the secret, so you can commit it:

   ```json
   {
     "mcpServers": {
       "reporting": {
         "type": "http",
         "url": "http://localhost:36955/reporting/mcp",
         "headers": { "Authorization": "Bearer ${REPORTING_MCP_SECRET}" }
       }
     }
   }
   ```

5. Start the site, then the agent. A program reads environment variables when it starts, so restart the agent, and the terminal or editor it runs in, after step 3.

## Build a dashboard

Ask for what you want to see, for example "Build a store dashboard with weekly revenue by status". The agent uses these tools:

| Tool | What it does |
|---|---|
| `list_components` | It lists the data sources and widgets, with their measures, fields and views. |
| `get_component_settings` | It describes the settings of one data source or widget, with the allowed values where they can be listed. |
| `list_dashboards` | It lists the dashboards. |
| `get_dashboard` | It reads one dashboard. |
| `save_dashboard` | It creates a dashboard, or replaces one when asked. |
| `check_dashboard` | It loads every tile of a dashboard and reports whether each one works. |
| `get_dashboard_code` | It writes a dashboard as C# code. |

- The agent can't use an optional data source that a developer hasn't switched on ([Getting started › Switch on the optional data sources](getting-started.md#switch-on-the-optional-data-sources)). A new dashboard, or a data source the dashboard doesn't have yet, is refused: "New tiles can't use 'XperienceReporting.Orders': it isn't included on this site. A developer includes it in AddXperienceReporting." Replacing a dashboard that already has tiles of that data source may keep using it.
- The settings that [extenders](extending-data-sources.md#add-settings) add to a data source are listed and set together with its own.
- A Bar or Column view can be split into parts, with `splitBy` and `arrangement` (`clustered`, the default, `stacked` or `stacked100`) in the view. `get_dashboard_code` writes both ([Views › Split bars and columns](views.md#split-bars-and-columns)).
- A Line view whose measures have different formats, such as a count and a percentage, is refused with "The measures of a Line view must have the same format. Put a count and a percentage, for example, on separate tiles." ([Views › Line](views.md#line)).
- The agent can't see any figures, so look at the dashboard in the admin yourself.
- Replacing a dashboard overwrites everything on it, including changes made in the admin. Changes an editor has not saved in the admin are not touched; the editor's **Save** then asks whether to replace the agent's version. The agent is told to do it only for a dashboard you asked to change.
- Only administrators can see a new dashboard until someone chooses roles and users on its **General** page in the admin. Replacing a dashboard keeps who can see it.
- A new dashboard is shared unless you name a workspace, for example "in the Events workspace". Replacing one keeps its workspace unless you ask for another ([Permissions › Keep a dashboard to one workspace](permissions.md#keep-a-dashboard-to-one-workspace)).
- The tools don't show or create views of a dashboard. Replacing a dashboard keeps its views; a tile stays in them when its data source and title are the same ([Views of a dashboard](dashboard-views.md)).
- There is no tool to delete a dashboard. Delete it in the admin.

### Filters of the dashboard

`save_dashboard` takes the identifiers of the filters people can choose on the dashboard in `filters`, for example `["XperienceReporting.Country"]`, and `get_dashboard` gives them. `list_components` lists the identifiers that each data source and widget reads or offers. A new dashboard saved without `filters` has none, though selecting a chart item still filters the other tiles ([Dashboards › Choose the filters](dashboards.md#choose-the-filters)). A replaced dashboard keeps the filters it has, besides those the agent sends; remove one in edit mode with **Manage filters** ([Dashboards › Remove a filter](dashboards.md#remove-a-filter)).

`filterValues` holds the [values the dashboard opens with](dashboards.md#values-the-dashboard-opens-with), by the identifier of a filter that is in `filters`, for example `"filterValues": {"XperienceReporting.Country": ["Germany"]}`. A filter that isn't in it opens at **All**. A replaced dashboard keeps the values of the filters the agent leaves out; clear them in edit mode with **Manage filters**. Values that don't exist aren't refused, but match nothing.

### Filter rules of a tile

A tile that must not follow a dashboard filter has a `filters` object in the JSON of `get_dashboard` and `save_dashboard`, keyed by filter identifier, for example `"filters": {"XperienceReporting.Country": {"mode": "fixed", "values": ["Germany"]}}`. A rule works also when the dashboard doesn't have the filter.

| `mode` | The tile | `values` |
|---|---|---|
| `ignore` | The tile shows all data, whatever people choose. | Leave `values` out. |
| `fixed` | The tile always uses the values. | Give at least one value, written as the filter's options have it. |

A tile without `filters` follows the dashboard, so a replaced dashboard keeps its rules only when the agent sends them back, as `get_dashboard` gives them. A rule for a filter the component no longer declares is left out, and listed as a problem ([what the rules do](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values)).

## Take the dashboard to other sites

A dashboard the agent saves is only in your local database. Ask for its code when you are happy with it. `get_dashboard_code` returns a C# file with one class, whose `Create` method gives a `DashboardDefinition`; pass that to `DashboardProvisioner.Ensure` ([Provisioning dashboards](provisioning-dashboards.md)).

Check these before you commit it:

- **IDs.** Settings such as a form or a channel often hold an ID, and another database has other IDs. The code marks each one with a comment that names what it stands for, when it can. A tile's fixed filter values that are numbers, which a filter of your own may use, get a comment too, without a name. Replace it with a lookup by code name. The values of the library's **Country**, **State**, **Channel** and **Form** filters are code names, so they need no change.
- **The workspace** is written as its code name. `Ensure` refuses the dashboard on a site without that workspace.
- **Pages and content items** are stored by GUID, without a comment. A GUID stays the same when the item is moved with continuous integration or deployment, and differs when somebody creates the item again by hand.
- **Problems.** The tool lists what stops the code from repeating the dashboard, such as a data source that is no longer registered. For a restricted dashboard it says "Only some people can see this dashboard. The code doesn't say who, so it creates one for administrators only, until someone chooses roles and users on its General page." The code then contains `IsRestricted = true`. ([Views of a dashboard](dashboard-views.md#who-can-see-this)).

`Ensure` never changes a dashboard that exists. New code reaches only sites that don't have the dashboard yet.

## What protects the server

The server can change every dashboard and checks no user's permissions, so the library protects it in these ways:

- `MapXperienceReportingMcp` maps the endpoint only in the Development environment. Anywhere else, it maps nothing and logs a warning.
- The endpoint answers only requests that come from your own machine and are addressed to `localhost` or a loopback IP address. This also stops a web page that points its own domain name at your machine.
- Every request must send the secret in the `Authorization: Bearer` header. In Development, the site doesn't start when `AddXperienceReportingMcp` gets a secret under 32 characters.
- No tool returns report data. The tools return only states and counts about the tiles they check.

Names do leave your machine: dashboards, tiles, data sources and settings, and the choices of a setting, such as the names of forms. The agent sends them to its AI provider. Keep that in mind when your local database is a copy of a client's.

## When the agent can't connect

| What you see | Cause |
|---|---|
| Connection refused | The site isn't running, or it runs on another port. |
| 404 | The site isn't in Development, or it found no secret when it started. Restart it after you set the secret. |
| 401 | The agent sends no secret or another one. Restart the agent, and the terminal or editor it runs in. |
| 403 | The request isn't addressed to `localhost`, or it comes from another machine. |

### Related pages

- [Provisioning dashboards](provisioning-dashboards.md)
- [Writing a data source](writing-a-data-source.md)
- [Example site](example-site.md)
