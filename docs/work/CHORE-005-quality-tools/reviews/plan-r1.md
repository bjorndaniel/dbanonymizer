VERDICT: CHANGES_REQUESTED

# Plan review: CHORE-005 Quality tools, round 1

**Reviewed:** plan
**Reviewer:** Elizebeth (plan-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| P1 | major | Steps 3–4, Tests AC1/E1.2 | `--mutate {files,}` cannot work with Stryker.NET. The kit fills `{files,}` with one comma-joined list of repo-relative paths, e.g. `src/Program.cs,src/Startup.cs` (devagents.mjs `fill`, line ~3776). Stryker.NET does not split on commas: `MutateInput.Validate` parses each `-m` value as one DotNet.Glob (stryker-net `src/Stryker.Configuration/Options/Inputs/MutateInput.cs`), and DotNet.Glob has no `{a,b}` syntax. It also matches only against the absolute path or the path relative to the *project under test* (`FilePatternMutantFilter.cs`: `file.FullPath` / `file.RelativePath`, where `RelativePath = GetRelativePath(sourceProjectDir, …)` in `CsharpProjectComponentsBuilder.cs:86`). So `src/Program.cs` matches neither `Program.cs` nor `C:/…/scratch/src/Program.cs`, and even a single file mutates nothing. E1.2 "on one real file" can pass with a hand-written pattern like `**/Program.cs` and hide this. The result is runs with zero mutants, or "no report", on every later item. | Step 3/4: build the mutation command so that each changed file becomes its own `-m "**/<repo-relative path>"` (for example a small committed wrapper script under `.config/`, called with `{files}` or `{files,}`, that runs `dotnet stryker` with the repeated `-m` flags). Add that script to WP1's file list. E1.2: substitute the placeholders exactly as the kit does (repo-relative, forward slashes), with **two** files in `src/`, and confirm the JSON report contains mutants for both. |
| P2 | major | Step 4 `quality.mutation.report` | `reports/mutation/mutation.json` is where StrykerJS writes its report. Stryker.NET writes `<output>/reports/mutation-report.json`, and its default output is `StrykerOutput/<timestamp>/`. The kit resolves `report` against the scratch root and reads only that exact path (devagents.mjs ~3787, 3825). As written, every run ends with "no report at …" and does not count. | Have the command pass `--output {out}/stryker` (the kit fills `{out}` in mutation commands), and set `report` to the file Stryker actually writes under it (expected `{out}/stryker/reports/mutation-report.json`). Include the json reporter, plus cleartext for the `results` summary. Check the path on the E1.2 run. |
| P3 | major | Context found, Step 4 | The plan says `.devagents/config.json` is "absent from the worktree; edit it at the repo root". That was fixed in 7e001e9: the file is tracked and present in the worktree. Built as written, the edit lands in the main checkout, outside the item's branch. AC3/AC4 then never reach the item's commit, and main's working copy is left dirty. | Drop the repo-root instruction. Edit `.devagents/config.json` in the worktree, keeping its existing keys (`uxPreview`, `helpers`, `aliases`, `nameTheme`). |
| P4 | major | Header: Security-sensitive `no` | The item adds two dependencies (`dotnet-stryker` and `coverlet.MTP`). Under **Size and sensitivity**, a change that touches dependencies is security-sensitive, so `no` understates the classification. | Set Security-sensitive to `yes` (reason: new dev dependencies), in the plan and for WP1. |
| P5 | minor | Step 4 `quality.coverage.report`, AC2/E2.1 | coverlet.MTP's docs say MTP output names carry a timestamp (`coverage.cobertura.<ddMMyyHHmmssfff>.xml` in `--results-directory`), and only `--coverlet-file-prefix` hints at a fixed name. The kit needs one fixed file path, with no glob (devagents.mjs ~4231). | Step 3: pin a fixed name (for example `--results-directory {out} --coverlet-output-format cobertura --coverlet-file-prefix <name>`, checked by running it). E2.1: run the command twice and confirm the same path both times. |
| P6 | minor | Tests AC1/E1.2, AC2/E2.1 | This item changes no production code, so `mutate <key>` and `crap <key>` here stop at "no changed production code" before they run any tool. | State that E1.2 and E2.1 are run by hand, with the placeholders filled in the way the kit fills them (see P1). |

## Attacks the plan survived
- Stryker driving xunit.v3 tests: the plan's `--test-runner mtp` check (preview since Stryker.NET 4.13), with BLOCKED as the fallback instead of switching the runner, is sound.
- coverlet.collector under MTP: the plan correctly picks `coverlet.MTP`. Its extension stays inactive without `--coverlet`, so CI's `dotnet test` does not change.
- Parallel Stryker test runs against SQL: `SqlServerFixture` creates a database per fixture (GUID name), so concurrent runs do not collide.
- AC4: preflight reports "set up" as soon as any quality command exists (devagents.mjs ~1575), so filling mutation and coverage is enough.
- No `complexity` entry: this matches WORKFLOW (Cobertura from coverlet has complexity).
- Survivor matching: the kit's `mutationSurvivors` accepts absolute or project-relative report keys, so the paths in Stryker.NET's JSON will match.
- Size S, one WP, every file in one package: these hold, with the script from P1 added to WP1.

## Checked and fine
- `global.json` sets the MTP runner. The test csproj uses xunit.v3 4.0.3 and bunit 2.15.2 with OutputType Exe, and has no coverlet or VSTest adapter.
- There is no `.config/dotnet-tools.json`, `.editorconfig`, or architecture, guidelines or security-model document.
- `assurance: standard` matches D1.
- The config validation (devagents.mjs ~520) accepts `report`, `results` and `timeoutMinutes` as the plan uses them.
- The CI workflow needs no change.

Sources: [Stryker.NET configuration](https://stryker-mutator.io/docs/stryker-net/configuration/), [Stryker.NET MTP runner](https://stryker-mutator.io/blog/stryker-net-mtp-runner/), [coverlet.MTP integration](https://github.com/coverlet-coverage/coverlet/blob/master/Documentation/Coverlet.MTP.Integration.md), stryker-net source (`MutateInput.cs`, `FilePatternMutantFilter.cs`, `CsharpProjectComponentsBuilder.cs`) via the GitHub API.
