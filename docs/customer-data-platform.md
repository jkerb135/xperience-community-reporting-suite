---
title: Customer Data Platform
parent: Marketers
nav_order: 80
---

# Customer Data Platform

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Dashboards work on sites with and without Kentico's Customer Data Platform. With it, the people your site knows are **profiles** instead of contacts, and the data sources that come with the library count profiles. This page explains what you see differently.

Whether a site uses Customer Data Platform is decided by its developers, and once it's on it can't be turned off. It's a preview feature of Xperience by Kentico.

## Profiles instead of contacts

On a site with Customer Data Platform, every "contacts" in the data sources that come with the library reads "profiles": <!-- verify in WP-6b -->

| Without Customer Data Platform | With Customer Data Platform |
|---|---|
| The **Contacts** data source | The **Profiles** data source |
| New contacts | New profiles |
| Unique contacts (in **Activities**) | Unique profiles |

What they count:

- **New profiles** counts the profiles created in the range. Two profiles that were merged into one count once.
- **Unique profiles** counts the profiles with at least one activity in the range, again counting a merged profile once.
- **Activities** and **Form submissions** count the same activities and submissions as without Customer Data Platform.

### Profiles before Customer Data Platform

Contacts from before Customer Data Platform was turned on don't become profiles. A tile whose range starts before the first profile says so under its title, for example "Profiles exist from Dec 1, 2026. Earlier contacts don't count." Its comparison with the previous period may then say there's no previous period to compare with. Read such figures as "since Customer Data Platform", not as a drop. <!-- verify in WP-6b -->

## What isn't available

Customer Data Platform doesn't record some data that sites without it do, such as custom activities and email marketing. Data sources and custom widgets built on that data are marked by their developers as working only without Customer Data Platform:

- They aren't offered in the **Add tile** dialog.
- A tile of one that's already on a dashboard, for example one moved from another environment, shows "Not available with this site's marketing setup" and loads nothing ([Tile messages › Not available with this site's marketing setup](tile-messages.md#not-available-with-this-sites-marketing-setup)).

The opposite also exists: a data source made for profiles only isn't offered, and doesn't load, on a site without Customer Data Platform.

Developers mark data sources and widgets for one setup, and can name them differently in each, with the registration's `Availability` and `CustomerDataPlatformDisplayName`.
[Customer Data Platform in code](developer-customer-data-platform.md)
{: .developer }

### Related pages

- [Tile messages](tile-messages.md)
- [Views](views.md)
- [Customer Data Platform in code](developer-customer-data-platform.md)
