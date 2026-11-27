# Request: CHORE-003 Security model

**ID:** CHORE-003  **Type:** CHORE
**Requested by:** user, 2026-11-27

## What the user asked for
"setup this project" — the user chose this setup at session start. Set up the project for DevAgents: draft `docs/security-model.md` (access model, trust boundaries, threat model) from the code and the user's answers (WORKFLOW.md → Security model).

## Problem / motivation
Gives every later plan and review the same project choices to build and check against.

## Acceptance criteria
- [ ] AC1: `docs/security-model.md` exists, from `.devagents/templates/security-model.md`, with Access model (AC1, ...), Trust boundaries (TB1, ...) and Threat model (T1, ...) entries, each with an ID
  - E1.1: each threat names its impact, what stops it and its status → present (WORKFLOW.md)
  - E1.2: a protection the README describes (RestrictConnections, DNS-rebinding check, CSP) → appears as a control against a threat (README.md)
- [ ] AC2: the user approved the actors, boundaries and open threats (user)

## Questions
- Asked at intake; answers go under Decisions.

## Project context
- `README.md`: hosted public instance with no sign-in; `Anonymizer` settings (RestrictConnections, MaxConcurrentRuns, MaxRowsPerRun), DNS-rebinding defence, CSP and security headers; runs with `dotnet run --project src/DBAnonymizer.csproj`; tests with `dotnet test --project tests/DBAnonymizer.Tests` (integration tests on LocalDB or `DBANONYMIZER_TEST_SQL`); deployed to an Azure Web App by GitHub Actions.

## Constraints and non-goals
No source code changes. No plan, tests or code review (WORKFLOW.md → Security model).
