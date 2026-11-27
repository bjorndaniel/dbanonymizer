VERDICT: APPROVED

# Code review: CHORE-005 Quality tools, round 1

**Reviewed:** diff vs base_commit + untracked files (`.config/dotnet-tools.json`, `.config/stryker-mutate.mjs`, `.config/coverage-cobertura.mjs`)
**Reviewer:** Gordon (code-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| C1 | minor | .config/coverage-cobertura.mjs:19 | The script deletes only the timestamped reports. A `coverage.cobertura.xml` left by an earlier run stays in `{out}`. If `dotnet test` then fails, the script exits non-zero (line 26) but the old report is still at `quality.coverage.report`. Anything that reads that path without checking the exit code will score CRAP against out-of-date coverage. | Also delete `join(out, 'coverage.cobertura.xml')` before the test run, for example `rmSync(..., { force: true })`. |
| C2 | minor | .config/stryker-mutate.mjs:17,24; .config/coverage-cobertura.mjs:26 | When `spawnSync` cannot start `dotnet` (for example ENOENT because it is not on PATH), `status` is null and `run.error` is set. The scripts then exit 1 without printing anything, so the cause is lost. | Print `run.error` when it is set, then exit non-zero. |
| C3 | nit | .config/stryker-mutate.mjs:20 | `--reporter cleartext` prints the full per-mutant listing to stdout. That fills the Tester's and QA's output on larger diffs. | Optional: use `cleartexttree` or the progress reporter, since the JSON report is the record. |

## Checked and fine
- The regex `^coverage\.cobertura\..+\.xml$` does not match the fixed name `coverage.cobertura.xml`. `renameSync` overwrites an existing target on Windows (libuv uses MOVEFILE_REPLACE_EXISTING), and the Tester's two runs confirm it.
- The output dir is resolved against the caller's cwd before Stryker is spawned in `tests/DBAnonymizer.Tests`, so a relative `{out}` from the scratch root still works.
- `-m` and its pattern are separate argv elements and backslashes become forward slashes. Nothing goes through a shell, so it is safe from cmd, PowerShell and Git Bash.
- Running Stryker from the test project dir without `--test-project` is a deviation declared in implementation/WP1.md. It is sound because there is a single ProjectReference (`src/DBAnonymizer.csproj`).
- `coverage-cobertura.mjs` is outside the plan's file list, but it is declared and needed because coverlet always adds a timestamp to the file name.
- Versions are pinned exactly: `dotnet-stryker` 5.1.0 with `rollForward: false`, and `coverlet.MTP` 10.1.1 in the test project only. Nothing under `src` changed.
- `.devagents/config.json`: the existing keys are kept, `quality` has no `complexity` entry (as the request says), and `assurance` is `standard` (D1). Preflight parses the file.
- No coding-guidelines, architecture or `.editorconfig` rules apply to these files. They use the same 2-space style as the existing JSON.
