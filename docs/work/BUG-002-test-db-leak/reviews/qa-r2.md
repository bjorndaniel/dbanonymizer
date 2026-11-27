VERDICT: CHANGES_REQUESTED

# QA review: BUG-002 Integration tests leak LocalDB databases, round 2

**Reviewed:** changes since round 1 (`changes BUG-002-test-db-leak --since 1`). The production code changed: `SqlServerFixture.cs` is the code under test.
**Reviewer:** Agnes (QA Reviewer)

## Earlier findings
| ID | Status | Note |
|----|--------|------|
| Q1 | resolved | `Dispose_drops_the_other_databases_and_throws_when_one_drop_fails` catches B2 and B5 |
| Q2 | resolved | `Dispose_retries_a_drop_that_fails_with_a_retryable_error_and_then_succeeds` catches B1. The real predicate is still untested, see Q8 |
| Q3 | resolved | `Initialize_drops_the_tracked_database_and_rethrows_the_original_error_when_create_fails` catches B3 |
| Q4 | decided | D3: step 4 is implemented and checked by `A_process_that_exits_without_disposing_the_fixture_drops_its_database` (the Tester's B4 was caught) |
| Q5 | resolved | The skip path now drops the tracked name (`SqlServerFixture.cs:64`). No test covers this fix, see Q7 |
| Q6 | resolved | The comment was corrected. B4 (pooling) still survives, but as round 1 found, it is close to equivalent |

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| Q7 | major | `tests/DBAnonymizer.Tests/SqlServerFixture.cs:64` | The Q5 fix, cleanup on the LocalDB skip path, is untested. Break N1 removed `await CleanUpAfterFailedInitAsync();` from the `SqlException` catch and SURVIVED `SqlServerFixtureTests`. This matters: it is error handling that serves AC1. The Tester calls this "untestable (no SqlException ctor)", but a real `SqlException` is easy to produce. | Add a test that is skipped when `DBANONYMIZER_TEST_SQL` is set or LocalDB is unavailable. Build `new SqlServerFixture(execute, _ => false)`, where `execute` on `CREATE DATABASE` records the name and then runs failing SQL on a real connection to the passed master string, for example `SELECT 1/0` or `RAISERROR('x',16,1)`, so a genuine `SqlException` is thrown. On a drop, `execute` records the name. Assert that `SkipReason` is not null and that the tracked name was dropped. The test must fail under N1. |
| Q8 | minor | `SqlServerFixture.cs:188` (`IsRetryableDropError`) | The real retry predicate is never run: every retry test passes a fake predicate. Break N2 (`=> false`, so nothing is ever retried) SURVIVED. Under D4 the user chose a seam that replaces the retry check, so I rate this minor rather than major. | Optional: make the predicate `internal static` and test the negative case with a real `SqlException` (e.g. 8134 from `SELECT 1/0`). Otherwise the PM records the one-line 1205/5061/3702 check as untested. |
| Q9 | minor | `SqlServerFixture.cs:81` | Break N3 (`DisposeAsync` no longer unregisters the `ProcessExit` handler) SURVIVED. The effect is limited: disposed fixtures stay alive and re-run a guarded, no-op drop at exit, opening an unpooled connection for each database. It does not affect AC data. | None required. Optional: a test through the seam that a disposed fixture makes no `execute` call when the exit handler runs. That needs an internal way to invoke `OnProcessExit`. |
| Q10 | minor | `tests/DBAnonymizer.Tests/SqlServerFixtureTests.cs:235` | `Child_creates_a_fixture_and_exits_without_disposing` is a `[Fact]` that returns early, with no assertion, in every normal run, so it reports a vacuous pass. Also, nothing stops the parent test (`:194`) from running inside the child. If the `-method` filter were ever ignored, each child would start another child without end. | Use `Assert.SkipWhen(string.IsNullOrEmpty(outputFile), ...)` so normal runs report the child as skipped. In the parent test, skip when `DBANONYMIZER_FIXTURE_CHILD_OUTPUT` is set. |

## QA evidence
Assurance: standard. `quality` is not set up in `.devagents/config.json`, so there is no coverage, complexity or mutation tool. Unchanged code was traced and broken in round 1.

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| Step 2 (retry, now through the seam) | `SqlServerFixture.cs:139-154`, predicate `:188` | done |
| Step 3 / Q5, cleanup on failed init on both paths | `:60-74`, `CleanUpAfterFailedInitAsync` `:158-169` | done. The skip-path cleanup goes beyond step 3's "non-skip path" and is recorded in WP1.md r2 |
| Step 4, `ProcessExit` handler (D3) | registered `:55`, unregistered `:81` and `:160`, handler `:172-186` | done, as the plan describes (synchronous best-effort drop, unregistered in `DisposeAsync`) |
| Test seam (D4) | `:22-33` | done; the default path is unchanged |
| Step 5 README (S1, C2) | `README.md:335` | done |
| Tests: E1.2 / regression | `Dispose_drops_every_database_and_its_files_while_connections_are_open`; setup moved inside `try` (C1) | done |
| Tests: AC1 / E1.2 (Ctrl+C, replaced by D3) | `A_process_that_exits_without_disposing_the_fixture_drops_its_database` | done for a normal exit; a hard kill leaks by design (README) |
| Tests: AC2 | not run (no Docker), as in round 1 | acceptable |
| File ownership | `SqlServerFixture.cs`, `SqlServerFixtureTests.cs` and `README.md` are WP1's; `docs/work/TRACKER.md` is the PM's | fine |

### Coverage and CRAP
This project has no coverage tool: there is no `quality.coverage` and no coverlet or MTP coverage extension in the test project.

### Mutation testing
Not run: `quality.mutation` is not set up. I broke the code by hand instead: the 5 round-1 survivors again, plus one break for each changed function with logic.

### Breaks
File: `C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-002-test-db-leak\docs\work\BUG-002-test-db-leak\reviews\qa-r2-breaks.json`

| # | Break | File:line | Tests run | Result |
|---|---|---|---|---|
| B1 | r1 survivor: retry disabled | SqlServerFixture.cs:150 | SqlServerFixtureTests | caught (`Dispose_retries_...`) |
| B2 | r1 survivor: isolation removed | SqlServerFixture.cs:129 | SqlServerFixtureTests | caught (`Dispose_drops_the_other_...`) |
| B3 | r1 survivor: failed init does not clean up | SqlServerFixture.cs:72 | SqlServerFixtureTests | caught (`Initialize_drops_the_tracked_...`) |
| B4 | r1 survivor: server connection pooled | SqlServerFixture.cs:54 | full suite | **SURVIVED** (near-equivalent, Q6) |
| B5 | r1 survivor: old `DisposeAsync` loop | SqlServerFixture.cs:86 | full suite | caught (`Dispose_drops_the_other_...`) |
| N1 | skip path does not drop the tracked name | SqlServerFixture.cs:64 | SqlServerFixtureTests | **SURVIVED** (Q7) |
| N2 | real retry predicate returns false | SqlServerFixture.cs:188 | SqlServerFixtureTests | **SURVIVED** (Q8) |
| N3 | `DisposeAsync` keeps the exit handler | SqlServerFixture.cs:81 | SqlServerFixtureTests | **SURVIVED** (Q9) |

## Checked and fine
- The new tests call the real fixture through the internal constructor and replace only the SQL execute step, never the unit under test. They assert outcomes: which names were dropped, how many attempts, the `AggregateException` contents, `Assert.Same` on the rethrown original. None is skipped or focused, and none swallows an exception.
- The fakes create no real databases. `SkipWithoutServerConfiguration` explains why they still need a server configuration.
- On every path that stops it, the handler is unregistered before any exception can come out (`DisposeAsync`, failed init).
- No code deletes databases that existed before the run (AC3).

## Notes for the PM
- Q7 is the only blocking finding, and the test is small. A real `SqlException` comes from a one-line failing query, so the "no SqlException ctor" limit in test-report.md does not apply.
- I wrote only `reviews/qa-r2-breaks.json`. Save this report as `reviews/qa-r2.md`.

Restored: yes
