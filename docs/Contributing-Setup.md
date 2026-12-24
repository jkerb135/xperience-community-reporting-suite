# Contributing setup

> **Preview:** this library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

## Requirements

- You need the .NET 10 SDK, in the version that `global.json` names.
- The administration client needs Node.js 24.11 or later, or 22.18 or later in version 22.
- The example site needs SQL Server on your machine.
- The example site also needs an Xperience by Kentico license key.

## Build and test

```powershell
dotnet build XperienceCommunity.Reporting.slnx
```

```powershell
dotnet test XperienceCommunity.Reporting.slnx
```

The tests don't need a database. Those that run the built-in data sources' queries on SQL Server are skipped unless `REPORTING_TEST_DATABASE` holds the connection string of an Xperience database; they only read it. CI runs them on a new database for every pull request. A weekly workflow, **Newest Xperience**, runs all tests with the newest Xperience version. To run them yourself:

```powershell
$env:REPORTING_TEST_DATABASE = "Data Source=localhost;Initial Catalog=<database>;Integrated Security=True;Encrypt=False"; dotnet test XperienceCommunity.Reporting.slnx
```

The administration client has tests of its own. Run them in `src/XperienceCommunity.Reporting/Admin/Client`, after `npm ci --ignore-scripts`:

```powershell
npm test
```

## Example site

`examples/DancingGoat` is Kentico's Dancing Goat sample with this library added by project reference, in two databases: one with Customer Data Platform and one without. [examples/README.md](../examples/README.md) explains how to create the databases and run each one.

## Formatting

CI checks whitespace with:

```powershell
dotnet format whitespace XperienceCommunity.Reporting.slnx --verify-no-changes --exclude examples
```

Run it without `--verify-no-changes` to fix the files. `examples/` is Kentico's sample code and keeps its own formatting.
