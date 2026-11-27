VERDICT: CHANGES_REQUESTED

# Plan review: CHORE-005 Quality tools, round 2

**Reviewed:** plan
**Reviewer:** Elizebeth (plan-reviewer)

## Earlier findings
| ID | Status | Note |
|----|--------|------|
| P1 | resolved | The plan now uses one `-m "**/<path>"` per file. That is the right approach for Stryker.NET. The way the wrapper is launched is a new problem, see P7. |
| P2 | resolved | Step 4 passes `--output {out}/stryker` and sets `report` to `{out}/stryker/reports/mutation-report.json`, with json and cleartext reporters. E1.2 checks the path. `{out}` is the absolute `.devagents/runs/<key>/mutation` path (devagents.mjs:3776, 3707), so `resolve(scratch, …)` finds the report. |
| P3 | resolved | `.devagents/config.json` is in the worktree with the keys the plan lists, and step 4 edits it there. |
| P4 | resolved | Security-sensitive is `yes` (new dev dependencies). |
| P5 | resolved | Step 3 pins the file name with `--coverlet-file-prefix`, and E2.1 runs twice. |
| P6 | resolved | E1.2 and E2.1 are hand runs, with the placeholders filled as the kit fills them. |

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| P7 | major | Steps 3–4: `quality.mutation.command` = `bash .config/stryker-mutate.sh {out}/stryker {files}`; WP1 file `.config/stryker-mutate.sh` | The kit runs the command with `spawnSync(…, { shell: true })` (devagents.mjs:3792), which on Windows means cmd.exe. On this machine's default PATH, Machine PATH puts `C:\WINDOWS\system32` before `C:\Program Files\Git\cmd`, and `Git\cmd` contains no `bash.exe`. So cmd.exe resolves `bash` to `C:\Windows\System32\bash.exe`, the WSL launcher. I checked this by running `cmd /c where bash` and `bash -c "command -v dotnet; uname -s"` with the Machine and User PATH. The result was WSL, `Linux`, and no `dotnet`. Inside WSL, the `C:/…` path filled into `{out}` does not exist either. The command only works when the kit is started from Git Bash, which puts `Git\usr\bin` first. Started from PowerShell or cmd (the user's primary shell, and the default on other agent platforms), every mutation run ends with "no report at …" and does not count. AC1/E1.2 then fails, and the implementer will not notice, because the Bash tool's shell picks Git bash. | Make the wrapper a Node script, for example `.config/stryker-mutate.mjs`, run as `node .config/stryker-mutate.mjs {out}/stryker {files}`. Node is always there, because the kit itself is `node .devagents/devagents.mjs`. The script calls `dotnet` through `spawnSync('dotnet', [...args])` with an argument array, so no shell is involved and paths need no quoting. It exits with Stryker's exit code. Update the WP1 file list and steps 3–4. Step 3 currently shows `.config/stryker-mutate.sh {files}` without the output argument; make it match step 4. E1.2: run the configured command once from a PowerShell or cmd parent (not Git Bash) as well. |
| P8 | minor | Step 3, mutation command | The kit runs the command at the scratch root (`cwd: scratch`, devagents.mjs:3792), and the repo root has no `.sln`/`.slnx` or `.csproj`. A bare `dotnet stryker` there finds no project. | The wrapper either passes `--test-project tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj` or runs Stryker in that directory. Its `--output` stays absolute in both cases. The E1.2 run settles which one works. |
| P9 | nit | Step 5 | With `--output {out}/stryker`, Stryker writes outside the repository, so no `StrykerOutput/` or `reports/` is created in the tree. A repo-wide `reports/` ignore could also hide a future real folder. | Drop step 5 and `.gitignore` from WP1, or ignore only `StrykerOutput/`. |

## Attacks the plan survived
- `**/src/Program.cs` against Stryker's absolute file path in the scratch copy (`…/scratch/src/Program.cs`): it matches. The project-relative path (`Program.cs`) does not, but one match is enough.
- `{files}` filling: each path is quoted separately and repo-relative with forward slashes (devagents.mjs:3778, shellArg:3468), so the wrapper gets one argument per file.
- The report is read before the kit removes new untracked files from the scratch copy (devagents.mjs:3793–3799). `{out}` lies outside the scratch copy anyway, so that cleanup cannot delete the report.
- `results` is free text shown to QA (devagents.mjs:3836), so "survivors in the cleartext output" is a valid value.
- Classification: five small tooling files, no production code, following the WORKFLOW .NET row. S still holds, and Security-sensitive `yes` fits the new dependencies.
- The other attacks from round 1 still hold: MTP fallback is BLOCKED, coverlet.MTP stays inactive without `--coverlet` so CI is unchanged, the per-fixture GUID databases avoid collisions, AC4 is met once any quality command exists, and there is no `complexity` entry.

## Checked and fine
- `.config/` does not exist yet, so step 1 creates the manifest.
- `global.json` has the MTP runner and SDK 10.0.100.
- `assurance: standard` matches D1.
- Out of scope and rollback are unchanged and adequate.
