## What this changes

<!-- One or two sentences: the problem and how this change solves it. Link the issue: "Fixes #123". -->

## How it was checked

- [ ] `dotnet build XperienceCommunity.Reporting.slnx` passes
- [ ] `dotnet test XperienceCommunity.Reporting.slnx` passes
- [ ] `dotnet format whitespace XperienceCommunity.Reporting.slnx --verify-no-changes --exclude examples` passes
- [ ] Tried in the example site (`examples/DancingGoat`) when the change is visible in the admin
- [ ] Checked with Customer Data Platform on and off when the change touches contacts, profiles or activities

## Docs

- [ ] The pages in `docs/` that describe this behavior are updated, and their samples still match (`DocsSampleTests`)
- [ ] Screenshots are updated when the admin UI changed

## Breaking changes

<!-- List any change to public types, registration attributes, stored dashboard data or permissions. Write "None" if there are none. -->
