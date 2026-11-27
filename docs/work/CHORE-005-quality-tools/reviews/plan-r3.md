VERDICT: APPROVED

# Plan review: CHORE-005 Quality tools, round 3

**Reviewed:** plan
**Reviewer:** Elizebeth (plan-reviewer)

## Earlier findings
| ID | Status | Note |
|----|--------|------|
| P1–P6 | resolved | Resolved in round 2. This revision leaves them unchanged. |
| P7 | resolved | The wrapper is now `.config/stryker-mutate.mjs`, run as `node .config/stryker-mutate.mjs {out}/stryker {files}`. It calls `spawnSync('dotnet', [...])` with no shell. `dotnet` is `dotnet.exe`, so Node finds it on PATH under cmd, PowerShell and Git Bash, and WSL `bash` never comes into it. Steps 3 and 4 now name the same command and output argument, the WP1 file list is updated, and E1.2 is also run from a PowerShell or cmd parent. |
| P8 | resolved | The wrapper passes `--test-project`, and E1.2 confirms the run. The run directory is still open; see P10. |
| P9 | resolved | Step 5 and `.gitignore` are gone from the plan and from WP1. |

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-------------------|
| P10 | minor | Step 3, wrapper | The kit runs the command at the scratch root (devagents.mjs:3792), and that directory has no `.csproj` or `.sln`. The Stryker.NET configuration docs say to run Stryker from the test project's directory. When `--test-project` is used, they say to run it from the project under test's directory. They do not say what a relative `--test-project` path is resolved against. A run from the repo root may therefore fail to find a project. The plan leaves this to E1.2, which will catch it. | Have the wrapper set `cwd` to `src/` (the `spawnSync` `cwd` option, resolved from the script's own location) and pass `--test-project ../tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj`. `--output` stays absolute, and `**/src/<file>` still matches. Keep whichever form E1.2 shows to work. |
| P11 | minor | Step 3, wrapper | A local tool only runs after `dotnet tool restore`. In a fresh environment or a fresh scratch copy that has never been restored, `dotnet stryker` exits with "run dotnet tool restore". The kit then reports "no report at …", which says nothing about the cause. | Either have the wrapper run `dotnet tool restore` before Stryker, or add the restore to the Tester's setup note. |
| P12 | nit | Step 3 | The text `-m "**/<repo-relative path>"` sits inside an argument array. Copied as written, the quotes would end up in the pattern itself. | Write it as two array elements, `'-m'` and `` `**/${file}` ``, with no quotes in the value. |

## Attacks the plan survived
- **Scratch contents.** The scratch copy is a `git worktree add` of the base commit plus the item's change set (devagents.mjs:3555–3580). Before merge, the change set includes `.config/stryker-mutate.mjs` and the manifest. After merge, the base commit has them.
- **Report deleted after the run.** Stryker's output goes to the absolute `{out}/stryker`, outside the scratch copy. The untracked-file cleanup after the run (devagents.mjs:3794–3799) cannot delete the report, and the report is read before that cleanup runs.
- **Exit code.** The kit reads the report file and the last 40 output lines (devagents.mjs:3793, 3809). Passing Stryker's exit code through does not lose a report that exists.
- **Arguments through cmd.** `{out}` and each file are quoted separately before cmd.exe sees them (shellArg). The Node script receives them as separate argv entries, with no quoting issues on paths that contain spaces.
- **Scope and classification.** There are four files in one package, no production code and no CI change. Size S and Security-sensitive `yes` still fit.
- **Unchanged parts.** I found no blocker in the coverage step, the config keys, `assurance: standard` (D1), the MTP BLOCKED fallback or the rollback.

## Checked and fine
- The worktree is clean apart from `docs/`, `.config/` does not exist yet, and the test csproj matches the plan's Context section.
- **Revisions** lists every change from round 2, and the Planner's response matches the plan text.
