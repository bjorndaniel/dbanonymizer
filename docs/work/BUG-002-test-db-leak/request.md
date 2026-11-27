# Request: BUG-002 Integration tests leak LocalDB databases

**ID:** BUG-002  **Type:** BUG
**Requested by:** user, 2026-11-27

## What the user asked for
Found in CHORE-005: 190 `DBAnonymizerTests_*.mdf`/`_log.ldf` files (about 3.2 GB) were left in the user profile by test runs and filled the disk. Drop the test database and delete its files after each run.

## Problem / motivation
See the referenced project documents.

## Acceptance criteria
- [ ] AC1: after a test run, no database created by the run is left on the server, and no `DBAnonymizerTests_*` files are left on disk (user)
  - E1.1: run `dotnet test --project tests/DBAnonymizer.Tests` on LocalDB → the count of `DBAnonymizerTests_*` files in the user profile is the same before and after (CHORE-005 escalation)
  - E1.2: a test fails or is cancelled mid-run → the database is still dropped when the fixture is disposed (assumed)
- [ ] AC2: with `DBANONYMIZER_TEST_SQL` set, the run drops its database the same way and leaves no database behind (README)
- [ ] AC3: existing leftovers from earlier runs are not deleted automatically by the tests (assumed: deleting files outside the run is the user's choice); the README says how to clean them up once

## Questions
none open

## Project context
- `docs/architecture.md`: A1-A23, the stack and patterns as the code is (Blazor Server monolith, SqlClient set-based SQL, xunit.v3 on MTP, GitHub Actions deploy).
- `docs/coding-guidelines.md`: CG1-CG82; CG5 (Async suffix, renames by a separate chore), CG81 (format gate), CG50/CG51 (integration tests on real SQL Server).
- `docs/security-model.md`: AC1-AC5, TB1-TB8, T1-T20.
- `README.md`: Settings (`Anonymizer` section, self-hosters may switch protections off by environment variable), Running the tests (LocalDB or `DBANONYMIZER_TEST_SQL`).

## For bugs: reproduction
Run the test suite several times on LocalDB; `C:\Users\<user>\DBAnonymizerTests_*.mdf` files accumulate. Expected: none left after each run.

## Constraints and non-goals
No change to production code.
