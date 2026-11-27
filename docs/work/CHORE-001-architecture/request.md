# Request: CHORE-001 Architecture document

**ID:** CHORE-001  **Type:** CHORE
**Requested by:** user, 2026-11-27

## What the user asked for
"setup this project" — the user chose this setup at session start. Set up the project for DevAgents: record the architecture of the existing code in `docs/architecture.md` (WORKFLOW.md → Architecture).

## Problem / motivation
Gives every later plan and review the same project choices to build and check against.

## Acceptance criteria
- [ ] AC1: `docs/architecture.md` exists, from `.devagents/templates/architecture.md`, every choice with an ID (A1, ...)
  - E1.1: every area that applies to this project (runtime, pattern, UI framework, data access, validation, auth, config and secrets, logging, testing, linting, build/CI/deploy) has an entry → present (WORKFLOW.md)
  - E1.2: the entries describe what the existing code uses, not a new stack → as the code is (WORKFLOW.md: existing code)
- [ ] AC2: the user approved each area and the final document (user)

## Questions
none open

## Project context
- `README.md`: hosted public instance with no sign-in; `Anonymizer` settings (RestrictConnections, MaxConcurrentRuns, MaxRowsPerRun), DNS-rebinding defence, CSP and security headers; runs with `dotnet run --project src/DBAnonymizer.csproj`; tests with `dotnet test --project tests/DBAnonymizer.Tests` (integration tests on LocalDB or `DBANONYMIZER_TEST_SQL`); deployed to an Azure Web App by GitHub Actions.

## Constraints and non-goals
No source code changes. No plan review, tests or code review (WORKFLOW.md → Architecture).
