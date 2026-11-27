VERDICT: APPROVED

# Plan review: BUG-002 Integration tests leak LocalDB databases, round 2

**Reviewed:** plan
**Reviewer:** Elizebeth (plan-reviewer)

## Earlier findings
| ID | Status | Note |
|----|--------|------|
| P1 | resolved | Step 1 now reproduces with 3-4 parallel runs and records the SQL error numbers. Step 2 retries 1205/5061/3702, plus whatever step 1 shows, with bounded backoff and per-database isolation. |
| P2 | resolved | The manual drop is gone from step 1. The Tests table checks only the run's own databases (`DB_ID` and files) and allows a plain count only when no other run is active. |
| P3 | resolved | The automated `SqlServerFixtureTests` regression test and the manual Ctrl+C check are both in the plan. |
| P4 | resolved | Step 2 says SINGLE_USER, never OFFLINE, and guards each drop with `DB_ID`. Step 3's catches follow CG20/CG21 and exclude `OperationCanceledException`. |
| P5 | resolved | Step 5 says to run the script only while no tests are running, names the target server through `-S`, and uses the plural. |
| P6 | maintained (nit) | The plan went from 6.8 KB to 6.5 KB, still well over the ~4 KB budget for S. This does not block. |

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| P7 | minor | Step 5; Tests row E1.2/regression | The new regression test builds its own `SqlServerFixture` and adds a main database and an extra one. A run then creates 5 databases, not the "3 per run" the README is told to state. | In the README, say "a few temporary databases" or give the count including the new test. |
| P8 | minor | Tests row E1.2/regression | CI sets `DBANONYMIZER_TEST_SQL` to a Docker SQL Server (`.github/workflows/main_anonymizer.yml:44`). There, `physical_name` is a path inside the container, so a host `File.Exists` check passes whether or not the files were deleted. | Assert the files are gone only for LocalDB. Elsewhere, assert that `DB_ID` is NULL and the `sys.master_files` rows for the captured names are gone. |

## Attacks the plan survived
- Retry after a half-done batch: the ALTER succeeds and the DROP fails, leaving the database in SINGLE_USER. A retry with `IF DB_ID … ALTER … ROLLBACK IMMEDIATE; DROP` still reclaims it, and a second drop of a database that is already gone is a no-op.
- Deadlock victim (1205) mid-batch: the batch aborts, the database is left unchanged, and the retry covers it. This was P1's main scenario.
- Error numbers other than the three listed (such as 5064 for a database in single-user mode with a user connected): step 2 adds whatever step 1 observes.
- Tracking names before `CREATE` (step 3): the main name is already a readonly field (`SqlServerFixture.cs:13`). The guarded drop makes cleaning up a database that was never created harmless. The LocalDB-unavailable path still nulls `_serverConnectionString` (`:42`), so disposal skips correctly.
- `AggregateException` from `DisposeAsync`: xunit reports it as a fixture cleanup failure. That surfaces a leak instead of hiding it (CG20/CG21), and the retries keep it from being flaky in CI.
- Regression test with an open connection to each database: `ClearAllPools` does not close connections that are in use, so `ROLLBACK IMMEDIATE` is genuinely exercised. That is the scenario a pool-only fix would miss.
- AC3: no step drops a database the run did not create. The README script runs only by hand and states when and where.
- Classification S/no/no still fits: only the fixture, one new test file and the README change. No production, CI or dependency change, and no trust boundary is crossed.
- Single work package: all three files are exclusive to it, with no dependencies.
- No Testcontainers, so CG50 and A5 still hold.

## Checked and fine
- `tests/DBAnonymizer.Tests/SqlServerFixture.cs:50-62` matches the plan's description. `SqlServerFixtureTests.cs` does not exist yet, so adding it as a new file is correct.
- The README section "Running the tests" (around line 318) is the right place for step 5.

## Notes for the PM
- The brief contained only template fields and the task. Nothing was ignored.
- My only actions were reads of the worktree files and the plan's size. Nothing was changed.
