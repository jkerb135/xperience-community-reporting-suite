---
title: Dashboards by email
parent: Marketers
nav_order: 45
---

# Dashboards by email

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Get a dashboard's figures in your inbox every day, week or month. You can subscribe yourself to any dashboard you can open, and, with one more permission, your colleagues too.

Every dashboard has a **Subscriptions** page in the menu on the right when your administrator has turned email reports on. If you don't see it, ask them ([Setting up email reports](email-reports-setup.md)).

## Get a dashboard by email

1. Open the dashboard and select **Subscriptions** in the menu on the right, then **Add subscription**.
2. If you see **Who gets it**, choose **Me** in it. The field appears only for people who can subscribe others.
3. Choose **How often**, the **Day** for a weekly email, and the **Time**.
4. Choose filter values, if the dashboard has filters. Each filter is a field you [choose several values in](reading-a-dashboard.md#choose-several-values-from-a-list); choose nothing for **All**, or for what [the dashboard](dashboards.md#values-the-dashboard-opens-with) or [the view you start on](dashboard-views.md#filters-in-a-view) opens with.
5. Select **Save**.

![The Add subscription panel with Me chosen under Who gets it, then frequency, day, time and a filter field](assets/images/email-reports/add-subscription.png)

| How often | Each email covers |
|---|---|
| **Every day** | The email covers the day before. |
| **Every week** | The email covers the 7 days before. |
| **Every month, on the 1st** | The email covers the month before. |

The day the email is sent is never included, because it isn't over yet. The date range you picked on the dashboard doesn't matter for the email.

The time is the server's, which can differ from yours; the panel shows what time it is there now. Expect the email within about a quarter of an hour after the time you chose. The first one comes at the next time you chose, not right away.

To see what you'll get, select **Send me one now**. It sends one email, always to you, with the choices in the panel, and doesn't save them.

If the panel says "Your user has no email address", ask an administrator to add one to your user.

## Change or stop the emails

Open **Subscriptions** on the same dashboard and select **Change** beside your subscription.

- To change it, choose something else and select **Save**.
- To stop the emails, select **End subscription**. You can do that also when someone else added you.

Editing a subscription keeps the saved values of a filter that an editor [removed from the dashboard](dashboards.md#remove-a-filter). The panel lists only filters on the [dashboard's list](dashboards.md#choose-the-filters), not those that only selecting a chart item sets.

You have at most one subscription for each dashboard. When the dashboard is deleted, your subscription goes with it.

## Subscribe your colleagues

This needs the **Manage subscriptions** permission ([Permissions](permissions.md#give-a-role-access-to-dashboards)). With it, **Subscriptions** lists everyone who gets the dashboard, and you can change or end each subscription.

![The Subscriptions page with three people, how often they get the dashboard and who added them](assets/images/email-reports/subscriptions.png)

1. Select **Add subscription** and choose one or more people under **Who gets it** ([how the field works](reading-a-dashboard.md#choose-several-values-from-a-list)). They all get the same schedule and filters.
2. Set the rest as for yourself and select **Save**.

- The list offers people who can open the dashboard, have an email address and don't get it yet. You can't add an address outside the administration.
- Each person gets the figures **they** are allowed to see, which can be fewer than yours: each email leaves out the tiles that person may not see.
- Their emails say that you subscribed them, and they can change or end the subscription themselves.
- "Gets no email" under a name says why nothing is sent, such as "Can't open this dashboard" or "No email address".

## What the email shows

The email starts with the dashboard's name, the days it covers and the filters in use, with every value: those you chose, those your view locks or opens with, and those the dashboard opens with. A value the view or the dashboard only opens with isn't named when every tile ignores that filter or has fixed values for it. The **Subscriptions** list names the ones you chose. The tiles follow in reading order. They are those of the saved dashboard, and only the tiles of the view the subscriber starts on, in its order ([Views of a dashboard](dashboard-views.md)). Changes an editor hasn't saved yet aren't in any email. A subscriber who can see nothing of the dashboard gets nothing ([Views of a dashboard](dashboard-views.md#who-can-see-this)).

| Tile | In the email |
|---|---|
| **Number** | The email shows the figure and its comparison, worded as "Up 12.4% vs previous period (1,142)", "Up 12.4% vs last year (1,142)" or "84% of target (12,000)". |
| **Line**, and a [**Bar** or **Column** by date](views.md#bars-and-columns-by-date) | The email shows a table of the last 14 days, weeks or months, each shown as its first day. |
| Other **Bar** and **Column**, **Donut**, **Map**, **Table** | The email shows a table of the first 10 rows. |
| Funnels of custom widgets | The email shows a table of the steps with their rates. |
| **Rows**, and tables of custom widgets | The email says "Open the dashboard to see this." |
| [**Text**](building-a-dashboard.md#add-a-text), and texts of custom widgets | The email holds the whole text, with its line breaks. |

- A [split Bar or Column](views.md#split-bars-and-columns) has one row per bar and one column per part, with the plain values also when the chart is stacked to 100%. By date, it shows the latest periods, as other bars by date do.
- You get what you're allowed to see at the moment it's sent. A tile you have no permission for is left out, as on the dashboard, and nothing says it was. If no tile is left, no email is sent; only the event log notes it. **Send me one now** then says "There is no tile to show you, so nothing was sent."
- "Not filtered by Country." under a tile means its data can't be filtered that way, so its figures cover everything ([Reading a dashboard › Not filtered by](reading-a-dashboard.md#not-filtered-by)).
- "Not filtered by date." under a tile means it ignores the days at the top of the email: its data source has no date, or its [**Date**](views.md#pick-the-date) is **None (all dates)**.
- "Test traffic left out." under a tile of **Activities** means its figures don't count the activities that the site's [test traffic rule](test-traffic.md) describes. The rule in force when the email is written applies.
- "(no longer available)" among a filter's values means a value you chose doesn't exist anymore, or you may no longer choose it, for example a country a developer's limit keeps from you. Tiles that use the filter show a message instead of figures. Select **Change**, uncheck the value marked "(no longer available)" and select **Save**.
- A tile that [ignores a filter or has fixed values](building-a-dashboard.md#keep-a-tile-out-of-a-filter-or-fix-its-values) says so under it, as on the dashboard: "Not filtered by Country." for an ignored filter named at the top, and "Always filtered by Country: Germany." for fixed values.
- A filter that an editor [removed from the dashboard](dashboards.md#remove-a-filter) isn't named at the top, and nothing you chose for it narrows any figures. A view that sets the filter still does. A tile's fixed values still apply.
- Your figures follow [the filter settings of the view](dashboard-views.md#filters-in-a-view) you start on. What the subscription saved replaces the values the view or the [dashboard opens with](dashboards.md#values-the-dashboard-opens-with), not the values a view locks. A filter that the view leaves out isn't applied, also when the subscription saved values for it. The subscription panel still lists a filter that the view locks or leaves out, but what you choose there has no effect. A subscription can't choose **All** over values the view or the dashboard opens with: choosing nothing gives those values.
- "None available to you" among a filter's values means you may see none of the values your view sets.
- If you lose access to the dashboard, the emails stop.

The email can be forwarded like any other. Treat its figures as you would treat the dashboard.

### Related pages

- [Reading a dashboard](reading-a-dashboard.md)
- [Tile messages](tile-messages.md)
- [Setting up email reports](email-reports-setup.md)
