VERDICT: APPROVED

# Code review: CHORE-006 Root editorconfig and Async method names, round 1

**Reviewed:** diff vs base_commit 64ab358 + untracked files
**Reviewer:** Gordon (code-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| C1 | nit | .editorconfig:3-6 | The user asked for `[*]` with `indent_size = 4` (AC1). It also applies to files that use 2-space indents today: `.github/workflows/main_anonymizer.yml` and both csproj files. Editors will now indent new lines in those files with 4 spaces, which gives mixed indentation (in YAML too). | Optional, in a later item: add a `[*.{csproj,props,targets,yml,yaml,json}]` section with `indent_size = 2`. |
| C2 | nit | docs/coding-guidelines.md:29 (CG5) | CG5 is still marked `should`, but its `async` part now fails the build at `error` (D1). | Optional: say in CG5 that its `async` part is effectively `must`, or leave it as is. |

## Checked and fine
- With whitespace ignored (`-w`), `AnonymizerService.cs` and `Program.cs` only change the namespace to file-scoped and rename the methods. `MessageService.cs`, `MessageEventArgs.cs` and `Startup.cs` only get the format fixes (trailing space after `=>`, final newlines, blank line after the namespace).
- All 11 methods are renamed, along with both `<see cref>`s and every caller in `Index.razor` and the integration tests. A grep of `src`, `tests`, `README.md` and `docs/*.md` finds none of the old names. `kill.ExecuteNonQuery()` (SqlCommand's own method) is left alone.
- The `Index.razor` handlers (`ExecuteReplace()`, `Connect`, `Save`, `ShowExampleAsync`) keep their names (CG5, E3.2).
- `.editorconfig` keeps all the old settings. It adds `root = true`, `[*]`, file-scoped namespaces at `warning`, the Async rule plus `IDE1006` at `error`, the PascalCase rules for private const and static fields, and the `[tests/**.cs]` override, as plan step 5 says. The override is really used: the test files have many unsuffixed `async Task` methods (22 in the integration tests alone), and the build reportedly passes.
- `EnforceCodeStyleInBuild` is in both csproj files, with no `TreatWarningsAsErrors`, as the plan says.
- Line endings: the repo blob of `AnonymizerService.cs` at base is LF and `core.autocrlf=true`, so the git "LF will be replaced by CRLF" warnings mean no change to what is committed.
- The docs updates match plan step 7: the Tools rows, CG5, CG81, the open-question note, A6 and a Decisions line in `docs/architecture.md`. IDs are kept.
- No behaviour change, no new dependency, no dead or debug code.

I did not run the build or tests myself. I relied on the implementer's and tester's runs for the build and IDE1006 checks.
