# Request: FEAT-001 Warning when hosted protections are off

**ID:** FEAT-001  **Type:** FEAT
**Requested by:** user, 2026-11-27

## What the user asked for
Security hardening for T18 (protections switched off by configuration) and T3 (service-principal sign-in) in `docs/security-model.md`.

## Problem / motivation
See the referenced project documents.

## Acceptance criteria
- [ ] AC1: outside Development, when `RestrictConnections` is false or `MaxConcurrentRuns` or `MaxRowsPerRun` is 0, the page shows a visible warning naming which protections are off (D1)
  - E1.1: Production, `RestrictConnections=false` → warning shown, naming it (D1)
  - E1.2: Production, all protections on (appsettings.json defaults) → no warning (D1)
  - E1.3: Development (appsettings.Development.json, limits 0) → no warning (D1)
  - E1.4: Production, `MaxRowsPerRun=0` only → warning names that limit (D1)
- [ ] AC2: the app still starts and works in every case; nothing is blocked by the warning (D1)
- [ ] AC3: the plan records the result of the STS URL check; if SqlClient/MSAL uses a server-supplied URL without validation, `ActiveDirectoryServicePrincipal` is rejected while `RestrictConnections` is on, with a generic message; otherwise unchanged (D2)
  - E3.1: restricted, `Authentication=ActiveDirectoryServicePrincipal`, check found unsafe → connection rejected before any network call (D2)
  - E3.2: unrestricted (local) → service-principal sign-in still works (D2, README)
- [ ] AC4: `docs/security-model.md` T18 and T3 (and open questions 1 and 4) are updated with the outcome; README Settings documents the warning

## Questions
- Q1 → D1
- Q2 → D2

## Project context
- `docs/architecture.md`: A1-A23, the stack and patterns as the code is (Blazor Server monolith, SqlClient set-based SQL, xunit.v3 on MTP, GitHub Actions deploy).
- `docs/coding-guidelines.md`: CG1-CG82; CG5 (Async suffix, renames by a separate chore), CG81 (format gate), CG50/CG51 (integration tests on real SQL Server).
- `docs/security-model.md`: AC1-AC5, TB1-TB8, T1-T20.
- `docs/ux-guidelines.md`: UX1-UX53, known issues K1-K8 (to be fixed in a later item).
- `README.md`: Settings (`Anonymizer` section, self-hosters may switch protections off by environment variable), Running the tests (LocalDB or `DBANONYMIZER_TEST_SQL`).

## Constraints and non-goals
No startup failure (D1). No IaC or Azure changes.
