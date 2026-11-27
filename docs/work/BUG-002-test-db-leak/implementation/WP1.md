# Implementation: BUG-002 Integration tests leak LocalDB databases — WP1

## Round 1
**Plan steps covered:** WP1 steps 1, 2, 3, 5; step 4 not needed (see Deviations)
**Addresses findings:** P7 (fixed), P8 (fixed)
**Disputes findings:** none

### Files changed
| File | Change |
|------|--------|
| `tests/DBAnonymizer.Tests/SqlServerFixture.cs` | modified: server connection unpooled; names tracked before CREATE; per-database drop with guard, SINGLE_USER WITH ROLLBACK IMMEDIATE, retry on 1205/5061/3702, aggregate error; cleanup on failed init |
| `tests/DBAnonymizer.Tests/SqlServerFixtureTests.cs` | added: regression test, dispose drops databases and files while connections are open |
| `README.md` | modified: "Running the tests" says what the run creates and drops; one-time sqlcmd cleanup with target and when-to-run |
| `docs/work/BUG-002-test-db-leak/implementation/WP1.md` | added: these notes |

### Deviations from plan
- Step 1 (reproduce): 4 parallel `dotnet test --no-build` runs on LocalDB, with temporary logging of each created name and each drop result. Result: 8 databases created by the fixtures and 4 extras; all 12 dropped with no SQL error. The 156 `DBAnonymizerTests_*` databases already on the instance (and 312 files) were not touched; their count was 156 before and after. So no error number was observed and the cause of the old leaks is not confirmed. The logging was removed before the final edit.
- Retry list: only 1205, 5061, 3702 (the plan's list), since step 1 showed no other numbers.
- Step 4 (ProcessExit handler) not added: step 1 showed no failed disposal, so the step's condition is not met. The manual Ctrl+C check (AC1 E1.2) is not run by me; it needs an interactive run.
- The regression test (`Dispose_drops_every_database...`) probably also passes on the old fixture, since the old drop already used ROLLBACK IMMEDIATE. It guards the behaviour, but does not prove the fix.
- Pooling=false is applied to the server connection string only, not to the test database connection strings, so the code under test still uses pooled connections.
- Line endings: the working copy uses CRLF (`core.autocrlf`), so the two C# files are saved as CRLF to match their neighbours.
- `README.md` fails `prettier --check` both before and after this change (CRLF and existing content). It was not reformatted, to avoid churn outside the section.

### Findings with no change, and disputed findings
- P7 (fixed): the README no longer states a count of 3 per run; it says "a few temporary databases". The new test adds 2 per run, so the old count was wrong.
- P8 (fixed): the regression test checks `sys.master_files` rows for the captured physical names on every server (count 0 after the drop). `File.Exists` is asserted only when `DBANONYMIZER_TEST_SQL` is unset (LocalDB).

### Minor findings not fixed
none

### Commands run
- `dotnet build tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj` → 0 warnings, 0 errors
- `dotnet test --project tests/DBAnonymizer.Tests --no-build` ×4 in parallel (with temporary logging) → all passed, 0 SQL errors, 12 databases dropped
- `dotnet test --project tests/DBAnonymizer.Tests` (final) → total 146, succeeded 145, skipped 1, failed 0
- `dotnet test ... --filter "FullyQualifiedName~SqlServerFixtureTests"` → passed
- `dotnet format tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj --verify-no-changes --include <the two fixture files>` → no changes
- LocalDB count of `DBAnonymizerTests_*` databases: 156 before, 156 after the runs
- Cleanup SQL of the README checked as a dry run (generated 27456 characters, not executed)
- Manual Ctrl+C run and the `DBANONYMIZER_TEST_SQL` (Docker) run: not done (see Deviations)

## Round 2
**Plan steps covered:** WP1 step 4 (ProcessExit safety net, on user decision D3); test seam for QA Q2/Q3 (user decision D4)
**Addresses findings:** Q2, Q3 (seam only; tests are for the Tester), Q4 (step 4 added), Q5, Q6, C2, C3, S1
**Disputes findings:** none

### Files changed
| File | Change |
|------|--------|
| `tests/DBAnonymizer.Tests/SqlServerFixture.cs` | modified: internal test seam (execute step and retry check); ProcessExit safety net; skip path drops tracked names; comment on pooling corrected; private overload renamed `CreateTrackedDatabaseAsync` |
| `README.md` | modified: sqlcmd target wording (`-S` and `-E` replaced for Docker); "use only on a server kept for these tests" |
| `docs/work/BUG-002-test-db-leak/implementation/WP1.md` | modified: these notes |

### Findings addressed
- Q2, Q3: `internal SqlServerFixture(Func<string, string, Task> execute, Func<Exception, bool> isRetryable)` added; the public parameterless constructor passes the real execute step and the SQL retry check. The retry check takes `Exception` because `SqlException` has no public constructor, so a test can throw a retryable fake. Usage: `new SqlServerFixture(execute, isRetryable)`. Q3 example: an `execute` that throws on `CREATE DATABASE` and a non-skip exception (only `SqlException` takes the skip path on LocalDB). The seam changes nothing on the default path.
- Q4: plan step 4 implemented on user decision D3. `InitializeAsync` registers `AppDomain.CurrentDomain.ProcessExit` before CREATE; the handler runs `DropDatabasesAsync` synchronously, and a failure is written to stderr. `DisposeAsync` and the failed-init cleanup unregister it. Limit: a hard kill (`taskkill /F`, a crash) runs no ProcessExit handler, so the Tester should test a normal exit path (for example, a test host that exits after `InitializeAsync` without `DisposeAsync`) as well as a kill, and expect the kill to leave databases.
- Q5: the skip path now runs `CleanUpAfterFailedInitAsync` (guarded drop of tracked names) before `_serverConnectionString` is nulled. Residual gap: if the client times out while the server still runs CREATE, the database may appear after the drop, so the guard finds nothing. Not covered; the README cleanup remains the fallback.
- Q6: comment now says only what the code does: the fixture leaves no idle connection open to the server it drops databases on. Pooling stays as it is.
- C2: README now says to replace `-S` and `-E` with `-S localhost,1433 -U sa -P <password>` for the Docker container.
- C3: private overload renamed `CreateTrackedDatabaseAsync`.
- S1: README now says the cleanup is for a server kept for these tests.

### Findings not addressed (not routed to me)
- Q1 (major): test for a failing drop (isolation, AggregateException). Not routed to me; the seam above makes it possible: `new SqlServerFixture(execute, isRetryable)` with an `execute` that throws on `DROP`.
- C1 (minor): `SqlServerFixtureTests.cs` calls `CreateDatabaseAsync` before the `try`. Not routed to me; I did not change the test file.

### Commands run
- `git branch --show-current` → `devagents/BUG-002-test-db-leak`
- `dotnet build tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj` → 0 warnings, 0 errors
- `dotnet format tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj --verify-no-changes --include <SqlServerFixture.cs, SqlServerFixtureTests.cs>` → exit 0, no changes
- `npx prettier --check README.md` → warns, as in round 1 (CRLF and existing content, not reformatted)
- `dotnet test --project tests/DBAnonymizer.Tests --filter "FullyQualifiedName~SqlServerFixtureTests"` → passed (1/1)
- Not run: the Ctrl+C / kill checks (Tester), the Q1-Q3 tests (Tester), `DBANONYMIZER_TEST_SQL` run (no Docker here)

## Round 3
**Plan steps covered:** WP1 steps 2-3 (follow-up to round 2)
**Addresses findings:** Q8 (fixed), C5 (accepted, see below)
**Disputes findings:** none

### Files changed
| File | Change |
|------|--------|
| `tests/DBAnonymizer.Tests/SqlServerFixture.cs` | modified: `IsRetryableDropError` is now `internal static` with a summary, so a test can call the real predicate |
| `docs/work/BUG-002-test-db-leak/implementation/WP1.md` | modified: these notes |

### Findings addressed
- Q8: `IsRetryableDropError` (`SqlServerFixture.cs:188`) is `internal static`. A test can call `SqlServerFixture.IsRetryableDropError(e)` with a real `SqlException` (for example 8134 from `SELECT 1/0`) for the positive case (1205, 5061, 3702) and for a negative one. The default constructor still passes it, so the default path is unchanged.
- C5 (accepted, not changed): the skip-path cleanup can add up to one more ConnectTimeout (30 s) when LocalDB times out rather than failing fast. I did not add a filter on the error number: SqlException numbers for an unreachable server (-2, 53, 2) do not reliably tell "no connection was made" apart from "CREATE reached the server and then failed", and the cleanup is what covers that second case (see round 2, Q5). The cost is only paid on a machine where LocalDB is unreachable and times out; the reviewer rated it minor.

### Deviations from plan
None.

### Findings with no change, and disputed findings
none

### Minor findings not fixed
- C5: see above (accepted cost, not a filter).

### Commands run
- `git branch --show-current` → `devagents/BUG-002-test-db-leak`
- `dotnet build tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj` → 0 warnings, 0 errors
- `dotnet format tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj --verify-no-changes --include tests/DBAnonymizer.Tests/SqlServerFixture.cs` → no changes
- `dotnet test --project tests/DBAnonymizer.Tests --no-build --filter "FullyQualifiedName~SqlServerFixtureTests"` → 8 passed, 0 failed
- Not run: the Q8 predicate test (Tester writes it)
