---
title: Dashboards by email
parent: Marketers
nav_order: 45
---

# Dashboards by email

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Get a dashboard's figures in your inbox every day, week or month. You subscribe only yourself, to any dashboard you can open.

The button **Email me** is on every dashboard when your administrator has turned email reports on. If you don't see it, ask them ([Setting up email reports](email-reports-setup.md)).

## Get a dashboard by email

1. Open the dashboard and select **Email me**. The panel **Email me this dashboard** opens and shows the address the emails go to.
2. Choose **How often**, the **Day** for a weekly email, and the **Time**.
3. Choose filters, if the dashboard has any. The panel starts with the filters you're using on the dashboard at that moment.
4. Select **Save**.

![The Email me this dashboard panel with frequency, day, time and a filter](assets/images/email-reports/email-me.png)

| How often | Each email covers |
|---|---|
| **Every day** | The day before |
| **Every week** | The 7 days before |
| **Every month, on the 1st** | The month before |

The day the email is sent is never included, because it isn't over yet. The date range you picked on the dashboard doesn't matter for the email.

The time is the server's, which can differ from yours; the panel shows what time it is there now. Expect the email within about a quarter of an hour after the time you chose. The first one comes at the next time you chose, not right away.

To see what you'll get, select **Send one now**. It sends you one email with the choices in the panel and doesn't save them.

If the panel says "Your user has no email address", ask an administrator to add one to your user.

## Change or stop the emails

Select **Email me** on the same dashboard again.

- To change them, choose something else and select **Save**.
- To end them, select **Stop emails**.

You have at most one subscription for each dashboard. When the dashboard is deleted, your subscription goes with it.

## What the email shows

The email starts with the dashboard's name, the days it covers and the filters you chose. The tiles follow in reading order.

| Tile | In the email |
|---|---|
| **Number** | The figure and its change against the previous period |
| **Line** | A table of the last 14 days, weeks or months |
| **Bar**, **Donut**, **Table** | A table of the first 10 rows |
| **Rows**, and tables of custom widgets | "Open the dashboard to see this." |

- You get what you're allowed to see at the moment it's sent. A tile you have no permission for says so, as on the dashboard.
- "Not filtered by Country." under a tile means its data can't be filtered that way, so its figures cover everything ([Reading a dashboard › Not filtered by](reading-a-dashboard.md#not-filtered-by)).
- "(no longer available)" next to a filter means the value you chose doesn't exist anymore. Tiles that use the filter show a message instead of figures. Choose another value in the panel.
- If you lose access to the dashboard, the emails stop.

The email can be forwarded like any other. Treat its figures as you would treat the dashboard.

### Related pages

- [Reading a dashboard](reading-a-dashboard.md)
- [Tile messages](tile-messages.md)
- [Setting up email reports](email-reports-setup.md)
