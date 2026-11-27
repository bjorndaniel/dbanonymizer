# Plan: CHORE-006 Root editorconfig and Async method names

| | |
|---|---|
| **ID** | CHORE-006 |
| **Type** | CHORE |
| **Status** | implemented 2026-11-27 |
| **Size** | M — mechanical but wide: 11 renames (5 public over ~35 call sites, 6 private inside one file), one file re-indented, build config |
| **Security-sensitive** | no — no input, access, data or dependency change; CI untouched |
| **UI-facing** | no — only C# identifiers change; Razor markup, text and handler names stay |
| **Opened** | 2026-11-27 |
| **Plan round** | 2 |

## Summary
Move `src/.editorconfig` to the repo root (`root = true`, `[*]` 4-space/final newline, file-scoped namespaces), keep its settings, convert `Program.cs` and `AnonymizerService.cs` to file-scoped namespaces, fix the 2 format diffs, rename the 5 public and 6 private `AnonymizerService` methods with `Async` (D2), and add an Async naming rule at `error` (D1).
- Rule scope (D2): every method with the `async` modifier, any accessibility, in `src/**/*.cs`. `tests/**` is exempt (test names are sentences, CG54). `.razor` code is generated code and not checked, so Razor handlers keep their names (CG5).
- As D2 accepted, the rule matches the `async` modifier, not the return type: a non-async `Task Foo()` is not caught. CG5 is amended to say so.
- Build enforcement needs both `EnforceCodeStyleInBuild` in the csproj files and `dotnet_diagnostic.IDE1006.severity = error`; the latter raises every naming rule to `error`. Side effect: the existing `_camelCase` rule now fails the build for a private instance field without `_` (none exist today); two new rules keep `private const` and `private static` fields PascalCase as they are, so no field is renamed.
- Index.razor's own `ExecuteReplace()` handler keeps its name (CG5); only its service calls change.
- One work package. Security: none. UX: none.

## Context found
- `src/.editorconfig`: only `[*.{cs}]` with the `_` private-field style, expression-bodied suggestions and a dangling `end_in_async` style with no rule. Tests have no editorconfig.
- `docs/coding-guidelines.md`: Tools rows at lines 9-10 (config path, "IDE only, never fails the build"), CG5, CG81 and line 102 (follow-up note) are the text to update. `docs/architecture.md` A6 names `src/.editorconfig`.
- Naming severity on the command line comes from `dotnet_diagnostic.IDE1006.severity`, not the rule's own `severity` (verified by the reviewer on SDK 10.0.404, plan-r1 P1). 15 PascalCase `private const`/`private static readonly` fields (e.g. `AnonymizerService.cs:26`, `ConnectionGuard.cs:15`) would then break the `_` rule.
- `[*]` `insert_final_newline` adds FINALNEWLINE diffs in `MessageEventArgs.cs:6`, `MessageService.cs:9`, `Startup.cs:67`.
- `dotnet format src/DBAnonymizer.sln --verify-no-changes` now fails only on `MessageService.cs:7` and `Startup.cs:2` (verified); the sln includes the tests project.
- Block namespaces exist only in `Program.cs` and `AnonymizerService.cs`.
- Callers of the 5 methods: `src/Pages/Index.razor` (357, 373, 407, 459, 496), `cref`s in `AnonymizerService.cs` (101, 155), ~35 sites in `tests/DBAnonymizer.Tests/AnonymizerServiceIntegrationTests.cs`. `Index.razor` already has its own `ShowExampleAsync()` handler: no clash.
- The 6 private helpers (`ExecuteCore` 192, `AnonymizeTable` 343, `LoadPlan` 420, `GetTableSchema` 430, `GetColumnInfos` 456, `ExecuteNonQuery` 478) are all `async` and called only inside `AnonymizerService.cs`. `kill.ExecuteNonQuery()` in the tests (line 473) is `SqlCommand`'s own method: not ours, untouched.
- Every other `async` method in `src/**/*.cs` already ends in `Async`; the remaining unsuffixed ones are Razor handlers (`Index.razor`, `SaveModal.razor`, `ItemsToKeepModal.razor`).
- Guidelines applying: CG5, CG81, `.editorconfig`.

## Work packages
| WP | Scope | Size | Files (exclusive) | Depends on |
|----|-------|------|-------------------|------------|
| WP1 | Root editorconfig, format fixes, renames, rule, docs | M | `.editorconfig` (new), `src/.editorconfig` (delete), `src/DBAnonymizer.csproj`, `tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj`, `src/Program.cs`, `src/Data/AnonymizerService.cs`, `src/Data/MessageService.cs`, `src/Data/MessageEventArgs.cs`, `src/Startup.cs`, `src/Pages/Index.razor`, `tests/DBAnonymizer.Tests/AnonymizerServiceIntegrationTests.cs`, `docs/coding-guidelines.md`, `docs/architecture.md` | — |

## Steps
### WP1
1. **Root editorconfig** — `git mv src/.editorconfig .editorconfig`. Add `root = true`; `[*]` with `indent_style = space`, `indent_size = 4`, `insert_final_newline = true`; `[*.cs]` (was `[*.{cs}]`) with the existing settings plus `csharp_style_namespace_declarations = file_scoped:warning`. No `end_of_line`/`charset` (would churn files). Run `dotnet format src/DBAnonymizer.sln --verify-no-changes` and add the missing final newlines (`MessageEventArgs.cs`, `MessageService.cs`, `Startup.cs`).
2. **File-scoped namespaces** — `src/Program.cs`, `src/Data/AnonymizerService.cs`: `namespace DBAnonymizer;` and de-indent the body (whitespace only).
3. **Format diffs** — `src/Data/MessageService.cs:7`, `src/Startup.cs:2`: apply what `dotnet format` reports (line break after `=>`; blank line after the namespace).
4. **Renames** — in `AnonymizerService.cs`: `ConnectToDatabaseAsync`, `PreviewReplaceAsync`, `ExecuteReplaceAsync`, `GetColumnsAsync`, `ShowExampleAsync`, plus the `<see cref>`s; and the private helpers `ExecuteCoreAsync`, `AnonymizeTableAsync`, `LoadPlanAsync`, `GetTableSchemaAsync`, `GetColumnInfosAsync`, `ExecuteNonQueryAsync` with their in-file calls (D2). Update `Index.razor` service calls (not the `ExecuteReplace()` handler at 33/446, nor `Connect`/`Save`) and every test call. Let the compiler find misses; also search `README.md`.
5. **Naming rule** — in `.editorconfig` replace the unused `end_in_async` stub with: symbols `async_methods` (kinds `method`, accessibilities `*`, `required_modifiers = async`), style `end_in_async` (`required_suffix = Async`, `capitalization = pascal_case`), rule severity `error`; plus `dotnet_diagnostic.IDE1006.severity = error` in `[*.cs]`. Keep the `_` rule unchanged and add two rules at `suggestion`, style `pascal_case`: private fields with `required_modifiers = const`, and private fields with `required_modifiers = static`. Add `[tests/**.cs]` setting the Async rule's severity to `none` (E4.2). Razor handlers are not flagged (generated code); no exemption needed.
6. **Enforce in build** — add `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>` to both csproj files. Other diagnostics it surfaces stay at their severity (no `TreatWarningsAsErrors`); do not fix them.
7. **Docs** — `docs/coding-guidelines.md`: Tools rows 9-10 name the root `.editorconfig`; what fails the build (naming rules via IDE1006 at `error`, so the Async suffix and `_camelCase` private instance fields) and what stays IDE-only (expression-bodied, GlobalUsingsAnalyzer; IDE0161 file-scoped at `warning`). CG5 says renames and enforcement are done (`async` methods in `src/**/*.cs`, at `error`; `.razor` code and `tests/` not checked; non-async `Task`-returning methods are not checked by the tool but still follow the rule). CG81 drops the "2 existing diffs allowed" sentence; line 102 note marked done. `docs/architecture.md`: A6 names the root `.editorconfig` and code style enforced in the build; a **Decisions** line for CHORE-006. Keep IDs.
8. **Verify** — `dotnet build`, `dotnet format src/DBAnonymizer.sln --verify-no-changes` exits 0, full test suite, and scratch `public async Task Foo()` and `private async Task Bar()` in `src/Data` each fail `dotnet build` with IDE1006 (revert them); the build shows no other IDE1006 error. Also run the CI command `dotnet build ./src/DBAnonymizer.csproj --configuration Release`.

## Tests
No new test logic; existing tests are the regression for "behaviour unchanged".
| AC | Test | Type | WP |
|----|------|------|----|
| AC1, E1.1, E1.2 | `src/.editorconfig` gone; `dotnet format --verify-no-changes` (file-scoped is `warning`) | command | WP1 |
| AC2, E2.1 | `dotnet format src/DBAnonymizer.sln --verify-no-changes` exits 0 | command | WP1 |
| AC3, E3.1 | `dotnet test --project tests/DBAnonymizer.Tests`: same results as base (needs LocalDB or `DBANONYMIZER_TEST_SQL`; `IndexPageTests` covers the Razor callers) | existing | WP1 |
| E3.2 | `Connect`/`Save` handlers unchanged in the diff | review | WP1 |
| AC4, E4.1 | scratch `public async Task Foo()` in `src/Data` fails `dotnet build` (the non-async form passes, as D2 accepts) | manual | WP1 |
| E4.2 | build and tests compile with test methods and Razor handlers untouched | build | WP1 |
| E4.3 | the 6 helpers end in `Async` (`grep` finds none of the old names in `AnonymizerService.cs`); scratch `private async Task Bar()` in `src/Data` fails `dotnet build` | review + manual | WP1 |
| AC5 | diff of `docs/coding-guidelines.md` | review | WP1 |

## Security considerations
None: identifier renames and style config only. No trust boundary (TB1-TB8), actor or threat (T1-T20) of `docs/security-model.md` is touched; no new dependency; no secrets. The CI workflow is unchanged, but its `dotnet build` now enforces the rule.

## UX considerations
None: not UI-facing.

## Risks and rollback
- Naming rules match only the `async` modifier, so non-async `Task`-returning methods escape (accepted in D2).
- IDE1006 at `error` makes every naming rule a build error; a later rule added at `suggestion` will also break the build. Documented in step 7.
- `EnforceCodeStyleInBuild` can surface other IDE diagnostics in CI; only `error`-level ones break the build. Verify the CI command `dotnet build ./src/DBAnonymizer.csproj --configuration Release` passes.
- Re-indenting `AnonymizerService.cs` is a large whitespace diff; review with `-w`.
- Rollback: revert the commit; no data or runtime state.

## Out of scope
Renaming Razor handlers or test methods; analyzers that check return types; `end_of_line`/charset rules; other style fixes.

## Revisions
- r1 (D2): rule covers all accessibilities; the 6 private helpers are renamed (Summary, Context found, steps 4, 5, 7, 8, Tests E4.3, Risks, Out of scope).
- r2 P1: IDE1006 at `error` plus const/static PascalCase rules; side effect declared (Summary, Context found, step 5, step 8, Risks).
- r2 P2: `docs/architecture.md` A6 and the Tools rows 9-10 added (WP1 files, step 7).
- r2 P3: `MessageEventArgs.cs` added; step 1 uses the sln path.
- r2 P4: Razor fallback dropped; CG5 wording says `.razor` is not checked (Summary, step 5, step 7).
