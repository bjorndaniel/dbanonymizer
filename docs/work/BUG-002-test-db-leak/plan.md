# Plan: BUG-002 Integration tests leak LocalDB databases

| | |
|---|---|
| **ID** | BUG-002 |
| **Type** | BUG |
| **Status** | implemented 2026-11-27 |
| **Size** | S — one test-support file, one new test file, README |
| **Security-sensitive** | no — test code only; no input, auth or production change |
| **UI-facing** | no — test infrastructure |
| **Opened** | 2026-11-27 |
| **Plan round** | 2 |

## Summary
`SqlServerFixture.DisposeAsync` already drops its databases, yet 95+ `DBAnonymizerTests_*` databases are left on `(localdb)\MSSQLLocalDB`, nearly all MULTI_USER, so the ALTER never succeeded. Most cleanups work; the leaks coincide with several `dotnet test` runs sharing the instance at once, which fits transient lock/deadlock errors (1205, 5061, 3702) plus a first-failure abort in the cleanup loop.
- Choice: harden the fixture only (test code): per-database isolation, bounded retry with backoff on 1205/5061/3702, `Pooling=false`, SINGLE_USER (never OFFLINE), guarded drops, aggregate error.
- Choice: reproduce first with 3-4 parallel runs and record the error numbers seen; fix what is observed.
- Verification checks only the run's own databases, never a global count, and the plan deletes no existing leftovers (AC3); README gives a one-time script to run when no tests are active.

## Context found
- `tests/DBAnonymizer.Tests/SqlServerFixture.cs`: `InitializeAsync` creates `DBAnonymizerTests_<guid>`; `CreateDatabaseAsync(collation)` adds extras (`AnonymizerServiceIntegrationTests.cs:282`); `DisposeAsync` (lines 50-62) does `ClearAllPools`, then ALTER+DROP per database with no try/catch.
- Two `IClassFixture` users (`AnonymizerServiceIntegrationTests`, `IndexPageTests`): 3 databases per run.
- README "Running the tests" (line 318) says it "drops it afterwards".
- Guidelines: CG20/CG21 (catch handling), CG50/CG51 (real SQL Server, `SkipIfUnavailable`, `TestContext.Current.CancellationToken`), CG81 (`dotnet format`); `.editorconfig`. Architecture A5.

## Work packages
| WP | Scope | Size | Files (exclusive) | Depends on |
|----|-------|------|-------------------|------------|
| WP1 | Reliable cleanup, regression test, README | S | `tests/DBAnonymizer.Tests/SqlServerFixture.cs`, `tests/DBAnonymizer.Tests/SqlServerFixtureTests.cs` (new), `README.md` | — |

## Steps
### WP1
1. **Reproduce** — do not drop existing databases (other runs share the instance). Temporarily log each fixture-created name and every cleanup exception with its SQL error number. Run 3-4 parallel `dotnet test --project tests/DBAnonymizer.Tests` from the worktree, then check for the logged names that `DB_ID(name)` is non-NULL or files remain. Record the error numbers in the implementation notes; remove the logging.
2. **Harden `DisposeAsync`** — `SqlServerFixture.cs`: master connection with `Pooling = false` after `ClearAllPools`; per database, independently in try/catch: `IF DB_ID(N'<name>') IS NOT NULL BEGIN ALTER DATABASE ... SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ...; END` in one batch. Retry up to ~5 times with growing delay on `SqlException.Number` 1205, 5061, 3702 (plus any others step 1 shows); collect remaining failures and throw one `AggregateException` at the end. Never use `SET OFFLINE`: it leaves the .mdf/.ldf on disk.
3. **Track names early** — add each name to the tracked list before `CREATE DATABASE` (guarded drops tolerate a non-existent database). If `InitializeAsync` fails after tracking (non-skip path), run the same cleanup in a catch and rethrow; any best-effort catch excludes `OperationCanceledException` and reports or rethrows (CG20/CG21).
4. **Cancelled runs (E1.2)** — manual Ctrl+C of one `dotnet test` run, checking its own databases. Only if disposal is skipped, add a `ProcessExit` handler in `InitializeAsync` (synchronous best-effort drop of tracked names, unregistered in `DisposeAsync`).
5. **README** — "Running the tests": the run creates and drops its databases (3 per run), also with `DBANONYMIZER_TEST_SQL`; add a one-time `sqlcmd` cleanup of old leftovers (`name LIKE 'DBAnonymizerTests[_]%'`, SINGLE_USER WITH ROLLBACK IMMEDIATE, DROP), stating it must run only while no tests are running, which server it targets (the `-S` value, LocalDB or `DBANONYMIZER_TEST_SQL`), and that tests never do this themselves.

## Tests
| AC / example | Test | Type | WP |
|----|------|------|----|
| E1.2 / regression | `SqlServerFixtureTests`: `new SqlServerFixture()`, `InitializeAsync`, `CreateDatabaseAsync("Latin1_General_CS_AS")`, leave a pooled open connection to each, `DisposeAsync`; assert `DB_ID` is NULL for both and files are gone; uses `SkipIfUnavailable` and the context cancellation token | integration | WP1 |
| AC1 / E1.1 | Tester runs the suite on LocalDB, collects the databases the fixtures created (logged names or `sys.master_files.physical_name`), asserts `DB_ID` NULL and files gone. A plain count is valid only if no other run is active, and the report says so | integration (manual) | WP1 |
| AC1 / E1.2 | Manual Ctrl+C run, same own-database check | manual | WP1 |
| AC2 | Same own-database check with `DBANONYMIZER_TEST_SQL` set (Docker server from the README, if available) | integration (manual) | WP1 |
| AC3 | Review: no code deletes pre-existing databases; README text present | review | WP1 |

Real SQL Server as existing (CG50); no Testcontainers.

## Security considerations
Test hygiene only: no input, auth, secrets or dependencies; no trust boundary (TB1-TB8) crossed. Cleanup targets only names the fixture generated; the README script uses a pattern and is run deliberately. No update to `docs/security-model.md`.

## UX considerations
None: not UI-facing.

## Risks and rollback
- The cause may be outside the fixture (for example sessions killed by another process); step 1 settles this, and the retry list follows what it shows.
- A hard kill still leaves databases; the README cleanup covers that.
- Rollback: revert the commit; test code and docs only.

## Out of scope
Automatic deletion of existing leftovers; production code; renaming the prefix.

## Revisions
- P1: step 1 reproduces with parallel runs and records error numbers; step 2 retries 1205/5061/3702 with backoff.
- P2: manual cleanup removed from step 1; checks use the run's own databases (Tests).
- P3: automated regression test added; manual Ctrl+C check in step 4.
- P4: SINGLE_USER, never OFFLINE; guarded drops; CG20/CG21 catches (steps 2-3).
- P5: README step 5 states when and where to run the script; "databases" plural.
- P6: trimmed.
