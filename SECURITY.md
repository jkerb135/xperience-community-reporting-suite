# Security

> **Preview:** this library is a prerelease. Security fixes go into the latest prerelease only.

## Reporting a vulnerability

Report vulnerabilities privately through [GitHub's private vulnerability reporting](https://github.com/jkerb135/xperience-community-reporting-suite/security/advisories/new). Don't open a public issue.

Include the library version, the Xperience by Kentico version, whether Customer Data Platform is on, and the steps to reproduce. You'll get a reply within 7 days.

## Scope

In scope: the `XperienceCommunity.Reporting` package, including its admin pages, page commands, data source query building, CSV export and permission checks. Also in scope:

- `XperienceCommunity.Reporting.Mcp`: its secret, and the check that only requests from the same computer are answered.
- `XperienceCommunity.Reporting.Aira`: which dashboards and data the analyst reads for a person, and what it sends to AIRA.

Out of scope: the `examples/` site, which is a local sample and not meant for production, and vulnerabilities in Xperience by Kentico itself, which go to [Kentico](https://github.com/Kentico/.github/blob/main/SECURITY.md).
