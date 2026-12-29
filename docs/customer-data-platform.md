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

On a site with Customer Data Platform, the **Contacts** data source is called **Profiles** in the **Add tile** dialog, the ready-made tiles are called **New profiles** and so on, and the [data sources that come with the library](built-in-data-sources.md) count profiles. The names of the measures stay the same: **New contacts** and **Unique contacts** both mean profiles there. Give the tile a title that says so.

![The Add tile dialog on a site with Customer Data Platform, with ready-made tiles named after profiles](assets/images/customer-data-platform/add-tile-profiles.png)

The library's data sources count people in the following way.

- **New contacts** counts the profiles by the day their contact was created. Two profiles that were merged into one count once.
- **Unique contacts** counts the profiles with at least one activity in the range, again counting a merged profile once.
- **Activities** and **Form submissions** count the same activities and submissions as without Customer Data Platform.

### Profiles before Customer Data Platform

Contacts from before Customer Data Platform was turned on don't become profiles. They don't count in **Profiles**, and what they did counts as activities but not as unique contacts. A range that starts before Customer Data Platform was turned on therefore shows few or no people in its early part, and the comparison with the previous period can show a rise that isn't one.

### Contact status

The [**Contact status**](built-in-data-sources.md#contact-status) field and filter of **Profiles** and **Activities** use Kentico's profile verification instead of the email address. A person is **Verified now** after registering as a member, as in the **Profiles** application. Everyone else is **Anonymous now**, also a person who gave a name and an email address in a form, and in **Activities** also a contact without a profile.

A view, tile or dashboard that chose **Identified now** before Customer Data Platform was turned on matches nothing afterward, because that status no longer exists. Open it and choose again.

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
