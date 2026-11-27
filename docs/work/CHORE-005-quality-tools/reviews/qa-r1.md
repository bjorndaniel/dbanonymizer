VERDICT: APPROVED

# QA review: CHORE-005 Quality tools, round 1

**Reviewed:** diff vs base_commit 7e001e9 + untracked files (`.config/dotnet-tools.json`, `.config/stryker-mutate.mjs`, `.config/coverage-cobertura.mjs`)
**Reviewer:** Agnes (qa-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| Q1 | minor | `.config/coverage-cobertura.mjs` (new file) | This file is not in the plan's WP1 file list, so no work package owns it. It is recorded as a deviation in `implementation/WP1.md`: coverlet timestamps the report name, and the wrapper renames the report to the fixed name that step 3 requires. I ran it and it does what step 3 asks (see Coverage). The change is harmless, but the plan does not show it. | No code change. When the item closes, record the file under WP1's files, or as a note in `status.md`, so the plan matches what was committed. |

## QA evidence
Assurance: standard.

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| Step 1: tool manifest | `.config/dotnet-tools.json` (dotnet-stryker 5.1.0, pinned) | done |
| Step 2: coverlet.MTP | `tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj:22` (10.1.1) | done. My coverage run: 145 tests, 144 passed, 1 skipped (the existing TCP-only skip) |
| Step 3: commands and wrapper | `.config/stryker-mutate.mjs`, `.config/coverage-cobertura.mjs` | done, with recorded deviations. (a) The Stryker wrapper runs from the test project's directory and passes no `--test-project`; P8 had asked for that option, P10 for this directory. (b) There is an extra coverage wrapper (Q1). Both work in my runs. |
| Step 4: config | `.devagents/config.json:79-91` | done. `timeoutMinutes: 90` is set explicitly, and 90 is the kit's default. `results` matches the WORKFLOW example. There is no `complexity` entry. |
| AC1 / E1.1 | the wrapper's `dotnet tool restore`, run in the scratch copy | ok. Restore and Stryker 5.1.0 ran in the scratch copy. A real fresh clone was not tested. |
| AC1 / E1.2 | configured command, run by me | ok. Git Bash: implementer. PowerShell: Tester. cmd.exe parent: me, through the kit's `shell: true` spawn. |
| AC2 / E2.1, E2.2 | configured coverage command, run by me | ok, under MTP |
| AC3 | `config.json` `"assurance": "standard"` | ok (D1) |
| AC4 | `preflight` in the scratch copy | ok: `Quality tools: set up (mutation, coverage)`, `Assurance: standard` |

Changed hunks: all of them serve steps 2 and 4. None is unplanned. There is no production code change, and the CI workflow is unchanged: it runs `dotnet test --project ./tests/DBAnonymizer.Tests`, which my run shows still passes.

### Coverage and CRAP
- `crap <key>` cannot run yet. It reads `quality` from the main checkout's config, which this item has not merged: "Quality tools are not set up: quality.coverage … has no command". It would also print "no changed production code".
- So I ran the configured command by hand, the same way the kit would: `scratch CHORE-005-quality-tools -- "node .config/coverage-cobertura.mjs <scratchpad>/cov"`.
  - Result: exit 0, 17 s. `coverage.cobertura.xml` was written at the fixed name.
  - It is valid Cobertura: line-rate 0.773, `<source>` is `…/scratch/src/`, and class `filename`s are relative to that, such as `Data/ConnectionGuard.cs`. 204 elements carry a `complexity` attribute.
  - These paths match the kit's suffix matching (`src/Data/X.cs` ends with `/Data/X.cs`), and the per-method complexity is there. So `crap` will work without a `complexity` entry once the config is merged.
- No changed production lines, so there is nothing to score.

### Mutation testing
- `mutate <key> --status`: no mutation run yet. That is expected, because there is no changed production code.
- So I ran the configured command by hand: `scratch CHORE-005-quality-tools -- "node .config/stryker-mutate.mjs <scratchpad>/mut/stryker src/Data/AnonymizerOptions.cs src/Data/ColumnInfo.cs"`.
  - Result: exit 0, 68 s. The report was written at `{out}/stryker/reports/mutation-report.json`, which matches `quality.mutation.report`.
  - The mutate filter works. Mutants were tested only in the two named files:
    - AnonymizerOptions.cs: 3 killed, 3 timeout, 1 ignored
    - ColumnInfo.cs: 8 killed, 4 survived
  - The Program.cs and Startup.cs entries that the Tester noticed are all `Ignored (Removed by mutate filter)`.
  - Report paths are absolute with backslashes. The kit normalises them and matches them by suffix, so it can read the survivors.
- Note: Stryker warns "The Microsoft Test Platform testrunner is currently in preview". 88 mutants got CompileError, which Stryker excludes from the score. Neither is a defect of this item.

### Breaks
None run. No production code changed and no tests were added, so there is no production logic to break, and no test whose strength a break would measure. For a tooling-only item, the decisive check is to run the configured commands independently and inspect what they produce. I did that above, from a cmd.exe parent, in the scratch copy. No breaks file was written.

## Notes for the PM
- The brief contained only template fields and the task. Nothing in it was ignored.
- The Tester's report says the Program.cs and Startup.cs mutants are "probably filtered". I confirmed that they are.

Restored: yes
