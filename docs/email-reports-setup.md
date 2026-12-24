---
title: Setting up email reports
parent: Administrators
nav_order: 30
---

# Setting up email reports

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Let people get dashboards by email. Email reports are off until a developer turns them on for an environment. What subscribers see and do is in [Dashboards by email](email-reports.md).

## Turn them on

**Turn email reports on in production only.** A copy of the production database holds every subscription, so a test site with email reports on and a mail server sends real people email.
{: .warning }

A developer sets the option `EmailReports`:

<!-- sample: GettingStarted.cs#add-reporting-emails -->
```csharp
builder.Services.AddXperienceReporting(options => options.EmailReports = builder.Environment.IsProduction());
```

The site also needs an email client, such as an SMTP server or SendGrid, and Kentico's domains for system emails. See Kentico's [Email configuration](https://docs.kentico.com/documentation/developers-and-admins/configuration/email-configuration) for both.

| `SystemEmailOptions` | Used for | Without it |
|---|---|---|
| `SendingDomain` | The library sends the emails from `no-reply@<SendingDomain>`. | The sender uses Kentico's default domain, `localhost.local`, which mail servers are likely to refuse. |
| `ServiceDomain` | The library builds the link to the dashboard from it, always with `https`. | The email has no link, and the log has a warning. |

To try it, start the site, open a dashboard, select **Subscriptions**, **Add subscription** and then **Send me one now**. The email appears in the **Email queue** application until it's sent, usually within a minute.

Dashboards have a **Subscriptions** page when the option is on and the site has an email client. Everyone who can open a dashboard can subscribe themselves there; a user needs an email address for it. To let someone subscribe others and see all subscriptions of a dashboard, give their role **Manage subscriptions** ([Permissions](permissions.md#give-a-role-access-to-dashboards)).

## Who gets what

- Only users of the administration get dashboards by email. Outside addresses can't be subscribed.
- Without **Manage subscriptions**, people see, change and end only their own subscription.
- Access is checked again for every email, with the subscriber's permissions at that moment: the user is enabled and may use the administration, has **View** for **Dashboards**, and can open the dashboard's workspace. Otherwise nothing is sent.
- Every tile is loaded with the subscriber's own permissions. A tile they may not see holds a message instead of figures.
- Deleting a user or a dashboard deletes the subscriptions too.

To end someone's emails, open **Subscriptions** on the dashboard, select **Change** beside their name and then **End subscription**; to stop all of them, disable the task below or turn the option off.

## Privacy

An email leaves the administration and its permissions behind, so it holds less than the dashboard:

- **Rows** tiles are never included, whatever their columns hold, and neither are tables from custom widgets.
- Texts are included whole, from **Text** tiles and from custom widgets. Don't put anything in them that shouldn't be in an email.
- Totals are included. A group's name can still identify someone if a data source lets marketers group by something personal, such as an email address. Developers shouldn't offer such a dimension ([Detail rows](detail-rows.md)).

Keep in mind where the figures are stored:

- **The email queue.** Everyone with access to the **Email queue** application can read a report while it's in the queue. Kentico deletes sent emails, unless archiving is on (`EmailQueueOptions.ArchiveDuration`), and keeps those that failed until someone deletes them.
- **The mail server and the inbox** keep the reports under your organization's own rules.

The library stores one record per subscription: the user, who added it, the dashboard, the schedule, the chosen filters and when the last report was due. It doesn't store the reports or the email address. The log names subscriptions, dashboards and users by ID only.

## The scheduled task

The task **Report dashboards by email** sends the reports that are due. The library registers it with Kentico's public `RegisterScheduledTask` attribute. When the site starts with `EmailReports` on and the task has no configuration yet, the library creates one that runs every 15 minutes. It describes that interval with `TaskInterval` and stores it with `SchedulingHelper`, both in Kentico's internal `CMS.Scheduler.Internal` namespace, so [test this part after an update of Xperience](known-limitations.md#the-scheduled-task-that-sends-emails). In the **Scheduled tasks** application you can see its last result, change its interval or disable it; the library doesn't undo your changes.

- After downtime, each subscriber gets only the latest report, not every one that was missed.
- With several instances on one database, each report is still sent once.
- Times are the server's. Many cloud hosts run on UTC unless you set a time zone.
- Subscriptions and the task aren't part of continuous integration, so each environment has its own.

## When no email arrives

Work down this list until you find the cause.

1. **No Subscriptions in the menu of a dashboard.** Either the option is off, or the site has no email client.
2. **The Subscriptions page.** "Gets no email" under a name gives the reason.
3. **The task's last result.** It says why nothing was sent, or how many of the due reports were: "3 of 4 due reports sent." The rest belong to people without access or an address, or are in the log. An empty result means nothing was due.
4. **The Email queue application.** An email that is still there with an error couldn't be delivered to the mail server.
5. **The log**, under the category `XperienceCommunity.Reporting.EmailReports.EmailReportSender`:

| Event | Level | Meaning |
|---|---|---|
| `EMAIL_REPORT_FAILED` (30) | Error | Writing or queueing a report failed. The other reports are still sent. The exception has the details. |
| `EMAIL_REPORT_EMPTY` (31) | Error | No tile could be loaded, so nothing was sent. The errors of the tiles are in the log too ([Troubleshooting › When a tile fails](troubleshooting.md#when-a-tile-fails)). |
| `EMAIL_REPORT_NO_LINK` (32) | Warning | `ServiceDomain` isn't set, so the emails have no link. |

A report that fails while it's being written isn't sent again; the next one comes as usual. The subscriber can select **Send me one now** instead.

### Related pages

- [Dashboards by email](email-reports.md)
- [Permissions](permissions.md)
- [Known limitations](known-limitations.md#email-reports)
