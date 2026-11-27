# Test report: BUG-002

## Round 1
RESULT: PASS

| AC | Result | Evidence |
|---|---|---|
| AC1 / E1.1 | pass | `dotnet test` on LocalDB: 145 passed, 1 skipped; `DBAnonymizerTests_*.mdf` count 156 before and 156 after (no other run known to be active). `SqlServerFixtureTests` checks own databases: DB_ID NULL, master_files rows 0, files gone |
| AC1 / E1.2 | partly | Not run: needs interactive Ctrl+C; disposal on failure covered by try/finally and the regression test with open connections. Left to QA/user |
| AC2 | partly | Not run: no Docker server. Test asserts via sys.master_files on any server |
| AC3 | pass | Review: no code deletes pre-existing databases; README has the one-time sqlcmd cleanup |

| Suite | Result |
|---|---|
| dotnet test | 146 total, 145 passed, 1 skipped |
| dotnet format --verify-no-changes | clean |
| build | 0 errors |

Tests added: 0 (implementer's `tests/DBAnonymizer.Tests/SqlServerFixtureTests.cs` kept).

## Breaks
| # | Break | Result |
|---|---|---|
| B1 | drop without SINGLE_USER | caught |
| B2 | guard inverted | caught |
| B3 | extra DBs not tracked | caught |

## Round 2
RESULT: PASS

| AC | Result | Evidence |
|---|---|---|
| AC1 / E1.1 | pass | Full suite 153 total, 152 passed, 1 skipped. LocalDB leftover count moves with other work items' runs (159-161), so it is not a clean before/after; the regression test checks the run's own databases |
| AC1 / E1.2 | pass (by test) | `A_process_that_exits_without_disposing_the_fixture_drops_its_database` runs the test exe as a child that creates a database and exits without disposing; the parent asserts `DB_ID` NULL. A hard kill runs no ProcessExit handler, so it was not tested (it would leak by design) |
| AC2 | partly | Not run: no Docker server (as in round 1) |
| AC3 | pass | Unchanged from round 1 |

| Finding | Test |
|---|---|
| Q1 | `Dispose_drops_the_other_databases_and_throws_when_one_drop_fails` |
| Q2 | `Dispose_retries_a_drop_that_fails_with_a_retryable_error_and_then_succeeds`, `Dispose_does_not_retry_an_error_that_is_not_retryable` |
| Q3 | `Initialize_drops_the_tracked_database_and_rethrows_the_original_error_when_create_fails`, `Initialize_rethrows_the_original_error_even_when_the_cleanup_drop_fails_too` |
| Q4 | the process-exit test above (plus child test `Child_creates_a_fixture_and_exits_without_disposing`, a no-op unless the env var is set) |
| C1 | regression test: setup moved inside the `try` |

The Q3/Q1/Q2 fakes skip on non-Windows without `DBANONYMIZER_TEST_SQL`. Q5 skip path (needs a `SqlException`) is not tested.

| Suite | Result |
|---|---|
| dotnet test | 153 total, 152 passed, 1 skipped |
| dotnet format --verify-no-changes (both fixture files) | clean |
| build | 0 errors |

Files: `tests/DBAnonymizer.Tests/SqlServerFixtureTests.cs`. Mutation: not set up (no quality.mutation).

## Breaks
| # | Break | Result |
|---|---|---|
| B1 | retry disabled | caught |
| B2 | no per-database isolation | caught |
| B3 | failed init no cleanup | caught |
| B4 | ProcessExit not registered | caught |
| B5 | aggregate not thrown | caught |
| B6 | retry predicate ignored | caught |

## Round 3
RESULT: PASS

AC results unchanged from round 2 (AC1 pass, AC3 pass, AC2 not run: no Docker). Production code unchanged.

| Finding | Fix |
|---|---|
| Q7 | `Initialize_drops_the_tracked_database_when_LocalDB_cannot_be_used_and_skips` (real `SqlException` from `SELECT 1/0`) |
| Q8 | `The_retry_check_accepts_no_error_that_is_not_a_lock_error` (real 8134 and a non-SQL exception are not retryable; the positive 1205/5061/3702 case is not tested, a real SqlException cannot be raised with those numbers) |
| Q10, C4 | child test is `[Fact(Explicit = true)]` with `Assert.SkipWhen`; parent runs it with `-explicit on` and skips when run inside the child |
| C6 | output file deleted in `finally` |
| C7 | 2-minute timeout on the child, kills the process tree |

Suite: dotnet test 155 total, 153 passed, 2 skipped; format clean; build clean. Files: `tests/DBAnonymizer.Tests/SqlServerFixtureTests.cs`. Mutation: not set up.

| Break | Result |
|---|---|
| N1 skip path no cleanup | caught |
| N2 predicate retries any SqlException | caught |
(The r2 breaks N3 / Q9 and C5 remain minor, unchanged.)
