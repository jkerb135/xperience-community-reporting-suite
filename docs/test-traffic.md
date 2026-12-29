---
title: Test traffic
parent: Marketers
nav_order: 47
---

# Test traffic

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Keep your own testing out of the numbers. One rule for the whole site says which activities are test traffic, such as visits to a staging site or to pages that your team tests, and every tile of the [**Activities**](built-in-data-sources.md#activities) data source leaves them out. Nothing is deleted, so the activities count again as soon as you remove the rule.

![The Test traffic page with one group of two conditions, Visited site is staging.dancinggoat.example or Page contains contacts, and the line that says how many activities the rule leaves out](assets/images/test-traffic/rule.png)

You find the rule in the **Dashboards** application: the **Test traffic** button on the list of dashboards opens it. The button shows only to people with the **Manage test traffic** permission, and to administrators ([Permissions › Give a role access to dashboards](permissions.md#give-a-role-access-to-dashboards)). There is one rule, for every dashboard, workspace and person.

## Set up the rule

1. Open the **Dashboards** application and select **Test traffic**.
2. Select **Add group**. The group starts with one condition.
3. Choose the **Field**, then the **Comparison**.
4. Give the condition its value. For **is** and **is not**, choose one or more under **Values**, or type a value and select **Add "…"**. For **contains**, **starts with** and **ends with**, type one text under **Text**.
5. Select **Add condition** for another condition in the same group, or **Add group** for another group.
6. In **Leave out activities that match any of these groups.** and **An activity matches when any of these conditions are true.**, choose **any** or **all**.
7. Read the line above the groups, such as "Leaves out 26 of 1,832 activities of the last 30 days.", to check that the rule does what you expect.
8. Select **Save**. The message "Saved. The numbers of all dashboards follow the rule now." confirms it. Reload a dashboard that was already open.

**Save** stays unavailable until you change the rule and every condition has a value.

## An example

Dancing Goat's team tries new things on a staging site, `staging.dancinggoat.example`, and tries its contact form on the **Contacts** page. The rule in the picture above has one group that matches when **any** of these conditions is true:

| Field | Comparison | Value |
|---|---|---|
| Visited site | is | `staging.dancinggoat.example` |
| Page | contains | `contacts` |

An activity on the staging site, or on a page whose name contains "contacts", counts in no Activities tile. The second condition leaves out every visitor of that page, real visitors too, so describe test traffic as narrowly as you can.

## Fields and comparisons

The fields are the fields of **Activities** that can also be a [dashboard filter](built-in-data-sources.md#filters-for-other-fields): **Activity type**, **Page**, **Referring site**, **Visited site** and **Contact status**. A field that a developer added to Activities as a filter shows too. Country, state, channel and form aren't fields of the rule.

| Comparison | The condition is true when |
|---|---|
| **is** | The activity has one of the values. |
| **is not** | The activity has a value, and it is none of the values. |
| **contains**, **starts with**, **ends with** | The name that people see has the text in it, at its start or at its end. Upper and lower case don't matter. |

- **Contact status** offers only **is** and **is not**.
- The **Values** list holds up to 1,000 values from all activities, also from those that the rule leaves out already.
- A typed value for **is** or **is not** is compared with the stored value, not with the name. Type a site as its domain only, without `www.`, a port or a path, such as `staging.dancinggoat.example`. Choose a **Page** or an **Activity type** from the list, or use **contains** for a page.
- Changing the **Field** clears the values. So does changing between **is** or **is not** and the three text comparisons.

## What the rule leaves out

Every tile of **Activities** follows the rule, and no tile can opt out. That covers totals, comparisons with another period, **Show records**, CSV exports, [emails](email-reports.md#what-the-email-shows), [printed dashboards](dashboards.md#print-a-dashboard), the [AIRA agent](aira-agent.md) and the tile checks of the [MCP server](mcp-server.md). Dashboard filters whose choices are read from the data, such as **Page** or **Visited site**, offer only values of the remaining activities.

A tile that follows a saved rule says **Test traffic left out** under its ⓘ button, also when the rule leaves nothing out of it.

![The Activities by type tile with its information button open, showing Test traffic left out](assets/images/test-traffic/tile-note.png)

Only **Activities** follows the rule. **Contacts**, **Form submissions**, the other data sources and custom widgets still count the people and the forms of your testers.

## What is never left out

- **The site's own domains, by address.** A condition on **Visited site** or **Referring site** never matches a domain of your website channels: the domain set in **Channel management**, or any domain, alias or language-specific domain in the site's configuration. So a rule that names your staging site doesn't empty the dashboards on the staging site itself. The protection covers these two fields only. A condition on **Page** or **Activity type** can leave out activities on your own domains.
- **Activities without a value.** An activity that has no value for the field never matches a condition on it, not even with **is not**. For example, a click in an email has no address, so it has no **Visited site**, and a visit that was typed into the browser has no **Referring site**.

If the staging site's domain is also listed in the production site's configuration, for example as an alias, the rule can't leave it out there.

## When something is wrong

| The page says | What it means |
|---|---|
| "Give every condition a value to see what the rule leaves out." | A condition is unfinished. Add a value or remove the condition. |
| "The activities couldn't be counted in time. You can still save the rule." | Counting took longer than a tile may take. |
| "The rule doesn't work with the site's data. Check the values you typed. The event log has the details." | The query failed, so the rule isn't saved. |
| "The activities couldn't be counted. Change the rule to try again." | The request for the count didn't get through. |
| "The rule couldn't be saved. Try again." | The request to save didn't get through. |
| "The field … no longer exists, so this condition leaves nothing out. Remove it, or ask a developer to bring the field back." | The developer's field is gone. Its condition is never true, so a group that needs **all** its conditions matches nothing. The log records a warning. |
| "The saved rule can't be read, so tiles that count activities show an error. Build the rule again and save it." | The stored rule is damaged. Tiles of Activities say [This tile couldn't load](tile-messages.md#this-tile-couldnt-load) instead of showing numbers with test traffic in them. |

## Turn the rule off

1. Open **Test traffic**.
2. Select **Remove group** on each group.
3. Select **Save**. The page says "No rule is set up. All activities count."

## Good to know

- The rule makes tiles slower, mostly while their results aren't cached ([Known limitations › Test traffic](known-limitations.md#test-traffic)).
- The rule moves to other environments with continuous integration ([Deployment](deployment.md#move-dashboards-between-environments)).

Code that reads activities itself, such as a custom widget, doesn't follow the rule by itself ([SQL data sources › Leave test traffic out of your own queries](sql-data-sources.md#leave-test-traffic-out-of-your-own-queries)).
{: .developer }

### Related pages

- [Data sources that come with the library](built-in-data-sources.md)
- [Tile messages](tile-messages.md)
- [Permissions](permissions.md)
