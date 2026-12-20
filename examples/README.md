# Examples

> **Preview:** this library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

`DancingGoat` is Kentico's Dancing Goat sample site (template `kentico-xperience-sample-mvc` 32.0.2) with `XperienceCommunity.Reporting` added by project reference. It's for trying the Dashboards application and for the screenshots in the docs.

The library is registered in `Program.cs` with one line:

```csharp
builder.Services.AddXperienceReporting();
```

## Two databases

The library must work both with and without Kentico's Customer Data Platform. Customer Data Platform can't be turned off once a database has used it, so the example uses two databases:

| Launch profile | Database | Customer Data Platform | URL |
|---|---|---|---|
| `DancingGoat` | `xbyk_reporting` | off | http://localhost:36955/admin |
| `DancingGoat (Customer Data Platform)` | `xbyk_reporting_cdp` | on | http://localhost:36956/admin |

The second profile sets `ReportingExample:CustomerDataPlatform` to `true` and points the connection string at the second database. Never run that profile against `xbyk_reporting`.

## Create the databases

You need the .NET 10 SDK, a local SQL Server that accepts your Windows account, and an Xperience license key in a text file. From the repository root:

```powershell
dotnet tool restore
```

```powershell
cd examples/DancingGoat
```

```powershell
dotnet kentico-xperience-dbmanager -- -s localhost -d xbyk_reporting -a "<admin password>" --hash-string-salt "<CMSHashStringSalt from appsettings.json>" --license-file "<path to license.txt>"
```

```powershell
dotnet kentico-xperience-dbmanager -- -s localhost -d xbyk_reporting_cdp -a "<admin password>" --hash-string-salt "<CMSHashStringSalt from appsettings.json>" --license-file "<path to license.txt>"
```

## Run

```powershell
dotnet run --project examples/DancingGoat --launch-profile DancingGoat
```

```powershell
dotnet run --project examples/DancingGoat --launch-profile "DancingGoat (Customer Data Platform)"
```

Sign in at `/admin` as `administrator` with the password you chose.
