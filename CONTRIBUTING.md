# Contributing

> **Preview:** this library is a prerelease. Its API and behavior may include breaking changes before 1.0, based on feedback.

Thanks for helping. Bug reports, docs fixes and pull requests are all welcome.

## Before you start

- **Bugs and ideas:** open an issue first with the bug report or feature request template, so we can agree on the change before you write it.
- **Security issues:** report them privately, as [SECURITY.md](SECURITY.md) explains.
- **Setup:** [docs/Contributing-Setup.md](docs/Contributing-Setup.md) explains how to build, test and run the example site with and without Customer Data Platform.

## Pull requests

1. Fork the repository and create a branch from `main`.
2. Keep each pull request to one change. Add or update tests for behavior you change.
3. Update the pages in `docs/` that describe the behavior. C# samples on those pages are files in `examples/DancingGoat/Reporting/Docs/`, and `DocsSampleTests` fails if a page and its file differ.
4. Fill in the pull request template.

CI must pass before a pull request can merge: the whitespace check, then the Release build and the tests. Pull requests are squash-merged into `main`.

## Releases

For maintainers. All packages share the `Version` in `Directory.Build.props` and are released together. `XperienceCommunity.Reporting.Mcp` and `XperienceCommunity.Reporting.Aira` aren't released yet: `IsPackable` is `false` in their project files.

1. In a pull request, set `Version` and describe the release in [CHANGELOG.md](CHANGELOG.md) under a heading with exactly that version, such as `## 0.1.0-preview.2`.
2. After the merge, run the **Release** workflow by hand on `main`. It tests and packs without publishing; install the packages it leaves on the run in a test site.
3. Push a tag with a `v` before the version, such as `v0.1.0-preview.2`. The workflow publishes the packages to nuget.org and creates the GitHub release. A version on nuget.org can't be replaced or deleted, only unlisted.

Publishing needs this set up once:

- on nuget.org, a [trusted publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) policy for this repository with the workflow file `release.yml` and the environment `release`;
- on GitHub, an environment `release` with the secret `NUGET_USER`, the nuget.org profile name. Add yourself as a required reviewer to approve each release.

## Code style

- Follow `.editorconfig`.
- Every type and member has a documentation comment.
- The library's files are grouped by topic. Types developers use are in `Sources`, `Filters`, `Results`, `Widgets`, `Dashboards` and `Registration`, and keep the namespace `XperienceCommunity.Reporting` whatever folder they are in, so moving a file never breaks a site. The other folders hold the types only the library uses, in the namespace of the top folder.
- Each data source that comes with the library has its own folder in `BuiltIn`, with one file for the source, its settings and each list of options.
- Write in US English.
- Keep personal data out of logs and exception messages.
