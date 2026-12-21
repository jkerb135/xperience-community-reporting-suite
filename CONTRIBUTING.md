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

## Code style

- Follow `.editorconfig`.
- Every type and member has a documentation comment.
- Write in US English.
- Keep personal data out of logs and exception messages.
