VERDICT: CHANGES_REQUESTED

# Plan review: BUG-002 Integration tests leak LocalDB databases, round 1

**Reviewed:** plan
**Reviewer:** Elizebeth (plan-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| P1 | major | Steps 1 and 2; Risks | The plan treats the leak as a single-run problem, and its reproduction (one `dotnet test` on a "clean LocalDB") will likely not show it. Evidence collected today on `(localdb)\MSSQLLocalDB`: the LocalDB error.log, which starts at 21:00:46, records 308 successful `Setting database option SINGLE_USER to ON for database 'DBAnonymizerTests_…'`, so cleanup runs and works most of the time. In the same window 54 databases were created and leaked. Several runs share the instance at once: 6 databases were created between 21:01:51.760 and .873, 10 `dotnet.exe` processes were live, and the leftover count grew from the plan's 95 to 149 during this review. Every leftover except one is MULTI_USER with AUTO_CLOSE ON, so the ALTER never succeeded for them. That fits concurrent `ALTER … WITH ROLLBACK IMMEDIATE`/`DROP` failing with a deadlock (1205) or lock error (5061) across processes, or the first-failure abort at `SqlServerFixture.cs:57-61`. Step 2 only retries on "in use" (3702), so a deadlock victim still leaks, and AC1 still fails in the real environment, where DevAgents runs tests from several worktrees at once. | Step 1 also reproduces with 3-4 parallel `dotnet test` runs from the worktree, and records the SQL error numbers it sees. Step 2 retries the ALTER+DROP on the transient errors observed, at least 1205, 5061 and 3702, with a bounded retry count and backoff. |
| P2 | major | Step 1 ("drop the leftovers by hand first"); Tests AC1/E1.1, AC2 | Dropping every `DBAnonymizerTests_%` database with `ROLLBACK IMMEDIATE` kills the sessions of other runs in progress on the shared instance (see P1), so their tests fail. It also deletes the user's existing leftovers, which AC3 leaves to the user's choice. On top of that, a before/after count of files and `sys.databases` rows is not a reliable check while other runs are creating and leaking databases. | Remove the manual cleanup from step 1. Implementer and Tester check the run's own databases: log or collect the names the fixture creates (or their `sys.master_files.physical_name`), then assert that `DB_ID(name)` is NULL and the files are gone after the run. A plain count is only valid when no other run is active, and the test report must say so. |
| P3 | minor | Tests, E1.2 row | The plan says an automated check "is not possible without a second fixture lifecycle". It is possible: a test can `new SqlServerFixture()`, call `InitializeAsync`, `CreateDatabaseAsync("Latin1_General_CS_AS")`, leave a pooled connection to it, call `DisposeAsync`, then assert both databases are gone and their files deleted. That gives a real regression test (CG50/CG51: `SkipIfUnavailable`, `TestContext.Current.CancellationToken`). E1.2's actual values (a failing test, a cancelled run) have no test. | Add that automated test in `SqlServerFixtureTests.cs` (WP1). Add a manual Ctrl+C check of one run, which also decides whether step 4 is needed. |
| P4 | minor | Step 2 wording; Step 3 | Step 2's sentence "Prefer `DROP DATABASE` after `SET OFFLINE …` is not needed" is garbled. `SET OFFLINE` must never be used: dropping an offline database leaves its .mdf/.ldf on disk, which breaks AC1 directly. In step 3, tracking the name before `CREATE` means cleanup may try to drop a database that does not exist. | Say plainly: keep SINGLE_USER, never OFFLINE. Guard each drop with `IF DB_ID(N'…') IS NOT NULL`. Any best-effort catch (steps 3-4) follows CG20/CG21: report or rethrow, and exclude `OperationCanceledException`. |
| P5 | minor | Step 5 (README cleanup script) | The pattern-based `ROLLBACK IMMEDIATE; DROP` script kills test runs in progress. Run with a `DBANONYMIZER_TEST_SQL` connection, it also hits a shared server. The README line "Each run creates a temporary database" is also inaccurate: a run creates 3. | The README says to run the script only while no tests are running, names the server it targets explicitly, and says "databases" (plural). |
| P6 | nit | Whole plan | About 6.8 KB against roughly 4 KB for S. | Trim the Context and Tests prose next revision. |

## Attacks the plan survived
- Orphan files: all 149 leftover file sets match a registered database (none are detached), so the README's DROP-based cleanup does remove the files, as AC3 requires.
- Classification: S/no/no fits. Only the fixture, README and an optional test file change, with no production, CI or dependency change, and no trust boundary in security-model.md is crossed.
- Fixture users: only `AnonymizerServiceIntegrationTests` and `IndexPageTests` use it (`IClassFixture`), and the extra database comes from `AnonymizerServiceIntegrationTests.cs:282`, as the plan says.
- Existing behaviour: ALTER and DROP already run in one batch on the same connection (`SqlServerFixture.cs:60`). Step 2 keeps that and adds per-database isolation, so no regression.
- Pooling=false for master plus `ClearAllPools`: cannot break a parallel class's in-use connections.
- AC2: the same fixture path serves `DBANONYMIZER_TEST_SQL`, so the hardening covers it, and the plan has a check for it.
- AC3: no step deletes databases the run did not create (step 1 aside, see P2).
- Testcontainers: not adopted, consistent with A5.

## Checked and fine
- `SqlServerFixture.cs:50-62`: there is no per-database try/catch. A failure on an extra database skips the main one.
- Git history: the drop logic existed from the first commit (8f87437), so this is a failure of the cleanup, not a missing one.
- CG50/CG51 and A5 are followed. No Testcontainers.

## Notes for the PM
- The leak is ongoing on the user's machine: 95 leftover databases at plan time, 149 now, about 34 MB each, from concurrent test runs in other processes. The disk filled once already. The user may want to stop parallel test runs or run a one-time cleanup before this item lands.
- The LocalDB error.log shows many `Process ID N was killed by hostname …` entries (21:03), so something is killing sessions on the shared instance right now. The implementer's step 1 observations will be noisy while that goes on.
- My only actions: read-only queries on LocalDB (`sys.databases`, `sys.master_files`, `sys.dm_exec_sessions`) and a read of its error.log, decoded to a temp file and then deleted. Nothing in the repository was changed.
