---
title: Data sources that come with the library
parent: Marketers
nav_order: 42
---

# Data sources that come with the library

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Three data sources work on every site without a developer: **Contacts**, **Activities** and **Form submissions**. Find them in the **Add tile** dialog under **Data sources**. This page says what each one counts, what you can group it by, and what it doesn't include. A new installation's [first dashboard](dashboards.md#the-first-dashboard) uses all three.

All of them need the **Marketing data** permission ([Permissions › Data source permissions](permissions.md#data-source-permissions)).

| Data source | Dates by | Group or split by | Measures | [Rows](views.md#rows) | Settings |
|---|---|---|---|---|---|
| [Contacts](#contacts) | Created | Country | New contacts | No | None |
| [Activities](#activities) | Logged | Activity type, Page, Channel | Activities, Unique contacts | No | Activity type |
| [Form submissions](#form-submissions) | Submitted | Form | Submissions | Yes | Form |

A record without a value, for example a contact whose country isn't known, is counted under **(none)**.

## Contacts

Counts the contacts Xperience created in the range: people seen for the first time, whether or not they gave their name. A contact that was deleted, by hand or by Xperience's clean-up of inactive contacts, no longer counts, so figures for the past can go down.

On a site with Customer Data Platform this data source is called **Profiles** and counts only contacts that belong to a profile ([Customer Data Platform](customer-data-platform.md)).

## Activities

Counts what people do: page visits, form submissions, email clicks, registrations and the site's custom activities.

- **Activity type** in the tile's settings keeps one type. Left at **All activity types**, everything counts.
- **Page** is the address of the page the activity happened on. Addresses that differ only after a `?`, such as links with campaign codes, are one page. For the pages people visit most, set **Activity type** to **Page visit** and group a [Table](views.md#table) by **Page**.
- **Unique contacts** counts each person once per group, however often they came. The same person can appear in several groups, so the figures of the groups don't add up to the total.

An activity is only there if Xperience logged it: activity tracking must be on, and the visitor must have agreed where the site asks for consent.

## Form submissions

Counts the submissions stored for one form, or for all of them.

- **Form** in the tile's settings picks the form. Left at **All forms**, group or split by **Form** to compare them. To go back to all forms, clear the field with the **×** in it.
- With the **Rows** view and one form, the tile lists each submission: its date, then the form's first 9 fields. With **All forms** it lists the date and the form's name, because every form has its own fields.
- The tile shows only for people who can view the forms it reads: **View** for the **Forms** application, in the form's workspace. With **All forms** that means every workspace that has a form; someone who can view only some of them sees "You don't have permission to see this report."
- Submissions that were deleted no longer count, and a tile whose form was deleted shows no data.

[Walkthrough: form submissions](walkthrough-form-submissions.md) builds two tiles from this data source step by step.

## Use them in code

In code, for example in [Provisioning dashboards](provisioning-dashboards.md), use these names. A name never changes with Customer Data Platform.
{: .developer }

| Data source | Identifier | Fields | Settings class in `XperienceCommunity.Reporting.BuiltIn` |
|---|---|---|---|
| Contacts | `XperienceReporting.Contacts` | `Created`, `Country`, `NewContacts` | `ContactsSettings`, which is empty |
| Activities | `XperienceReporting.Activities` | `Logged`, `Type`, `Page`, `Channel`, `Activities`, `Contacts` | `ActivitiesSettings`: `ActivityType`, the type's code name such as `pagevisit` |
| Form submissions | `XperienceReporting.FormSubmissions` | `Submitted`, `Form`, `Submissions` | `FormSubmissionsSettings`: `Form`, the form's code name |

### Related pages

- [Views](views.md)
- [Permissions](permissions.md)
- [Customer Data Platform](customer-data-platform.md)
- [Writing a data source](writing-a-data-source.md)
