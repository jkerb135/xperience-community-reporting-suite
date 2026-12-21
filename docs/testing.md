---
title: Testing
parent: Developers
nav_order: 120
---

# Testing

> **Preview:** This library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Catch a broken registration in a test run instead of at the site's startup: one call checks every data source, widget and filter registration, and runs every `Describe`, exactly as the site does. No database and no running site needed.

## Check the registrations

<!-- sample: Testing.cs#registrations-check -->
```csharp
/// <summary>Checks the site's report registrations without starting the site.</summary>
public static class ReportRegistrationsCheck
{
    /// <summary>
    /// Reads every data source, widget and filter registration of the discoverable assemblies and runs each data source's
    /// <c>Describe</c>, exactly as the site does at startup. Needs no database.
    /// </summary>
    /// <exception cref="InvalidOperationException">When a registration or description is invalid; the message lists every problem.</exception>
    public static void Run() => new ServiceCollection().AddXperienceReporting();
}
```

Call it from a test:

- It succeeds when every registration is valid.
- It throws `InvalidOperationException` listing every problem at once otherwise, with the same text as the startup error ([Troubleshooting › Startup errors](troubleshooting.md#startup-errors)).

It reads the registrations of the assemblies marked `AssemblyDiscoverable` that are loaded or referenced, so the test project must reference the project with your registrations. On the example site the check finds the six sample registrations and the payment method filter.

What it checks:

- identifiers: valid code names, unique, filters registered;
- display names, permissions, sizes, `CacheMinutes` and `Availability`;
- that every class is concrete and derives from the right base class;
- every `Describe`: at most one time dimension, at least one measure, unique field identifiers, no text measures, SQL expressions and `From` for SQL data sources, valid currency codes.

## Test queries against a database

`ReportQuery` and `ReportContext` have internal constructors, so a test can't call `Query` or `Load` directly with a context of its own. Test your data source's logic in plain methods it calls, and the data source itself on the site: add a tile of each view to a dashboard of a development database. <!-- verify in WP-6b -->

### Related pages

- [Troubleshooting](troubleshooting.md)
- [Getting started › What is checked at startup](getting-started.md#what-is-checked-at-startup)
- [Example site](example-site.md)
