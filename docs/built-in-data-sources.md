---
title: Data sources that come with the library
parent: Marketers
nav_order: 42
---

# Data sources that come with the library

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Eight data sources come with the library. Four are always there: **Contacts**, **Activities**, **Form submissions** and **Content items**. Four belong to optional features of Xperience and are switched on by a developer: **Orders** and **Products sold** (a store), **Emails** and **Members**. They are marked *optional* below. An optional data source that isn't switched on isn't offered in the **Add tile** dialog, and its tiles aren't either ([Switch on the optional data sources](getting-started.md#switch-on-the-optional-data-sources)). If one is missing, ask a developer. Find them in the **Add tile** dialog under **Build your own**, or start from a [ready-made tile](#ready-made-tiles). This page says what each one counts, what you can group it by, and what it doesn't include. A new installation's [first dashboard](dashboards.md#the-first-dashboard) uses the first three.

All of them need the **Marketing data** permission ([Permissions › Data source permissions](permissions.md#data-source-permissions)).

| Data source | Dates by | Group or split by | Measures | [Rows](views.md#rows) | [Records](reading-a-dashboard.md#show-the-records-behind-a-number) | Settings |
|---|---|---|---|---|---|---|
| [Contacts](#contacts) | Created | Country, State, Contact status | New contacts | No | Yes | None |
| [Activities](#activities) | Logged | Activity type, Page, Form, Channel, Referring site, Visited site, State, Contact status | Activities, Unique contacts | No | Yes | Activity type, then Pages and Leave out my own sites, or Forms |
| [Form submissions](#form-submissions) | Submitted | Form | Submissions | Yes | Yes | Forms |
| [Orders](#orders) (optional) | Order placed | Status, Payment method, Shipping method, Country, Customer | Orders, Order value, Average order value, Customers, Tax, Shipping | Yes | Yes | Order statuses |
| [Products sold](#products-sold) (optional) | Order placed | Product, SKU, Status, Country | Units, Sales, Orders | No | Yes | Order statuses |
| [Emails](#emails) (optional) | Email sent | Email, Purpose, Channel | Sent, Delivered, Opened, Clicked, Bounced, Unsubscribed, Open rate, Click rate, Unsubscribe rate | No | Yes | Purpose |
| [Members](#members) (optional) | Registered | Status, Sign-in | New members | No | Yes | None |
| [Content items](#content-items) | None: how things are now. A tile can pick Created or Modified | Status, Workflow step, Content type, Channel, Language, Last modified by | Items, Scheduled to publish, Scheduled to unpublish | Yes | Yes | Kind, Content types, Statuses, Workflow steps |

A record without a value, for example a contact whose country isn't known, is counted under **(none)**.

**Records** are what **Show records** lists behind a number. Records and rows are single records, only for people with the right permission ([Permissions › Who can show records](permissions.md#who-can-show-records)).

## Ready-made tiles

The **Add tile** dialog offers these tiles with their view and settings already chosen. Change them afterward as you like.

| Heading | Tile | Shows |
|---|---|---|
| Audience | New contacts | It shows the number of new contacts, compared with the previous period. |
| Audience | New contacts over time | It shows new contacts by day. |
| Audience | New contacts by country | It shows the 10 countries with the most new contacts. |
| Website | Page visits | It shows page visits by day. |
| Website | Unique visitors | It shows the number of people who viewed a page, compared with the previous period. |
| Website | Top pages | It shows visits and people of each page. |
| Website | Top landing pages | It shows visits and people of each page where visits start. |
| Website | Top referring sites | It shows the 10 sites most visits came from, without your own. |
| Website | Activities by type | It shows every kind of activity by day. |
| Forms | Form submissions | It shows submissions by day. |
| Forms | Submissions by form | It shows the 10 forms submitted most. |
| Store (optional) | Orders | It shows the number of orders, compared with the previous period. |
| Store (optional) | Order value | It shows what the orders add up to, compared with the previous period. |
| Store (optional) | Average order value | It shows the average order, compared with the previous period. |
| Store (optional) | Order value over time | It shows order value by day. |
| Store (optional) | Orders by status | It shows the orders of each status. |
| Store (optional) | Orders by month and status | It shows orders placed each month, split by status and stacked. |
| Store (optional) | Orders by country | It shows the countries with the most orders. |
| Store (optional) | Top products | It shows units and sales of the 50 products ordered most. |
| Store (optional) | Top customers | It shows order value and orders of the 50 customers who ordered for the most. |
| Email (optional) | Emails sent | It shows messages sent by day, one for each recipient. |
| Email (optional) | Open rate | It shows the share of delivered emails that were opened, compared with the previous period. |
| Email (optional) | Email results | It shows sent, open rate, click rate and unsubscribed of the 50 emails sent most. |
| Members (optional) | New members | It shows the number of people who registered, compared with the previous period. |
| Members (optional) | New members over time | It shows new members by day. |
| Content | Content by status | It shows the items of each status, as they are now. |
| Content | Created content over time | It shows items by the week they were created, in the range. |
| Content | Recently created content | It shows the 50 newest items, whatever the date range. |
| Content | Recently modified content | It shows the 50 latest changes to items, as they are now. |

The Content tiles count pages, reusable items, emails and headless items; narrow them with **Kind** in the [Content items](#content-items) settings.

The Website tiles count tracked visitors only, so their figures can be lower than those of a web analytics tool. With Customer Data Platform the Audience tiles are named after profiles. The Store tiles are offered on a site without a store too; there the numbers show 0 and the rest shows no data.

![The Store dashboard: orders, order value, average order value, order value over time, orders by status, orders by country and top products](assets/images/built-in-data-sources/store.png)

Developers can add tiles and remove these ([Ready-made tiles](ready-made-tiles.md)).
{: .developer }

## Contacts

Counts the contacts Xperience created in the range: people seen for the first time, whether or not they gave their name. A contact that was deleted, by hand or by Xperience's clean-up of inactive contacts, no longer counts, so figures for the past can go down.

On a site with Customer Data Platform this data source is called **Profiles** and counts only contacts that belong to a profile ([Customer Data Platform](customer-data-platform.md)).

Group or split by [**Contact status**](#contact-status) to see how many of the new contacts your site knows today.

It has no **Rows** view. The records behind its figures show names and email addresses to people who can view **Contact management**, or **Profiles** with Customer Data Platform.

## Activities

Counts what people do: page visits, form submissions, email clicks, registrations and the site's custom activities.

- **Activity type** in the tile's settings keeps one type. Left at **All activity types**, everything counts.
- **Pages** appears when the type is **Page visit** or **Landing page**. Choose one or more pages by name; leave it empty for all of them.
- **Forms** appears when the type is **Form submission**. Choose one or more forms; leave it empty for all of them.
- **Leave out my own sites** appears with **Pages**. It doesn't count visits that came from another page of your website channels: from the domain set in **Channel management**, or from any domain, alias or language-specific domain in the site's `WebsiteChannelDomainOptions`. It uses the domains configured now, so visits from a domain you no longer use count as visits from another site.
- Group or split by **Referring site** to see where visitors came from. It's the domain only, without `www.`: the rest of the address can hold what somebody searched for. A visit without a referring site, for example one typed into the browser or one whose site hides it, is under **(none)**.
- Group or split by **Visited site** to see on which domain things happened, such as your live site or a staging site. It's the domain only, without `www.`, a port or a path. An activity without an address, such as a click in an email, is under **(none)**.
- Group or split by **Page** to compare pages. A page counts once, whatever its language, domain or former address. It has its name in the channel's main language; pages with the same name also show their channel and path. An activity without a page, or whose page was deleted, shows its address without what follows a `?`.
- Group or split by **Form** to compare forms. Activities that aren't form submissions are under **(none)**.
- The **Form** filter applies only to a tile whose **Activity type** is **Form submission**. Any other Activities tile ignores it and says **Not filtered by Form**.
- Group or split by **State** to compare the states of the people behind the activities, as they are stored with their contacts now.
- Group or split by [**Contact status**](#contact-status) to compare what known and anonymous people do. It is their status today, not at the time of the activity.
- **Unique contacts** counts each person once per group, however often they came. The same person can appear in several groups, so the figures of the groups don't add up to the total.
- Your site's [test traffic rule](test-traffic.md) applies to every Activities tile, and no tile can opt out.
- It has no **Rows** view. The records behind its figures list each activity with the contact's name and email address, to people who can view **Contact management**, or **Profiles** with Customer Data Platform.

An activity is only there if Xperience logged it: activity tracking must be on, and the visitor must have agreed where the site asks for consent.

### Compare specific pages

1. Add an **Activities** tile and open its **Properties**.
2. Set **View** to **Line**, **Measures** to **Activities**, **Split by** to **Page** and **Grain** to **Week**.
3. Under **Activities settings**, set **Activity type** to **Page visit** and choose the pages in **Pages**.
4. Select **Apply**. Each page has its own line; from the sixth page on, the least visited are added up as **Other**. For more pages, use **Bar**, **Column** or **Table**.

![The settings of an Activities tile with two pages chosen](assets/images/built-in-data-sources/pages.png)

![Visits of the two pages by week, one line each](assets/images/built-in-data-sources/visits-by-page.png)

To count one kind of activity next to another, such as visits to a page and submissions of a form, add two tiles.

### Which one for forms?

| | Activities, type **Form submission** | [Form submissions](#form-submissions) |
|---|---|---|
| Counts | It counts submissions by visitors who are tracked. | It counts every stored submission. |
| Unique contacts | Yes | No |
| What people sent | No | Yes, with the **Rows** view |

## Contact status

**Contacts** and **Activities** have the field **Contact status**, which tells whether your site knows who a contact is. Group or split a tile by it, or add the **Contact status** filter with [**Manage filters**](dashboards.md#choose-the-filters) to keep only one status. One filter serves both data sources.

| Site | Status | Which contacts have it |
|---|---|---|
| Without Customer Data Platform | **Identified now** | The contact has an email address. |
| Without Customer Data Platform | **Anonymous now** | The contact has no email address. |
| With [Customer Data Platform](customer-data-platform.md) | **Verified now** | Kentico verified the contact's profile, because the person registered as a member. It is the same status as in the **Profiles** application. |
| With Customer Data Platform | **Anonymous now** | Everyone else, also a person who gave a name and an email address in a form. |

For example, you can build the following tiles.

- **How many new contacts do you know?** Add a **Contacts** tile, set **View** to **Donut**, **Group by** to **Contact status** and **Measure** to **New contacts**.
- **Is that changing by week?** On a **Contacts** tile, set **View** to **Column**, **Group by** to **Created**, **Grain** to **Week** and **Split by** to **Contact status**.
- **What do anonymous visitors read?** Add the **Top pages** tile, add the **Contact status** filter to the dashboard and choose **Anonymous now**.
- **What does each group do?** On an **Activities** tile, set **View** to **Bar**, **Group by** to **Activity type** and **Split by** to **Contact status**.

**Orders**, **Products sold**, **Members**, **Form submissions**, **Emails** and **Content items** don't have the field and don't follow the filter. To see form submissions by status, use an **Activities** tile with **Activity type** set to **Form submission** and split it by **Contact status**. It counts tracked visitors only.

### What the figures can't tell you

- **The status is today's.** It isn't the status on the day the contact was created or did something. Kentico doesn't store when a contact became known, so the share of known contacts in a period isn't a conversion rate. To follow conversion over time, use Kentico's [customer journeys](https://docs.kentico.com/documentation/business-users/digital-marketing/customer-journeys).
- **Past figures can change.** Kentico merges contacts with the same email address, so an anonymous contact can disappear into a known one.
- **Deleting inactive contacts can raise the known share of older periods.** If your site deletes inactive contacts automatically (**Settings** > **Digital marketing** > **Contact management**), their activities are deleted with them. Contacts without an email address are likely to be affected more, so the share of known contacts in older periods can rise by itself. Compare only periods shorter than the number of days in that setting.
- **Anonymous now isn't all unknown traffic.** Visitors Kentico doesn't track, for example because they didn't give consent, have no contact and aren't counted at all.

## Form submissions

Counts the submissions stored for one form, or for all of them.

- **Forms** in the tile's settings picks one or more forms. Leave it empty for all of them. Group or split by **Form** to compare them.
- With the **Rows** view and one form, the tile lists each submission: its date, then the form's first 9 fields. With several forms, or all of them, it lists the date and the form's name, because every form has its own fields.
- To add the tile or change its forms you need **View** for the **Forms** application in the form's workspace, and the drop-down offers only those forms. With several forms that means the workspace of each; with none chosen, every workspace that has a form. Whoever can see the dashboard or view sees the saved tile's figures, without that access ([Permissions › What a person without the permission sees](permissions.md#what-a-person-without-the-permission-sees)). Single submissions, in the Rows view, its export and **Show records**, show only from forms in workspaces where the person has **View** for **Forms**. A tile set to read all forms shows new forms too, also ones in workspaces its author or its viewers can't access.
- Submissions that were deleted no longer count, and a tile whose settings name a deleted form asks to be configured.
- The **Form** filter narrows the tile to the chosen forms. Only those that are also the tile's own forms count; if none is, the tile counts nothing. A Rows tile of several forms still lists only the date and the form's name.

[Walkthrough: form submissions](walkthrough-form-submissions.md) builds two tiles from this data source step by step.

## Orders

Counts the orders of your store by the day they were placed.

**All orders count by default, also those that aren't paid, failed or were canceled.** Xperience doesn't know which statuses mean "paid", so it can't leave them out for you. That is why the measure is called **Order value** and not revenue. To count only some orders, open the tile's **Properties** and choose **Order statuses**. Choose them on every tile that should follow the same rule. Leave it empty for all statuses.
{: .warning }

![The Properties panel of the Order value tile with two order statuses chosen](assets/images/built-in-data-sources/store-settings.png)

- **Order value** is the grand total of the orders, with tax and shipping. **Tax** and **Shipping** show those two parts alone. **Average order value** is the average grand total of the orders. **Customers** counts each customer once per group, so the groups of a tile don't add up to the total.
- Group or split by **Status**, **Payment method**, **Shipping method**, **Country** or **Customer**. **Country** is the country of the billing address. **Customer** is the name and the email address; a customer without a name shows the email address.
- With the **Rows** view a tile lists each order: its date, number, customer, status, country and order value. The rows show only to people who can view **Orders**.
- An order without a value, for example one without a payment method or a billing address, is counted under **(none)**.
- An order without a total counts as 0 in sums, and is left out of the average. The average of no orders shows "No data for this range" instead of 0.
- If a status you chose is deleted later, the tile asks to be configured ([Tile messages](tile-messages.md#configure-this-tile)).
- Amounts are in the site's one currency ([The currency](#the-currency)).

## Products sold

Counts what people ordered: the items of the same orders as **Orders**, by the day of the order. It has the same **Order statuses** setting, and all statuses count until you choose some.

- **Units** is the quantity ordered. **Sales** is what the items add up to after discounts, before tax and shipping. **Orders** counts the orders that hold the product, each once per group.
- Group or split by **Product**, **SKU**, **Status** or **Country**.
- A product counts by its SKU, under the latest name it was ordered with, so a renamed product stays one product. Two SKUs that share a name show the SKU after the name. An item without a SKU counts by its name.
- It has no **Rows** view. The records behind its figures list each ordered item with its order number, to people who can view **Orders**.
- The assistant in the AIRA chat can read it, but not **Orders**, which holds customers' names and email addresses ([Asking AIRA about dashboards](aira-agent.md)).

## Emails

Counts emails sent from your email channels: regular emails, form autoresponders, confirmation emails, automation emails and order status change emails. System emails, such as invitations or the dashboard emails of this library, and drafts aren't counted.

**Emails are counted by the day they were sent. Opens, clicks and unsubscriptions count for that day too, whenever they happen.** So the figures of a recent period still grow, and no rate can be above 100%. If yesterday's open rate is lower than usual, it is probably only because people haven't opened the email yet.
{: .warning }

![The Email dashboard: emails sent by day, the open rate and the results of each email](assets/images/built-in-data-sources/email.png)

- Group or split by **Email**, **Purpose** or **Channel**. An email shows its name in its channel's main language. Emails that share a name show their code name too.
- **Sent** is the number of emails to recipients. **Delivered** is the sent emails that didn't bounce. **Opened**, **Clicked**, **Bounced** and **Unsubscribed** count each email to one recipient once, however often it was opened or clicked. A click counts as an open, because blocked images hide opens.
- **Open rate** and **Click rate** divide opens and clicks by the delivered emails. **Unsubscribe rate** divides unsubscriptions by the sent emails. This is how the Statistics page of an email in Kentico does it. The list of emails in Kentico divides opens and clicks by the sent emails, so it shows slightly lower rates when emails bounced.
- An email that bounced at first and was opened later counts as delivered. Opens of an email whose sending isn't recorded are left out. Kentico's own totals differ in these two small ways.
- **Purpose** in the tile's settings keeps one purpose. Leave it at **All purposes** for all of them.
- The **Channel** filter keeps the emails of the chosen channels. A website channel adds no data. The **Country** filter doesn't apply, because the records are anonymous.
- It has no **Rows** view. The records behind its figures list each email to one recipient, and whether it was opened, clicked, bounced or unsubscribed from, to people who can view email channels, and only the emails of those channels. They never say who the recipient was, because Kentico doesn't record it.
- The open rate of a period without emails shows "No data for this range".
- Kentico's Statistics page covers all time. A tile covers the emails sent in its range, so to compare, choose a range that covers all sendings.
- New figures can show some seconds late: Kentico saves the records in batches of about 10 seconds, and a tile keeps its result for 5 minutes by default ([Caching and limits](caching-and-limits.md)).
- Open rates are unreliable in general. Some mail apps, such as Apple Mail, open emails by themselves, and blocked images hide opens. Use clicks to judge an email.
- Bounces show only if Kentico records them one by one ([Known limitations](known-limitations.md#data-sources)). Spam reports aren't available.
- The assistant in the AIRA chat can read it ([Asking AIRA about dashboards](aira-agent.md)).

## Members

Counts the people who registered on your website, by the day they registered. It has no settings and no **Rows** view. Names and email addresses show only in the records behind a figure, to people who can view the **Members** application. The assistant in the AIRA chat can read it ([Asking AIRA about dashboards](aira-agent.md)).

- The measure is **New members**.
- Group or split by **Status**: **Enabled** or **Not enabled**. Or by **Sign-in**: **Own account** or **Outside account**, an account of another service the member signs in with.

## Content items

Counts the pages, reusable items, emails and headless items of your content as they are **now**. By default a tile ignores the date range and says "Not filtered by date range". The **Country**, **State**, **Channel** and **Form** filters don't apply either; the [filters for other fields](#filters-for-other-fields) do.

To count by date, set the tile's [**Date**](views.md#pick-the-date) field:

| **Date** | The range keeps |
|---|---|
| **None (all dates)** (default) | The tile keeps all items. |
| **Created** | The tile keeps the items created in the range. The creation date is stored per language, so a new translation counts as created on the day it was added. |
| **Modified** | The tile keeps the items whose latest change is in the range. An item changed in May and again in June counts in June only. |

With **Created** or **Modified** picked, you can use the **Line** view, group by date and compare with the previous period. Items deleted since aren't counted. **Status**, **Workflow step** and the other values are always the current ones, also with a date picked. How content looked last month isn't stored.

- An item in two languages counts twice, once per language. Folders of a website channel aren't counted.
- Group or split by **Status**, **Workflow step**, **Content type**, **Channel**, **Language** or **Last modified by**. The status is that of the item's latest version:

  | Status | Means |
  |---|---|
  | **Draft** | The item was never published. |
  | **Changes not published** | The item is published and has newer changes that aren't. Kentico labels this status Draft too, so it has a name of its own here. |
  | **Published** | The item is published and has no newer changes. |
  | **Unpublished** | The item was taken offline. |

- **Items** counts the items. **Scheduled to publish** and **Scheduled to unpublish** count those with a date set for it.
- In the tile's settings, **Kind** keeps pages, reusable items, emails or headless items; leave it at **All kinds** for all. **Content types**, **Statuses** and **Workflow steps** keep those you choose; leave them empty for all.
- With the **Rows** view a tile lists each item: **Modified**, **Created**, **Name**, **Content type**, **Channel**, **Language**, **Status**, **Workflow step**, **Scheduled to unpublish** and **Modified by**. The last one is the person's name and user name. Each person gets the items of the workspaces and channels they can view, here and in **Show records**.

![A dashboard with new members, new members over time, content by status and recently modified content](assets/images/built-in-data-sources/content.png)

### Waiting for approval

To list what waits for someone, start from **Recently modified content**:

1. Add the **Recently modified content** tile and open its **Properties**.
2. Under **Content items settings**, choose the **Workflow steps** that mean waiting for someone, such as a review step.
3. Change the **Title**, for example to **Waiting for approval**.
4. Select **Apply**, then **Save**.

### Who can add a Content items tile

Names of unpublished items can give things away, so the person who adds a tile or changes what it reads needs more than **Marketing data** ([Permissions › Data source permissions](permissions.md#data-source-permissions)). They need access to everything the tile reads:

- For reusable items, they need **View** in **Content hub** in each workspace that has reusable items of the chosen kind and content types.
- For pages, emails and headless items, they need **View** for the application of each channel that has such items.
- For a website channel, they also need **Read** on all of its pages, or the channel's **Manage permissions** permission.

**Kind** and **Content types** narrow what the tile reads, and so what it needs. **Statuses** and **Workflow steps** don't, because items move between them. For example, **Kind** set to **Reusable items** needs only the workspaces. Administrators have all access.

If you lack access, **Save** is refused ([Tile messages › You can't see this tile's data](tile-messages.md#you-cant-see-this-tiles-data)). Whoever can see the dashboard sees the saved tile's figures, as with every tile ([Views of a dashboard › What seeing a dashboard opens](dashboard-views.md#what-seeing-a-dashboard-opens)).

### The currency

Xperience stores amounts without a currency, so the library can't know it. Tiles, exports and emails of **Orders** and **Products sold** show amounts in one currency for the whole site, the one a developer gave when switching them on. Nothing is converted. Without a currency, for example for a saved tile on a site that doesn't switch on the store data sources, amounts show as plain numbers. A data source of your developers' own states its own currency.

A developer sets it in `IncludeDigitalCommerce("USD")`: three letters, such as `EUR` ([Getting started › Switch on the optional data sources](getting-started.md#switch-on-the-optional-data-sources)). A wrong code stops the site at startup.
{: .developer }

## How these counts compare with Simple Stats

[Simple Stats](https://github.com/Kentico/xperience-by-kentico-simple-stats) is a Kentico Labs package with fixed reports for the Xperience administration. If a site uses both, most counts match, and the ones below are defined differently. The comparison was made against Simple Stats 2.0.0, so it can go out of date; its [Usage Guide](https://github.com/Kentico/xperience-by-kentico-simple-stats/blob/main/docs/Usage-Guide.md) says what its reports count now.

| Count | This library | Simple Stats | When the numbers differ |
|---|---|---|---|
| [Emails](#emails) sent | It counts one for each message to a recipient, of all purposes unless the tile keeps one. | **Email summary** counts emails, not recipients, and only regular emails. | The numbers differ almost always. One email to 5,000 recipients is 5,000 here and 1 there. Automated, form and confirmation emails count here only. |
| [Email](#emails) open and click rates | It divides by delivered emails and counts a click as an open. It reads Kentico's raw email records, so new figures show within seconds, plus the time a tile keeps its result. It counts each message on the day it was sent. | It divides by delivered emails and counts a click as an open. It reads the email's statistics, which a scheduled task of Kentico recalculates, and uses the email's send date. | Simple Stats can lag until the task runs. A sending that spans midnight falls on different days. |
| Top pages ([Activities](#activities)) | It groups visits by page, with all URLs and languages of a page together. A visit without a page counts under its URL without the query string. It lists the top 50. | It groups by the URL without query string and fragment, so a different host, trailing slash or letter case is a different page. It lists the top 25. | On multilingual sites, and after a page is moved or renamed, Simple Stats shows one page as several rows. |
| Unique visitors and new [contacts](#contacts) with [Customer Data Platform](customer-data-platform.md) on | It counts profiles, which are people Customer Data Platform merged from several contacts. The **New contacts** tile is then called **New profiles**. | It counts contacts. | The numbers differ whenever profiles merge contacts. This library shows lower numbers. |
| Top products ([Products sold](#products-sold)) | It lists the top 50 products, ordered by units. Sales are without tax and shipping. | It lists the top 10 products by revenue. | The two differ in which products are listed, and in their order. |
| Amounts ([Orders](#orders), [Products sold](#products-sold)) | It formats them in the currency given to `IncludeDigitalCommerce` ([Getting started](getting-started.md#switch-on-the-optional-data-sources)). | It uses Kentico's price formatter, like Kentico's **Orders** application. | The numbers are the same. Only the formatting differs. |

The following figures match, because this library and Simple Stats read the same records by the same rule:

- **[Form submissions](#form-submissions):** Both count the rows of the forms' data tables by the date they were stored, not activities.
- **New [contacts](#contacts)** without Customer Data Platform: Both count contacts by creation date, and only those that still exist.
- **New [members](#members):** Both count members by creation date.
- **[Orders](#orders) and order value:** Both count orders by creation date, with all statuses, and add up the grand total with tax and shipping.
- **[Activities](#activities) and page visits over time:** Both count only contacts who consented to tracking, by the activity's channel.

## Show countries on a map

**Contacts**, **Orders** and **Products sold** (the last two are optional) offer the [Map](views.md#map) view. Pick **Country** under **Countries**. For Orders and Products sold, it is the country of the billing address.

## Filter by country, state, channel or form

A dashboard with a **Contacts**, **Activities**, **Form submissions**, **Orders**, **Products sold** or **Emails** tile can have these filters. An editor adds the ones its readers need in edit mode with **Manage filters** ([Dashboards › Choose the filters](dashboards.md#choose-the-filters)). This is what each filter does to the tiles of each data source:

| | Country | State | Channel | Form |
|---|---|---|---|---|
| Contacts | The contact's country | The contact's state | Not filtered: a contact doesn't belong to a channel | Not filtered |
| Activities | The country of the contact behind the activity | The state of the contact behind the activity | The channel the activity was logged on, such as a website or an email channel | The submitted form, only with **Activity type** set to **Form submission** |
| Form submissions | Not filtered | Not filtered | Not filtered | The submitted form |
| Emails (optional) | Not filtered: the records are anonymous | Not filtered | The email channel | Not filtered |
| Members (optional) | Not filtered | Not filtered | Not filtered | Not filtered |
| Content items | Not filtered | Not filtered | Not filtered | Not filtered |
| Orders, Products sold (optional) | The country of the billing address | Not filtered | Not filtered: an order doesn't belong to a channel | Not filtered |

Choose one or more values of a filter; a tile shows data that matches any of them, and different filters apply together ([Reading a dashboard › Filter the whole dashboard](reading-a-dashboard.md#filter-the-whole-dashboard)).

The **Form** filter lists every form by name, to everyone who can see the filter. Choosing a form shows its totals; its submissions still take **View** for the **Forms** application in the form's workspace. A developer can [limit](filters.md#limit-what-a-person-may-see) which forms a person gets.

![The Filters panel with three forms chosen under Form](assets/images/built-in-data-sources/form-filter.png)

![The Filters panel with a country and a channel chosen](assets/images/built-in-data-sources/filters.png)

- A tile that can't follow a filter says **1 filter not applied** in its corner, and lists for example **Not filtered by Channel** there.
- A stored form submission has neither a contact nor a channel. To see forms by country, state or channel, use an **Activities** tile with the type **Form submission**; it counts tracked visitors only.
- For a dashboard per state or group of states, make a [view that locks](dashboard-views.md#filters-in-a-view) the **State** filter to them.
- Contacts whose country or state isn't known, and activities without a channel, count only while the filter is at **All**.

### Select a chart item to filter

In these charts you can select a bar, column, slice, line or country on a map to set the filter to that item alone ([Reading a dashboard › Filter by selecting a chart item](reading-a-dashboard.md#filter-by-selecting-a-chart-item)):

| Data source | Grouped or split by | Sets the filter |
|---|---|---|
| Contacts | Country | Country |
| Contacts, Activities | State | State |
| Activities | Channel | Channel |
| Activities, with **Activity type** set to **Form submission** | Form | Form |
| Form submissions | Form | Form |
| Emails (optional) | Channel | Channel |
| Orders, Products sold (optional) | Country | Country |

The fields in the next section are linked too, on a dashboard that has their filter or lets people [filter by any chart item](dashboards.md#filter-by-any-chart-item). No other grouping is linked.

## Filters for other fields

Besides the filters above, an editor can add these to a dashboard with [**Manage filters**](dashboards.md#choose-the-filters) in edit mode. Their choices are the values in the data of the dashboard's tiles.

| Filter | Data sources | Identifier |
|---|---|---|
| Activity type | Activities | `XperienceReporting.ActivityType` |
| Page | Activities | `XperienceReporting.Page` |
| Referring site | Activities | `XperienceReporting.ReferringSite` |
| Visited site | Activities | `XperienceReporting.VisitedSite` |
| [Contact status](#contact-status) | Contacts, Activities (one filter for both) | `XperienceReporting.ContactStatus` |
| Order status | Orders, Products sold (one filter for both) | `XperienceReporting.OrderStatus` |
| Payment method | Orders | `XperienceReporting.PaymentMethod` |
| Shipping method | Orders | `XperienceReporting.ShippingMethod` |
| Email purpose | Emails | `XperienceReporting.EmailPurpose` |
| Member status | Members | `XperienceReporting.MemberStatus` |
| Member sign-in | Members | `XperienceReporting.MemberSignIn` |
| Content status | Content items | `XperienceReporting.ContentStatus` |
| Content type | Content items | `XperienceReporting.ContentType` |
| Workflow step | Content items | `XperienceReporting.WorkflowStep` |
| Language | Content items | `XperienceReporting.ContentLanguage` |

Customers aren't offered as a filter.

## Use them in code

In code, for example in [Provisioning dashboards](provisioning-dashboards.md), use these names. A name never changes with Customer Data Platform.
{: .developer }

The values of the **Contact status** filter are `identified` and `anonymous`, and with Customer Data Platform `verified` and `anonymous`. Use them in the `FilterValues` of a dashboard declared in code.
{: .developer }

To add fields, filters or conditions to one of these data sources, write an [extender](extending-data-sources.md) instead of a copy of it.
{: .developer }

| Data source | Identifier | Fields | Settings class in `XperienceCommunity.Reporting.BuiltIn` |
|---|---|---|---|
| Contacts | `XperienceReporting.Contacts` | `Created`, `Country`, `State`, `Status`, `NewContacts` | `ContactsSettings` is empty. |
| Activities | `XperienceReporting.Activities` | `Logged`, `Type`, `Page`, `Form`, `Channel`, `ReferringSite`, `VisitedSite`, `State`, `ContactStatus`, `Activities`, `Contacts` | `ActivitiesSettings` has `ActivityType` (the type's code name, such as `pagevisit`), `Pages` (the GUIDs of web pages), `LeaveOutOwnSites` and `Forms` (code names of forms). |
| Form submissions | `XperienceReporting.FormSubmissions` | `Submitted`, `Form`, `Submissions` | `FormSubmissionsSettings` has `Forms`, which holds the forms' code names. |
| Orders | `XperienceReporting.Orders` | `Created`, `Status`, `PaymentMethod`, `ShippingMethod`, `Country`, `Customer`, `Orders`, `OrderValue`, `AverageOrderValue`, `Customers`, `Tax`, `Shipping` | `OrdersSettings` has `OrderStatuses`, which holds the statuses' code names. |
| Products sold | `XperienceReporting.ProductsSold` | `Created`, `Product`, `Sku`, `Status`, `Country`, `Units`, `Sales`, `Orders` | It uses `OrdersSettings`, as Orders does. |
| Emails | `XperienceReporting.Emails` | `Sent`, `Email`, `Purpose`, `Channel`, `EmailsSent`, `Delivered`, `Opened`, `Clicked`, `Bounced`, `Unsubscribed`, `OpenRate`, `ClickRate`, `UnsubscribeRate` | `EmailsSettings` has `Purpose`, which holds the purpose's stored value, such as `Regular`, or is empty for all. |
| Members (optional) | `XperienceReporting.Members` | `Created`, `Status`, `SignIn`, `NewMembers` | None |
| Content items | `XperienceReporting.ContentItems` | `Created`, `Modified`, `Status`, `WorkflowStep`, `ContentType`, `Channel`, `Language`, `ModifiedBy`, `Items`, `ScheduledToPublish`, `ScheduledToUnpublish` | `ContentItemsSettings` has `Kind` (`Website`, `Reusable`, `Email` or `Headless`), `ContentTypes` (code names), `Statuses` (`InitialDraft`, `Draft`, `Published` or `Unpublished`) and `WorkflowSteps` (code names). |

### Related pages

- [Views](views.md)
- [Permissions](permissions.md)
- [Customer Data Platform](customer-data-platform.md)
- [Ready-made tiles](ready-made-tiles.md)
- [Writing a data source](writing-a-data-source.md)
