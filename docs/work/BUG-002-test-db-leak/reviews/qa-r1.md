VERDICT: CHANGES_REQUESTED

# QA review: BUG-002 Integration tests leak LocalDB databases, round 1

**Reviewed:** diff vs base_commit + untracked files
**Reviewer:** Agnes (QA Reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| Q1 | major | `tests/DBAnonymizer.Tests/SqlServerFixture.cs:103-123`, `tests/DBAnonymizer.Tests/SqlServerFixtureTests.cs` | No test makes a drop fail, so the core of the fix goes unchecked. B2 removed per-database isolation (the first failure aborts the loop) and B5 put back the old unguarded, unisolated loop in `DisposeAsync`. Both SURVIVED, the second against the full suite. The regression test passes on the pre-fix behaviour, which the implementer also notes in WP1.md. This matters because it is error handling that serves AC1: a first-failure abort is the plan's suspected cause of the leak. | Add a test that makes one tracked database undroppable and asserts two things: the other tracked databases are still dropped, and `DisposeAsync` throws `AggregateException`. One way: create a database snapshot of the extra database through `ExecuteInAsync` on master, which makes DROP fail. Then drop the snapshot and the database in the test's `finally`. This test must fail under B2 and B5. |
| Q2 | major | `SqlServerFixture.cs:126-141` (`DropWithRetryAsync`) | The retry on 1205/5061/3702 is not exercised. B1 (`attempt < MaxDropAttempts` changed to `attempt < 1`) SURVIVED. This is error handling for AC1. | Add a test that makes the first attempt fail with a retryable error and then succeed, and asserts the database is gone. That needs a small seam, for example an internal overload that takes the execute delegate and the retry predicate. Alternatively, the PM records the retry as untested with the user's agreement. |
| Q3 | major | `SqlServerFixture.cs:50-62` | The cleanup after a failed `InitializeAsync` on the non-skip path is untested. B3 (drop call removed) SURVIVED. This is error handling for AC1. | Add a test where `CREATE` fails after the name is tracked on the non-skip path, and assert the tracked name is dropped and the original exception is rethrown. It can use the same seam as Q2. |
| Q4 | major | plan Tests row "AC1 / E1.2 manual Ctrl+C"; plan step 4 | No one ran the planned Ctrl+C check: test-report.md says "Not run", and WP1.md says the same. Step 4 (the `ProcessExit` handler) depends on that check: "Only if disposal is skipped". WP1.md skipped step 4 because step 1 (parallel runs) showed no failures, but step 1 does not cancel any run. So whether E1.2 holds, and whether step 4 is needed, is still unknown. | Run one `dotnet test` on LocalDB, press Ctrl+C mid-run, and check that run's own databases (`DB_ID`, files). An agent here cannot send an interactive Ctrl+C, so the PM can ask the user to do it. If databases remain, implement step 4. |
| Q5 | minor | `SqlServerFixture.cs:43-48` | On LocalDB, any `SqlException` from `CREATE` takes the skip path, which sets `_serverConnectionString = null`, so the tracked name is never dropped. A client-side command timeout (default 30 s) on a busy shared instance, while the server goes on to finish the CREATE, would leak that database and skip the tests. This conforms to step 3 ("non-skip path"), but it is a gap in AC1. | In the skip path, try a guarded drop of the tracked name before setting the connection string to null, or record why not. |
| Q6 | minor | `SqlServerFixture.cs:38` | `Pooling = false` cannot be observed by any test: B4 (`Pooling = true`) SURVIVED the full suite. Idle pooled master connections hold no lock on the test database, so this is close to an equivalent change. | None required beyond keeping the comment accurate. Otherwise drop the claim that a drop "waits on an idle pooled connection" if that cannot happen. |

## QA evidence
Assurance: standard. `quality` is not configured in `.devagents/config.json`, so there is no coverage, complexity or mutation tool to run.

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| Step 1 reproduce | WP1.md Deviations: 4 parallel runs, 12 databases dropped, 0 SQL errors; logging removed | done |
| Step 2 harden `DisposeAsync` | `SqlServerFixture.cs:38` (unpooled), `:67-74`, `:98-123` (isolation, aggregate), `:126-141` (guard, SINGLE_USER, retry) | done; no OFFLINE |
| Step 3 track early, clean up a failed init | `:84-92` (tracked before CREATE), `:50-62` (CG21 filter; the swallowed secondary failure is commented, per CG20) | done |
| Step 4 Ctrl+C / `ProcessExit` | not implemented; its condition was not checked | Q4 |
| Step 5 README | `README.md:333-341` | done |
| Tests: E1.2 / regression | `SqlServerFixtureTests.Dispose_drops_every_database_and_its_files_while_connections_are_open` | implemented as the row says (open connections, `DB_ID` NULL, `master_files` 0, files gone); does not fail on the old code (Q1) |
| Tests: AC1 / E1.1 | test-report.md: 156 before and after, own databases checked by the regression test | done |
| Tests: AC1 / E1.2 manual | none | missing (Q4) |
| Tests: AC2 | not run; the row says "if available" and Docker is absent. The regression test checks `sys.master_files` on any server, so CI covers it | acceptable |
| Tests: AC3 review | no code deletes pre-existing databases; README script present | done |
| Hunk: doc-comment wording `SqlServerFixture.cs:6-8` | step 2 | fine |
| File ownership | `SqlServerFixture.cs`, `SqlServerFixtureTests.cs` and `README.md` are WP1's; `docs/work/TRACKER.md` is the PM's record | fine |

### Coverage and CRAP
No coverage tool in this project: no `quality.coverage`, and no coverlet or MTP coverage extension in `tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj`.

### Mutation testing
Not run: no `quality.mutation` is set up (`mutate --status`: "no mutation run yet"). I broke the code by hand instead, at the S limit of 5.

### Breaks
File: `.work/BUG-002-test-db-leak/docs/work/BUG-002-test-db-leak/reviews/qa-r1-breaks.json`

| # | Break | File:line | Tests run | Result |
|---|---|---|---|---|
| B1 | Retry disabled | SqlServerFixture.cs:137 | SqlServerFixtureTests | **SURVIVED** |
| B2 | Isolation removed: the first failure aborts the loop | SqlServerFixture.cs:116 | SqlServerFixtureTests | **SURVIVED** |
| B3 | Failed init does not clean up | SqlServerFixture.cs:55 | SqlServerFixtureTests | **SURVIVED** |
| B4 | Server connection pooled again | SqlServerFixture.cs:38 | full suite | **SURVIVED** |
| B5 | Fix undone in `DisposeAsync` (old loop) | SqlServerFixture.cs:73 | full suite | **SURVIVED** |

The Tester's B1-B3 (SINGLE_USER removed, guard inverted, extra databases not tracked) were caught; I chose different breaks.

## Checked and fine
- The regression test calls the real fixture, with no mocks. It guards against passing vacuously (`Assert.NotEmpty(files)`), has no skip or focus, and disposes the fixture in `finally`.
- `QueryInAsync` maps DBNull to null, so `Assert.Null(rows[0][0])` is a real check.
- The SQL is guarded (`IF DB_ID ... IS NOT NULL`), so a second dispose does nothing.
- The README cleanup uses `QUOTENAME` and the escaped `[_]` pattern, says when to run it and which server it targets, and says the tests never run it themselves (AC3).
- No production code changed.

## Notes for the PM
- Q4 needs a person at the keyboard to press Ctrl+C. Q2 and Q3 need a small test seam in test code; the other option is that the user accepts the retry and init-cleanup paths as untested.
- Save this report as `reviews/qa-r1.md`. I wrote only `reviews/qa-r1-breaks.json`.

Restored: yes
