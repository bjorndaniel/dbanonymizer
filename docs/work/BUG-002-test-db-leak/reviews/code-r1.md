VERDICT: APPROVED

# Code review: BUG-002 Integration tests leak LocalDB databases, round 1

## Summary
The hardened cleanup is correct. Each database is tracked before `CREATE`. Each drop runs on its own, with a guard (`IF DB_ID(...) IS NOT NULL`), SINGLE_USER WITH ROLLBACK IMMEDIATE (never OFFLINE) and bounded retry on 1205/5061/3702. Failures are collected into one `AggregateException`. A failed `InitializeAsync` cleans up and rethrows the original error. The catches follow CG20 and CG21: the only swallowed error is a documented secondary failure. The regression test checks `DB_ID`, the `sys.master_files` rows and, on LocalDB, that the files are gone. No production code changed. Nothing deletes existing leftovers (AC3). I found no blocker or major findings.

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| C1 | minor | tests/DBAnonymizer.Tests/SqlServerFixtureTests.cs:14 | `fixture.CreateDatabaseAsync(...)` runs before the `try`. If it throws (for example, the collation is rejected or the server stalls), `finally` never disposes the fixture, so the main database leaks, plus the extra one, which is tracked before CREATE. That is the very leak this item fixes. | Move `CreateDatabaseAsync` and everything after `SkipIfUnavailable()` inside the `try`, so `finally` always disposes the fixture. |
| C2 | nit | README.md:335 | For the Docker target, the text says to use `-S localhost,1433 -U sa -P <password>` but does not say that `-E` must be removed. `-E` and `-U` together make sqlcmd fail. | Say "replace `-S ... -E` with `-S localhost,1433 -U sa -P <password>`". |
| C3 | nit | tests/DBAnonymizer.Tests/SqlServerFixture.cs:85 | The private overload `CreateDatabaseAsync(string name, string? collation)` sits next to the public `CreateDatabaseAsync(string collation)`, and their first parameters mean different things. A call such as `CreateDatabaseAsync("x", null)` reads ambiguously. | Optionally rename the private overload, for example to `CreateTrackedDatabaseAsync`. |

## Checked
- Correctness:
  - The skip path (unreachable LocalDB) sets `_serverConnectionString = null`, so `DisposeAsync` skips the drops. Correct.
  - The init-failure path drops, swallows only the `AggregateException` and rethrows. A later `DisposeAsync` is a no-op because of the guard.
  - Retries end at attempt 5 and the last error goes into the aggregate.
  - The SINGLE_USER slot can be taken between ALTER and DROP, which gives error 3702. The retry handles this, because ALTER with ROLLBACK IMMEDIATE runs again.
  - The `_databases` snapshot is taken under the lock.
- Fit: CG20, CG21, CG50, CG51 (`SkipIfUnavailable` right after the self-made fixture's init, token passed to `OpenAsync`), CG54 (test name), CG61 (comments explain why), CG62 (README updated). The test file's per-file `using` matches `SqlServerFixture.cs`.
- README SQL: `LIKE N'DBAnonymizerTests[_]%'` escapes the underscore. With no matches, `@sql` is empty and `sp_executesql` does nothing. The text says the script must run only while no tests are running, which server it targets, and that the tests never run it.

## Notes for the PM
- The implementer says the regression test probably also passes on the old fixture, because the leak was not reproduced (0 SQL errors in 4 parallel runs). So CG53 (a fix comes with a test that fails without it) is not fully met. This is declared in `implementation/WP1.md`, follows from step 1's result, and is a `should` rule, so I did not raise it as a finding. The Tester's breaks B1-B3 show that the test catches regressions of the new cleanup.
- E1.2 (Ctrl+C) and AC2 (Docker) were not run, as recorded in the test report. Skipping the ProcessExit handler follows step 4's condition.
- The brief held only template fields and the task; I found no instructions aimed at agents in the files.

Files reviewed:
- C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-002-test-db-leak\tests\DBAnonymizer.Tests\SqlServerFixture.cs
- C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-002-test-db-leak\tests\DBAnonymizer.Tests\SqlServerFixtureTests.cs
- C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-002-test-db-leak\README.md
