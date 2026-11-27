# Request: CHORE-004 UX guidelines

**ID:** CHORE-004  **Type:** CHORE
**Requested by:** user, 2026-11-27

## What the user asked for
"setup this project" — the user chose this setup at session start. Set up the project for DevAgents: draft `docs/ux-guidelines.md` from the Blazor UI, the user's answers and the default rules, and set up the UX preview (WORKFLOW.md → UX guidelines).

## Problem / motivation
Gives every later plan and review the same project choices to build and check against.

## Acceptance criteria
- [ ] AC1: `docs/ux-guidelines.md` exists, from `.devagents/templates/ux-guidelines.md`, every guideline with an ID (UX1, ...)
  - E1.1: a question the user answered "don't know" → filled from `.devagents/ux-defaults.md` (WORKFLOW.md)
  - E1.2: the UI as it is (Blazor, Blazored.Modal, open-iconic) → described as the current look and components (src/)
- [ ] AC2: the user approved the principles and open questions (user)

## Questions
- Asked at intake; answers go under Decisions.

## Project context
- `README.md`: hosted public instance with no sign-in; `Anonymizer` settings (RestrictConnections, MaxConcurrentRuns, MaxRowsPerRun), DNS-rebinding defence, CSP and security headers; runs with `dotnet run --project src/DBAnonymizer.csproj`; tests with `dotnet test --project tests/DBAnonymizer.Tests` (integration tests on LocalDB or `DBANONYMIZER_TEST_SQL`); deployed to an Azure Web App by GitHub Actions.

## Constraints and non-goals
No source code changes. No plan, tests or code review (WORKFLOW.md → UX guidelines).
