# Implementation: CHORE-005 Quality tools — WP1

## Round 1
**Plan steps covered:** WP1 steps 1, 2, 3, 4
**Addresses findings:** P10 (fixed: Stryker runs from the test project directory, see Deviations), P11 (fixed: the mutation wrapper runs `dotnet tool restore` first), P12 (fixed: the wrapper pushes `-m` and the pattern as separate array elements, no quotes in the value)
**Disputes findings:** none

### Files changed
| File | Change |
|------|--------|
| `.config/dotnet-tools.json` | added: local tool manifest, `dotnet-stryker` 5.1.0 |
| `.config/stryker-mutate.mjs` | added: Node wrapper running Stryker.NET on the test project for the given files |
| `.config/coverage-cobertura.mjs` | added: Node wrapper running the test project under coverlet, writing `coverage.cobertura.xml` |
| `tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj` | modified: `PackageReference coverlet.MTP` 10.1.1 |
| `.devagents/config.json` | modified: `quality.mutation`, `quality.coverage`, `assurance: standard` |

### Deviations from plan
- **Stryker working directory (P10).** Stryker rejects `--test-project` in solution context (`src/DBAnonymizer.sln` is found when run from `src/`), and finds no project at the repo root. The wrapper runs `dotnet stryker` from `tests/DBAnonymizer.Tests` without `--test-project`; Stryker then finds `src/DBAnonymizer.csproj` through the test project's references. `-m "**/<repo-relative path>"` is unchanged and matches (the report contains mutants only for the two requested files; the other production files show "Removed by mutate filter").
- **Coverage file name.** coverlet adds a timestamp to the file name and has no option to fix it; `--coverlet-file-prefix` gave `coverage.coverage.cobertura.<ts>.xml`, so it is dropped. `.config/coverage-cobertura.mjs` (not in the plan's file list, same package, small) deletes earlier stamped reports, runs the tests with `--results-directory {out}`, and renames the newest report to `{out}/coverage.cobertura.xml`. It exits with the test run's exit code.
- **Tool manifest location.** `dotnet new tool-manifest` wrote `dotnet-tools.json` to the root; moved to `.config/` as the plan says.
- **Formatter.** The repository has no JavaScript or JSON formatter configuration (no `package.json`, no Prettier or editorconfig). The new `.mjs` files and the config edit follow the 2-space style of the existing JSON.

### Findings with no change, and disputed findings
none

### Minor findings not fixed
none

### Commands run
- `dotnet new tool-manifest`; `dotnet tool install dotnet-stryker` → `dotnet-stryker` 5.1.0 installed. `dotnet tool restore` → successful (E1.1 in this worktree; a clean-clone run was not made).
- `dotnet add tests/DBAnonymizer.Tests package coverlet.MTP` → 10.1.1 (latest stable on NuGet at implementation time).
- `dotnet test --project tests/DBAnonymizer.Tests` (Git Bash) → 145 total, 144 passed, 1 skipped (the TCP-only integration test, as before).
- `node .config/coverage-cobertura.mjs <scratch>/cov2` run twice (Git Bash) → exit 0 both times; `coverage.cobertura.xml` written at the same path both times (E2.1, E2.2: coverage collected under MTP).
- `node .config/stryker-mutate.mjs <scratch>/mut4/stryker src/Data/ConnectionGuard.cs src/Data/ReplacePlan.cs` (Git Bash, the configured command form) → exit 0; `reports/mutation-report.json` written at `{out}/stryker/reports/mutation-report.json` with 172 mutants for ConnectionGuard.cs and 167 for ReplacePlan.cs; mutation score 84.35% (E1.2, Git Bash).
- The same mutation command from a PowerShell parent → **not verified**. Stryker stopped at "Initial testrun has more than 50% failing tests". The cause is outside this package: C: has about 84 MB free, and the integration tests fail with `There is not enough space on the disk` when LocalDB expands `DBAnonymizerTests_*.mdf/_log.ldf` under `C:\Users\elici`. Those 190 leftover files take about 3.2 GB. A plain `dotnet test` from PowerShell fails the same way (2 of 145). I did not delete them: they are outside the worktree. The cmd and PowerShell runs of E1.2 and the PowerShell run of E2.1 are open.
- `node .devagents/devagents.mjs preflight` → `Quality tools: set up (mutation, coverage)`, `Assurance: standard` (AC4, AC3).
- The mutation wrapper and the coverage wrapper use `spawnSync` without a shell; Git Bash verified, PowerShell pending (see above).
