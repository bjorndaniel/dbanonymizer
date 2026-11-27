VERDICT: APPROVED

# QA review: BUG-002 Integration tests leak LocalDB databases, round 3

**Reviewed:** changes since round 2 (`changes BUG-002-test-db-leak --since 2`). In `SqlServerFixture.cs`, the code under test, the only change is that `IsRetryableDropError` is now `internal static` and has a summary comment. The rest of the change is in `SqlServerFixtureTests.cs`.
**Reviewer:** Agnes (QA Reviewer)

## Earlier findings
| ID | Status | Note |
|----|--------|------|
| Q7 | resolved | `Initialize_drops_the_tracked_database_when_LocalDB_cannot_be_used_and_skips` makes the server throw a real `SqlException` (`SELECT 1/0`). It catches N1. A narrower gap is left, see Q11 |
| Q8 | maintained (minor) | The predicate is now `internal static`. `The_retry_check_accepts_no_error_that_is_not_a_lock_error` tests only the negative case, so N2 (`=> false`) still SURVIVED. test-report.md says the positive case cannot be raised with a real `SqlException`. That is not true for 3702: open a non-pooled connection to a fixture database, then run a plain `DROP DATABASE [name]` (no SINGLE_USER) from a second connection. That throws a real 3702 ("currently in use"), and `IsRetryableDropError` must return true for it. Still minor, for the reason given in round 2 (D4 seam) |
| Q9 | maintained (minor) | The code did not change. N3 still SURVIVED. No change required, as in round 2 |
| Q10 | resolved | The child test is now `[Fact(Explicit = true)]` with `Assert.SkipWhen`. The parent passes `-explicit on` and skips when it runs inside the child. The parent's `File.Exists` assertion passed in the baseline runs, so the child really ran |

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| Q11 | minor | `tests/DBAnonymizer.Tests/SqlServerFixtureTests.cs:258-272` (code at `SqlServerFixture.cs:64-66`) | The new Q7 test's fake `execute` ignores the connection string on drops. Break N5 SURVIVED: it moves `_serverConnectionString = null;` before `await CleanUpAfterFailedInitAsync();`. In a real run the drop would then get a null connection string, and the resulting failure is swallowed by `CleanUpAfterFailedInitAsync`, so the skip-path cleanup would silently do nothing. The test still passes because the fake records the name anyway. This is error handling that serves AC1. I rate it minor, not major, because the test does what round 2's required change asked, and only a reorder of adjacent lines gets past it. | In the fake's drop branch, assert that the connection string is the real master string (for example `Assert.False(string.IsNullOrEmpty(connectionString))`), or run the guarded drop for real on it. The test must fail under N5. |

## QA evidence
Assurance: standard. `quality` is not set up in `.devagents/config.json` (`null`), so there is no coverage, complexity or mutation tool. Code that did not change since round 2 was traced in rounds 1 and 2, and broken there.

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| Step 2 / D4 seam: retry predicate callable from tests (Q8) | `SqlServerFixture.cs:188-189` | done (only the visibility and the comment changed) |
| Tests: Q7, skip-path cleanup (step 3) | `SqlServerFixtureTests.cs` `Initialize_drops_the_tracked_database_when_LocalDB_cannot_be_used_and_skips` | done; gap Q11 |
| Tests: Q8, real predicate | `The_retry_check_accepts_no_error_that_is_not_a_lock_error` | negative case only (Q8) |
| Tests: AC1 / E1.2 process exit (D3), with Q10, C6, C7 changes | `A_process_that_exits_without_disposing_the_fixture_drops_its_database`, `Child_creates_a_fixture_and_exits_without_disposing` | done |
| Other steps and Tests rows | unchanged since round 2 | covered in qa-r2 |
| File ownership | `SqlServerFixture.cs` and `SqlServerFixtureTests.cs` belong to WP1; `docs/work/TRACKER.md` belongs to the PM | fine |

### Coverage and CRAP
This project has no coverage tool (no `quality.coverage`, and no coverlet or MTP coverage extension).

### Mutation testing
Not run: `quality.mutation` is not set up. Instead I broke the code by hand: each round-2 survivor again (B4, N1, N2, N3), plus N5, which checks the new Q7 test.

### Breaks
File: `C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-002-test-db-leak\docs\work\BUG-002-test-db-leak\reviews\qa-r3-breaks.json`

| # | Break | File:line | Tests run | Result |
|---|---|---|---|---|
| B4 | r2 survivor: server connection pooled again | SqlServerFixture.cs:54 | full suite | **SURVIVED** (near-equivalent, as found in rounds 1 and 2) |
| N1 | r2 survivor (Q7): skip path does not drop the tracked name | SqlServerFixture.cs:64 | SqlServerFixtureTests | caught (`Initialize_drops_the_tracked_database_when_LocalDB_cannot_be_used_and_skips`) |
| N2 | r2 survivor (Q8): real retry predicate returns false | SqlServerFixture.cs:189 | SqlServerFixtureTests | **SURVIVED** (Q8) |
| N3 | r2 survivor (Q9): `DisposeAsync` keeps the exit handler | SqlServerFixture.cs:81 | SqlServerFixtureTests | **SURVIVED** (Q9) |
| N5 | skip path nulls the server connection before its cleanup | SqlServerFixture.cs:64 | SqlServerFixtureTests | **SURVIVED** (Q11) |

## Checked and fine
- The new tests call the real fixture and the real `IsRetryableDropError`, and assert outcomes: the `SkipReason`, the dropped names, and the error number 8134. None is skipped by attribute or focused, and none swallows an exception. The parent test's `catch (OperationCanceledException)` kills the child process tree and rethrows (C7).
- The output file is now deleted in `finally`, and its path is declared before the `try` (C6). `File.Delete` on a missing file does not throw.
- The Q7 test checks first that LocalDB is available, using a real fixture that it disposes, and it skips when `DBANONYMIZER_TEST_SQL` is set or the OS is not Windows. It creates no real database through the fake.
- AC3 is unchanged: no code deletes databases that existed before the run.

## Notes for the PM
- None of the findings blocks. Q8, Q9 and Q11 are minor. Q8 and Q11 can each be closed with a small test change; the details are in the tables above.
- Code review C5 is outside QA scope and stays open as a minor finding, as the log records.
- The brief held only its template fields and the task.
- The only file I wrote is `reviews/qa-r3-breaks.json`. Save this report as `reviews/qa-r3.md`.

Restored: yes
