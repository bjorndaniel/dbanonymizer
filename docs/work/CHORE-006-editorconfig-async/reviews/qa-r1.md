VERDICT: CHANGES_REQUESTED

# QA review: CHORE-006 Root editorconfig and Async method names, round 1

**Reviewed:** diff vs base_commit 64ab358 + untracked files
**Reviewer:** Agnes (qa-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| Q1 | major | `src/Data/AnonymizerService.cs:233` (changed line, `AnonymizeTableAsync(..., totalRows, ...)`) | Break B2 changed `totalRows` to `0`, so the per-run row limit ignores rows from earlier tables. The full suite still passed. The only row-limit test (`AnonymizerServiceIntegrationTests.cs:380-395`) uses one table. This line is the `MaxRowsPerRun` check inside the transaction, a T16 control in `docs/security-model.md`, so it matters. The gap existed before this item, but AC3/E3.1 rely on the existing suite to show "behaviour unchanged", and it cannot see a change on this line. | Add an integration test that runs two tables whose combined row count is over `MaxRowsPerRun` while each table alone is under it. It should assert that `ExecuteReplaceAsync` returns false and both tables keep their original data. |
| Q2 | minor | `src/Pages/Index.razor:425` (changed line, `Service.ShowExampleAsync(...)`) | Break B5 swapped the `SelectedColumn` and `SelectedTable` arguments, and no test failed. No `IndexPageTests` test checks the example shown for a selected column. This code only presents a sample value (before/after), so it does not matter in the sense of the assurance table. | Add a bUnit test that selects a table and a column, triggers the example, and asserts that `BeforeAnonymize` shows that column's value. |

## QA evidence
Assurance: standard. No `quality` section in `.devagents/config.json`, so there is no mutation framework or coverage tool. Breaks were done by hand at the M limit (10).

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| Step 1 root editorconfig | `.editorconfig:1-6` (root, `[*]`), `:8` file_scoped; `src/.editorconfig` removed (git rename); final newlines in `MessageEventArgs.cs:6`, `MessageService.cs:9`, `Startup.cs:67` | done; all old settings kept (`[*.{cs}]` became `[*.cs]`) |
| Step 2 file-scoped namespaces | `src/Program.cs:1`, `src/Data/AnonymizerService.cs:1` (`git diff -w`: only the namespace lines and the closing brace) | done |
| Step 3 format diffs | `MessageService.cs:7`, `Startup.cs:2` | done |
| Step 4 renames | `AnonymizerService.cs:63,104,158,192,271,292,343,420,430,456,478` and crefs `:101,155`; `Index.razor:375,391,425,477,514`; 28 test call sites | done; grep finds no old names in src/tests/README apart from the `Index.razor:33,464` handler and `SqlCommand.ExecuteNonQuery` (both correct) |
| Step 5 naming rule | `.editorconfig:47-61` (IDE1006 error, async_methods rule), `:20-36` const/static PascalCase, `:63-64` tests override | done |
| Step 6 EnforceCodeStyleInBuild | `src/DBAnonymizer.csproj:6`, `tests/.../DBAnonymizer.Tests.csproj:6` | done |
| Step 7 docs | `docs/coding-guidelines.md` Tools rows 9-10, CG5, CG81, open-questions note; `docs/architecture.md` A6 + Decisions | done |
| Step 8 verify | rerun by me in scratch: format, sln build, Release csproj build, breaks B8-B10 | done |
| Test AC1, E1.1, E1.2 | `dotnet format src/DBAnonymizer.sln --verify-no-changes` → exit 0 (scratch) | pass |
| Test AC2, E2.1 | same command | pass |
| Test AC3, E3.1 | `dotnet test --project tests/DBAnonymizer.Tests`: baseline passed in the breaks run. 2 of 7 behaviour breaks on changed lines survived (Q1, Q2) | pass, gaps Q1/Q2 |
| Test E3.2 | `Index.razor` diff touches only the 5 service calls; `Connect`/`Save`/`ExecuteReplace()` handlers unchanged | pass |
| Test AC4, E4.1 | B8: `internal async ValueTask Ping()` in `MessageService.cs` → build exit 1 | pass |
| Test E4.2 | B10: when the `[tests/**.cs]` override no longer matches, the sln build fails, so the override is needed and works; with it, the sln builds with 0 warnings and 0 errors | pass |
| Test E4.3 | B9: `private async Task Probe()` in `AnonymizerService.cs` → build exit 1; no old helper names left | pass |
| Test AC5 | docs diff read | pass |

Work packages: every changed file is owned by WP1, except `docs/work/TRACKER.md`, which belongs to the PM. No unplanned hunks in production code.

Tests (2a): the test diff only renames calls (28 lines, `git diff -w`). No new tests. No `.skip`/`.only`. The two `Assert.Skip` calls are existing environment guards.

### Coverage and CRAP
No coverage tool in this project: no coverlet or Microsoft CodeCoverage package, and no `quality.coverage`.

### Mutation testing
Not run: `quality.mutation` is not set up. `mutate --status`: no mutation run yet.

### Breaks
| # | Break | File:line | Tests run | Result |
|---|---|---|---|---|
| B1 | AC3 ExecuteReplaceAsync: ignore allowSkipped (pass true to ExecuteCoreAsync) | src/Data/AnonymizerService.cs:179 | `dotnet test --project tests/DBAnonymizer.Tests` | caught: AnonymizerServiceIntegrationTests.Skipped_entries_stop_the_run_unless_allo… |
| B2 | AC3 ExecuteCoreAsync: row limit ignores rows of earlier tables (totalRows -> 0) | src/Data/AnonymizerService.cs:233 | same | **SURVIVED** (Q1) |
| B3 | AC3 Index.razor Connect: empty connection string | src/Pages/Index.razor:375 | same | caught: IndexPageTests.Buttons_are_disabled_while_a_run_is_in_progress |
| B4 | AC3 Index.razor: GetColumnsAsync with empty connection string | src/Pages/Index.razor:391 | same | caught: IndexPageTests.Buttons_are_disabled_while_a_run_is_in_progress |
| B5 | AC3 Index.razor: ShowExampleAsync column/table swapped | src/Pages/Index.razor:425 | same | **SURVIVED** (Q2) |
| B6 | AC3 Index.razor: PreviewReplaceAsync on an empty list | src/Pages/Index.razor:477 | same | caught: IndexPageTests.Buttons_are_disabled_while_a_run_is_in_progress |
| B7 | AC3 Index.razor: ExecuteReplaceAsync allowSkipped false | src/Pages/Index.razor:514 | same | caught: IndexPageTests.Confirmed_run_anonymizes_and_keeps_skipped_entri… |
| B8 | AC4 E4.1: internal async ValueTask without suffix must fail the build | src/Data/MessageService.cs:7 | `dotnet build src/DBAnonymizer.csproj` | caught (exit 1) |
| B9 | AC4 E4.3: private async Task without suffix must fail the build | src/Data/AnonymizerService.cs:61 | `dotnet build src/DBAnonymizer.csproj` | caught (exit 1) |
| B10 | E4.2: tests override disabled, so async test methods must fail the build | .editorconfig:63 | `dotnet build src/DBAnonymizer.sln` | caught (exit 1) |

Breaks file: `C:\Projects\bjorndaniel\dbanonymizer\.work\CHORE-006-editorconfig-async\docs\work\CHORE-006-editorconfig-async\reviews\qa-r1-breaks.json`

## Checked and fine
- Format verify exits 0; sln and `dotnet build ./src/DBAnonymizer.csproj --configuration Release` give 0 warnings and 0 errors (scratch copy).
- The rule fires for `internal`/`private` and for `ValueTask`/`Task` methods; IDE1006 at `error` breaks the build.
- The tests exemption is both needed and effective (B10).
- `AnonymizerService.cs` and `Program.cs` differ from base only in whitespace, apart from the renames (`git diff -w`).
- The const/static PascalCase rules keep the existing fields compiling with no renames.

## Notes for the PM
- `docs/work/TRACKER.md` lists CHORE-006 as size `S`; the plan and `status.md` say `M`.
- Q1 and Q2 need test-only changes (Tester); no production change is required.

Restored: yes
