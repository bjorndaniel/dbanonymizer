VERDICT: APPROVED

# Security review: BUG-002 Integration tests leak LocalDB databases, round 1

**Reviewed:** diff vs base_commit + untracked files
**Reviewer:** Bruce (security-reviewer)

## Threat model
- Only test code (`tests/DBAnonymizer.Tests/SqlServerFixture.cs`, new `SqlServerFixtureTests.cs`) and README docs changed. No production code, dependencies or CI changed.
- No actor (AC1-AC5) is affected and no trust boundary (TB1-TB8) is crossed. The fixture talks only to a developer's LocalDB or the server in `DBANONYMIZER_TEST_SQL`, which the developer or CI controls (AC4).
- Data handled: GUID-named throwaway databases and the test server connection string. That string can hold the throwaway SA password, which the security model's open notes already cover.
- What matters here: SQL built by string interpolation in the fixture, how far the drop and cleanup reach (they must not destroy anything that is not a test database), and connection secrets leaking into exception messages.
- `docs/security-model.md` does not need an update.

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| S1 | nit | README.md:337 | [info] The README cleanup drops every database matching `DBAnonymizerTests[_]%` with `ROLLBACK IMMEDIATE`, on whatever server `-S` names. The text says it targets that server and should be run while no tests are running. It does not say it is meant for a dedicated test server. Passing the password with `-P` also puts it in shell history and the process list, though this is only the throwaway container password. | Optional: add "only on a server used just for these tests". |

## Checked and fine
- SQL interpolation in `CreateDatabaseAsync` and `DropWithRetryAsync` (`SqlServerFixture.cs` ~89, ~127): `name` is always a `DBAnonymizerTests_` prefix plus `Guid:N`, which is hex only. `collation` comes only from the hard-coded test literal `Latin1_General_CS_AS` (`AnonymizerServiceIntegrationTests.cs:282`, `SqlServerFixtureTests.cs:14`). This is the same pattern as before the change and takes no outside input.
- Test file SQL: the database names come from fixture GUIDs. Physical file names from `sys.master_files` are escaped with `''`.
- How far the drop reaches: only names the fixture recorded in `_databases` are dropped. The `IF DB_ID(...) IS NOT NULL` guard makes a repeated drop a no-op. Nothing is deleted by pattern from test code, which matches AC3 and Decision D2.
- Exceptions: the `InvalidOperationException` and `AggregateException` messages hold only database names and the inner `SqlException`. No connection string or password appears in them.
- `Pooling=false` applies only to the fixture's master connection. The code under test is unchanged.
- Failed initialization: the cleanup path rethrows the original error and does not swallow cancellation.
- Retry: limited to 5 attempts, with a delay that grows up to about 1 s per attempt. Only error numbers 1205, 5061 and 3702 are retried, so it cannot loop forever.
- Secrets: no new secrets in the code, the README or the item folder (plan, status, implementation notes, reviews, test report). The README SA password was already there and is documented as throwaway. No dependency, workflow or IaC changes, and no text in the change tries to instruct an AI agent.
