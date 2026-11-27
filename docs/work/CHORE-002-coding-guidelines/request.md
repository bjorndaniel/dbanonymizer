# Request: CHORE-002 Coding guidelines

**ID:** CHORE-002  **Type:** CHORE
**Requested by:** user, 2026-11-27

## What the user asked for
"setup this project" — the user chose this setup at session start. Set up the project for DevAgents: write `docs/coding-guidelines.md` from the existing code, tools and the user's answers (WORKFLOW.md → Coding guidelines).

## Problem / motivation
Gives every later plan and review the same project choices to build and check against.

## Acceptance criteria
- [ ] AC1: `docs/coding-guidelines.md` exists, from `.devagents/templates/coding-guidelines.md`, every rule with an ID (CG1, ...), a source and a level (must | should)
  - E1.1: a rule a tool already enforces (analyzer, .editorconfig) → listed with the tool, not repeated as a rule (WORKFLOW.md)
  - E1.2: the user's answer differs from the code → the user's answer wins (WORKFLOW.md)
- [ ] AC2: the user approved the areas, levels and final document (user)

## Questions
none open

## Project context
- `README.md`: hosted public instance with no sign-in; `Anonymizer` settings (RestrictConnections, MaxConcurrentRuns, MaxRowsPerRun), DNS-rebinding defence, CSP and security headers; runs with `dotnet run --project src/DBAnonymizer.csproj`; tests with `dotnet test --project tests/DBAnonymizer.Tests` (integration tests on LocalDB or `DBANONYMIZER_TEST_SQL`); deployed to an Azure Web App by GitHub Actions.

## Constraints and non-goals
No source code changes. No plan review, tests or code review (WORKFLOW.md → Coding guidelines).
