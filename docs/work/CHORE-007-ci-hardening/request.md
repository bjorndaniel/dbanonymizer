# Request: CHORE-007 CI hardening

**ID:** CHORE-007  **Type:** CHORE
**Requested by:** user, 2026-11-27

## What the user asked for
Security hardening for T19 in `docs/security-model.md`: pin GitHub Actions to commit SHAs and add a permissions block.

## Problem / motivation
See the referenced project documents.

## Acceptance criteria
- [ ] AC1: every third-party action in `.github/workflows/main_anonymizer.yml` is pinned to a full commit SHA, with the version tag in a comment (T19)
  - E1.1: `uses: actions/checkout@<40-hex sha> # v4.x.y` → pinned (assumed format)
  - E1.2: the pinned SHA is the commit of the tag currently used, so behaviour is unchanged (assumed)
- [ ] AC2: the workflow has a top-level `permissions:` block with least privilege (`contents: read`), and a job that needs more gets it at job level only (T19)
- [ ] AC3: the workflow still builds, tests against the SQL Server service container and deploys with the publish profile (D1)
  - E3.1: the workflow file is valid YAML and the triggers are unchanged (assumed)
- [ ] AC4: `docs/security-model.md` T19 and TB6 are updated (pins and permissions done; OIDC still open)

## Questions
- Q1 → D1

## Project context
- `docs/architecture.md`: A1-A23, the stack and patterns as the code is (Blazor Server monolith, SqlClient set-based SQL, xunit.v3 on MTP, GitHub Actions deploy).
- `docs/coding-guidelines.md`: CG1-CG82; CG5 (Async suffix, renames by a separate chore), CG81 (format gate), CG50/CG51 (integration tests on real SQL Server).
- `docs/security-model.md`: AC1-AC5, TB1-TB8, T1-T20.
- `README.md`: Settings (`Anonymizer` section, self-hosters may switch protections off by environment variable), Running the tests (LocalDB or `DBANONYMIZER_TEST_SQL`).

## Constraints and non-goals
No OIDC, no Azure changes (D1). No Dependabot.
