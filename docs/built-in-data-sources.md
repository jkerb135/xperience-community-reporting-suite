---
title: Data sources that come with the library
parent: Marketers
nav_order: 42
---

# Data sources that come with the library

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Three data sources work on every site without a developer: **Contacts**, **Activities** and **Form submissions**. Find them in the **Add tile** dialog under **Build your own**, or start from a [ready-made tile](#ready-made-tiles). This page says what each one counts, what you can group it by, and what it doesn't include. A new installation's [first dashboard](dashboards.md#the-first-dashboard) uses all three.

All of them need the **Marketing data** permission ([Permissions › Data source permissions](permissions.md#data-source-permissions)).

| Data source | Dates by | Group or split by | Measures | [Rows](views.md#rows) | Settings |
|---|---|---|---|---|---|
| [Contacts](#contacts) | Created | Country | New contacts | No | None |
| [Activities](#activities) | Logged | Activity type, Page, Form, Channel, Referring site | Activities, Unique contacts | No | Activity type, then Pages and Leave out my own sites, or Forms |
| [Form submissions](#form-submissions) | Submitted | Form | Submissions | Yes | Forms |

A record without a value, for example a contact whose country isn't known, is counted under **(none)**.

## Ready-made tiles

The **Add tile** dialog offers these tiles with their view and settings already chosen. Change them afterward as you like.

| Heading | Tile | Shows |
|---|---|---|
| Audience | New contacts | The number of new contacts, compared with the previous period |
| Audience | New contacts over time | New contacts by day |
| Audience | New contacts by country | The 10 countries with the most new contacts |
| Website | Page visits | Page visits by day |
| Website | Unique visitors | The number of people who viewed a page, compared with the previous period |
| Website | Top pages | Visits and people of each page |
| Website | Top landing pages | The same for the pages where visits start |
| Website | Top referring sites | The 10 sites most visits came from, without your own |
| Website | Activities by type | Every kind of activity by day |
| Forms | Form submissions | Submissions by day |
| Forms | Submissions by form | The 10 forms submitted most |

The Website tiles count tracked visitors only, so their figures can be lower than those of a web analytics tool. With Customer Data Platform the Audience tiles are named after profiles.

Developers can add tiles and remove these ([Ready-made tiles](ready-made-tiles.md)).
{: .developer }

## Contacts

Counts the contacts Xperience created in the range: people seen for the first time, whether or not they gave their name. A contact that was deleted, by hand or by Xperience's clean-up of inactive contacts, no longer counts, so figures for the past can go down.

On a site with Customer Data Platform this data source is called **Profiles** and counts only contacts that belong to a profile ([Customer Data Platform](customer-data-platform.md)).

## Activities

Counts what people do: page visits, form submissions, email clicks, registrations and the site's custom activities.

- **Activity type** in the tile's settings keeps one type. Left at **All activity types**, everything counts.
- **Pages** appears when the type is **Page visit** or **Landing page**. Choose one or more pages by name; leave it empty for all of them.
- **Forms** appears when the type is **Form submission**. Choose one or more forms; leave it empty for all of them.
- **Leave out my own sites** appears with **Pages**. It doesn't count visits that came from another page of your website channels.
- Group or split by **Referring site** to see where visitors came from. It's the domain only, without `www.`: the rest of the address can hold what somebody searched for. A visit without a referring site, for example one typed into the browser or one whose site hides it, is under **(none)**.
- Group or split by **Page** to compare pages. A page counts once, whatever its language, domain or former address. It has its name in the channel's main language; pages with the same name also show their channel and path. An activity without a page, or whose page was deleted, shows its address without what follows a `?`.
- Group or split by **Form** to compare forms. Activities that aren't form submissions are under **(none)**.
- **Unique contacts** counts each person once per group, however often they came. The same person can appear in several groups, so the figures of the groups don't add up to the total.

An activity is only there if Xperience logged it: activity tracking must be on, and the visitor must have agreed where the site asks for consent.

### Compare specific pages

1. Add an **Activities** tile and open its **Properties**.
2. Set **View** to **Line**, **Measures** to **Activities**, **Split by** to **Page** and **Grain** to **Week**.
3. Under **Activities settings**, set **Activity type** to **Page visit** and choose the pages in **Pages**.
4. Select **Apply**. Each page has its own line; from the sixth page on, the least visited are added up as **Other**. For more pages, use **Bar** or **Table**.

![The settings of an Activities tile with two pages chosen](assets/images/built-in-data-sources/pages.png)

![Visits of the two pages by week, one line each](assets/images/built-in-data-sources/visits-by-page.png)

To count one kind of activity next to another, such as visits to a page and submissions of a form, add two tiles.

### Which one for forms?

| | Activities, type **Form submission** | [Form submissions](#form-submissions) |
|---|---|---|
| Counts | Submissions by visitors who are tracked | Every stored submission |
| Unique contacts | Yes | No |
| What people sent | No | Yes, with the **Rows** view |

## Form submissions

Counts the submissions stored for one form, or for all of them.

- **Forms** in the tile's settings picks one or more forms. Leave it empty for all of them. Group or split by **Form** to compare them.
- With the **Rows** view and one form, the tile lists each submission: its date, then the form's first 9 fields. With several forms, or all of them, it lists the date and the form's name, because every form has its own fields.
- To add the tile or change its forms you need **View** for the **Forms** application in the form's workspace, and the drop-down offers only those forms. With several forms that means the workspace of each; with none chosen, every workspace that has a form. Whoever can see the dashboard or view sees the saved tile, without that access ([Permissions › What a person without the permission sees](permissions.md#what-a-person-without-the-permission-sees)). A tile set to read all forms shows new forms too, also ones in workspaces its author or its viewers can't access.
- Submissions that were deleted no longer count, and a tile whose settings name a deleted form asks to be configured.

[Walkthrough: form submissions](walkthrough-form-submissions.md) builds two tiles from this data source step by step.

## Filter by country or channel

A dashboard with a **Contacts** or **Activities** tile has a **Filter** button ([Reading a dashboard › Filter the whole dashboard](reading-a-dashboard.md#filter-the-whole-dashboard)):

| | Country | Channel |
|---|---|---|
| Contacts | The contact's country | Not filtered: a contact doesn't belong to a channel |
| Activities | The country of the contact behind the activity | The channel the activity was logged on, such as a website or an email channel |
| Form submissions | Not filtered | Not filtered |

![The Filters panel with a country and a channel chosen](assets/images/built-in-data-sources/filters.png)

- A tile that can't follow a filter says so under its title, for example **Not filtered by Channel**.
- A stored form submission has neither a contact nor a channel. To see forms by country or channel, use an **Activities** tile with the type **Form submission**; it counts tracked visitors only.
- Contacts whose country isn't known, and activities without a channel, count only while the filter is at **All**.

## Use them in code

In code, for example in [Provisioning dashboards](provisioning-dashboards.md), use these names. A name never changes with Customer Data Platform.
{: .developer }

| Data source | Identifier | Fields | Settings class in `XperienceCommunity.Reporting.BuiltIn` |
|---|---|---|---|
| Contacts | `XperienceReporting.Contacts` | `Created`, `Country`, `NewContacts` | `ContactsSettings`, which is empty |
| Activities | `XperienceReporting.Activities` | `Logged`, `Type`, `Page`, `Form`, `Channel`, `ReferringSite`, `Activities`, `Contacts` | `ActivitiesSettings`: `ActivityType`, the type's code name such as `pagevisit`; `Pages`, the GUIDs of web pages; `LeaveOutOwnSites`; `Forms`, code names of forms |
| Form submissions | `XperienceReporting.FormSubmissions` | `Submitted`, `Form`, `Submissions` | `FormSubmissionsSettings`: `Forms`, the forms' code names |

### Related pages

- [Views](views.md)
- [Permissions](permissions.md)
- [Customer Data Platform](customer-data-platform.md)
- [Ready-made tiles](ready-made-tiles.md)
- [Writing a data source](writing-a-data-source.md)
