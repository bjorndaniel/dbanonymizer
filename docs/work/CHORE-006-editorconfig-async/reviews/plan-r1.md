VERDICT: CHANGES_REQUESTED

# Plan review: CHORE-006 Root editorconfig and Async method names, round 1

**Reviewed:** plan
**Reviewer:** Elizebeth (plan-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| P1 | major | Steps 5, 6, 8; Summary (EnforceCodeStyleInBuild bullet); AC4/E4.1/E4.3 | The rule as planned never fails `dotnet build`. I tested this in a scratch copy of the base commit (SDK 10.0.404), using the plan's root `.editorconfig`: naming rule `severity = error`, `required_modifiers = async`, the `[tests/**.cs]` override and `EnforceCodeStyleInBuild` in both csproj files. The build reported only 2 IDE0161 warnings and 0 IDE1006 errors, so the 11 unsuffixed methods passed. A naming rule's own `severity` only applies in the IDE; on the command line you also need `dotnet_diagnostic.IDE1006.severity = error`. That setting applies to every naming rule, though. With it, the existing `_` private-field rule (now `suggestion`) also becomes a build error on 15 `private const` / `private static readonly` PascalCase fields (`AnonymizerService.cs:26,28,36`, `ColumnInfo.cs:7,12`, `ConnectionGuard.cs:15,23,25,111`, `FakePersonGenerator.cs:22,23,181`, `ReplacePlan.cs:185`, ...). Fixing those would mean renames D2 forbids. Setting that rule to `silent` does not help; only `none` does, and that drops an existing setting (E1.1). | Add `dotnet_diagnostic.IDE1006.severity = error` to `[*.cs]`, and state in the plan how the `_` rule survives it. I verified one working option: add two rules, `private` fields with `required_modifiers = const` and `private` fields with `required_modifiers = static`, both `pascal_case`, at `suggestion`. With them the build shows exactly the 11 `Missing suffix` errors, nothing in `tests/` and nothing in `.razor` files. Declare the side effect in the Summary: instance private fields without `_` now fail the build. (The other option is the `_` rule at `none`, which drops its IDE suggestion; declare that instead if you choose it.) Fix the Summary's claim that `EnforceCodeStyleInBuild` alone makes the rule fire in the build. |
| P2 | major | Context found ("`docs/architecture.md` unaffected"); step 7 | Documented entries name the old setup and are not in step 7. `docs/architecture.md:16` A6 names `src/.editorconfig`. `docs/coding-guidelines.md:9` says the file "moves to the repository root ... in a later item". Line 10 says the naming style is "IDE only, `suggestion` level, never fails the build" with config `src/.editorconfig`. After this item, code style is enforced in the build (`EnforceCodeStyleInBuild`, IDE1006 at error, IDE0161 at warning) from a root `.editorconfig`. | Add `docs/architecture.md` (A6 and a Revisions line) to WP1 and step 7. Extend step 7 to the Tools table rows at `coding-guidelines.md:9-10`: the root `.editorconfig`, what now fails the build and what stays IDE-only. |
| P3 | minor | WP1 file list; step 1 | With `insert_final_newline = true`, `dotnet format --verify-no-changes` also flags `src/Data/MessageEventArgs.cs(6,2) FINALNEWLINE`, which is not in WP1's file list. It also flags final newlines in `MessageService.cs:9` and `Startup.cs:67` (tested). Step 1 also runs `dotnet format --verify-no-changes` without a path, which fails from the repository root because no project or solution is there. | Add `src/Data/MessageEventArgs.cs` to WP1. Use `dotnet format src/DBAnonymizer.sln --verify-no-changes` in step 1. |
| P4 | minor | Step 5 (Razor fallback); step 7 (CG5 text) | Tested: with IDE1006 at error, no `.razor` member is flagged (`Connect`, `Save`, `LoadSavedConfigs`, `UpdateUI`, `KeyPressed`, `SaveItems`, `Cancel`), so the fallback is not needed. It is also not just handlers that are skipped: the tool checks nothing in `.razor` files. | Drop the fallback or keep it as one line. In CG5, say the rule checks `async` methods in `src/**/*.cs`; `.razor` code and `tests/` are not checked. |

## Attacks the plan survived
- Grounding: every line number in Context found is correct (`Index.razor` 357/373/407/459/496, crefs 101/155, the helpers at 192/343/420/430/456/478). The call counts per file match (7/7/28).
- Name clash: `Index.razor`'s own `ShowExampleAsync`/`ExecuteReplace` handlers and the service's new names are on different types, so they do not clash.
- Hidden name-based calls: no `JSInvokable`, `nameof` or reflection on the renamed methods, so renaming does not change behaviour.
- Tests exemption: the `[tests/**.cs]` glob under the root file does exempt all test methods and `IndexPageTests.PageWithReplaceList` (verified with IDE1006 at error).
- Razor handlers: not flagged, because Razor output is generated code (verified).
- `EnforceCodeStyleInBuild` turns up no other diagnostics beyond IDE0161 (gone after step 2) and IDE1006, so CG80 (0 warnings) holds.
- `required_modifiers = async` with `applicable_kinds = method` catches public and private methods. Overrides (`OnAfterRenderAsync`) and lambdas (`Startup.cs:44`) are not affected.
- E4.1's non-async `public Task Foo()`: this gap is settled by D2.
- Classification (M, not security-sensitive, not UI-facing) matches what changes. The plan is 8.7 KB, within the M budget.

## Checked and fine
- Base `dotnet build src/DBAnonymizer.sln`: 0 warnings, 0 errors.
- `[*]` with indent and final newline adds no format diffs beyond the 3 FINALNEWLINE ones in P3.
- No `end_of_line` setting is right. The files are `i/lf w/crlf`, and dotnet format inserts the working-tree newline.
- The crefs at 101/155 are listed explicitly, which matters because `GenerateDocumentationFile` is off and the compiler would not report a stale cref.
- The CI workflow's build and test commands keep working unchanged.

The scratch copy I used for testing (`git archive` of base into my scratchpad) has been deleted. No repository files were changed.
