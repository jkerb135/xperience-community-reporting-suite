# XperienceCommunity.Reporting.Mcp

> **Preview, for development only.** Never run this server on a site that others can reach.

> **Community project.** It is not built, maintained or supported by Kentico.

A local MCP server for [XperienceCommunity.Reporting](https://www.nuget.org/packages/XperienceCommunity.Reporting). A coding agent such as Claude Code, Copilot or Cursor sees which data sources your Xperience by Kentico site has, saves a dashboard, checks that every tile loads, and turns the finished dashboard into C# for your repository.

## Install

> **Not released yet.** The package isn't on nuget.org.

Add it next to `XperienceCommunity.Reporting`, in the same version:

```powershell
dotnet add package XperienceCommunity.Reporting.Mcp --prerelease
```

The server needs a secret and a mapped endpoint before an agent can connect. [Building dashboards with a coding agent](https://jkerb135.github.io/xperience-community-reporting-suite/mcp-server) has the steps.

## Support

Report bugs through [GitHub issues](https://github.com/jkerb135/xperience-community-reporting-suite/issues), and security issues [privately](https://github.com/jkerb135/xperience-community-reporting-suite/security/advisories/new). Distributed under the MIT License.
