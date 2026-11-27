# Request: CHORE-005 Quality tools

**ID:** CHORE-005  **Type:** CHORE
**Requested by:** user, 2026-11-27

## What the user asked for
"setup this project" — the user chose this setup at session start. Set up the project for DevAgents: add the mutation, coverage and complexity tools QA uses, fill `quality` in `.devagents/config.json`, and settle `assurance` (WORKFLOW.md → Quality tools and assurance).

## Problem / motivation
Gives every later plan and review the same project choices to build and check against.

## Acceptance criteria
- [ ] AC1: `quality.mutation` runs Stryker.NET as a local dotnet tool on the changed files and writes a mutation-testing JSON report
  - E1.1: `dotnet tool restore` in a fresh clone → `dotnet-stryker` available (WORKFLOW.md table: .NET)
  - E1.2: the Tester runs the configured mutation command once on a real file → completes and writes the report (WORKFLOW.md)
- [ ] AC2: `quality.coverage` produces a Cobertura report from coverlet (which has per-method complexity, so no `complexity` entry)
  - E2.1: the Tester runs the coverage command once → Cobertura XML at `quality.coverage.report` (WORKFLOW.md table: .NET)
  - E2.2: tests under Microsoft.Testing.Platform (global.json) → coverage still collected (global.json)
- [ ] AC3: `assurance` is set in `.devagents/config.json` to the user's choice (user)
- [ ] AC4: `node .devagents/devagents.mjs preflight` no longer reports `Quality tools: not set up` (WORKFLOW.md)

## Questions
none open

## Project context
- `README.md`: hosted public instance with no sign-in; `Anonymizer` settings (RestrictConnections, MaxConcurrentRuns, MaxRowsPerRun), DNS-rebinding defence, CSP and security headers; runs with `dotnet run --project src/DBAnonymizer.csproj`; tests with `dotnet test --project tests/DBAnonymizer.Tests` (integration tests on LocalDB or `DBANONYMIZER_TEST_SQL`); deployed to an Azure Web App by GitHub Actions.

## Constraints and non-goals
No production code changes. Existing tests and CI keep passing.
