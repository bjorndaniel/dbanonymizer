VERDICT: APPROVED

# Security review: BUG-002 Integration tests leak LocalDB databases, round 3

**Reviewed:** changes since round 1 (`node .devagents/devagents.mjs changes BUG-002-test-db-leak --since 1`), plus the fixture helpers they call into
**Reviewer:** Bruce (security-reviewer)

## Threat model
- Only test code (`tests/DBAnonymizer.Tests/SqlServerFixture.cs`, `tests/DBAnonymizer.Tests/SqlServerFixtureTests.cs`), README and TRACKER changed since round 1. No production code, dependencies, CI or IaC changed.
- No actor (AC1-AC5) is affected and no trust boundary (TB1-TB8) is crossed. The fixture talks only to the developer's or CI's own test server (LocalDB or `DBANONYMIZER_TEST_SQL`).
- New surface: an internal test seam (the execute delegate and the retry check), a `ProcessExit` handler that drops the tracked databases, and a test that starts the test executable again as a child process and reads a temp file the child writes.
- What matters here: how far the cleanup reaches, SQL built by string interpolation, child-process arguments and environment, and secrets in error output.
- `docs/security-model.md` does not need an update.

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| S1 | nit | README.md:335 | [info] Round 1 S1 is resolved. The README now says the script drops every matching database and must be used only on a server kept for these tests. | None. |
| S2 | nit | tests/DBAnonymizer.Tests/SqlServerFixtureTests.cs:220 | [info] `childName` is read from the temp file and put into `SELECT DB_ID(N'{childName}')` after checking only the `DBAnonymizerTests_` prefix. To inject SQL, someone would need write access to the user's temp folder and would have to win a race against a random GUID file name, and the result would only reach the developer's own test server. No realistic path. | Optional: check the value against `^DBAnonymizerTests_[0-9a-f]{32}$` before using it. |

## Checked and fine
- **Test seam:** the delegate constructor is `internal`, and the public constructor passes the real `ExecuteAsync` and `IsRetryableDropError`, so production-style use behaves as before. The SQL the seam receives is still built only from GUID names and the hard-coded collation literal.
- **Retry:** the filter now takes any `Exception` but still goes through `_isRetryable`. By default that is `SqlException` with number 1205, 5061 or 3702. The limit of `MaxDropAttempts` and the exclusion of `OperationCanceledException` are kept, so the retry cannot loop forever.
- **ProcessExit handler:** drops only the names in `_databases`, never anything matched by pattern. It is unsubscribed in `DisposeAsync` and on failed init. On error it writes only `ex.Message` to stderr. That text comes from the `AggregateException`, which holds database names and SQL error text, not the connection string or password.
- **Child process:** `UseShellExecute = false`, the arguments go through `ArgumentList` and are built from compile-time names, and the executable is `Environment.ProcessPath`. The only added environment variable is a temp file path with a GUID name. The child inherits `DBANONYMIZER_TEST_SQL`, which is intended. A 2-minute timeout kills the whole process tree. The temp file is deleted in `finally`.
- **Skip-path test:** its real `SqlException` comes from `SELECT 1/0`, which is harmless.
- **Secrets:** none in the changed code, the README or the item folder. The only password mentions are the `<password>` placeholder and review text.
- No dependency or workflow changes, and no text in the change tries to instruct an AI agent.

## Notes for the PM
- The brief held only its template fields and the task. I ignored nothing.
- I did not re-review the round 2 changes as a separate step. My last review was round 1, so this review covers everything that changed since then.
