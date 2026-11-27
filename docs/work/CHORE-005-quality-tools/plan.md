# Plan: CHORE-005 Quality tools

| | |
|---|---|
| **ID** | CHORE-005 |
| **Type** | CHORE |
| **Status** | implemented 2026-11-27 |
| **Size** | S: one tool manifest, one package reference, one config edit |
| **Security-sensitive** | yes: adds two dev dependencies (`dotnet-stryker`, `coverlet.MTP`) |
| **UI-facing** | no |
| **Opened** | 2026-11-27 |
| **Plan round** | 3 |

## Summary
Add Stryker.NET as a local dotnet tool, add coverlet's Microsoft.Testing.Platform package to the test project, and fill `quality` and `assurance` in `.devagents/config.json`. No production code changes.
- Coverlet package for MTP (`coverlet.MTP`), because the classic `coverlet.collector` does not run under Microsoft.Testing.Platform (global.json). Versions pinned to the latest stable at implementation time.
- No `complexity` entry (Cobertura from coverlet has it). `assurance` = `standard` (D1).
- WP1 only. Security: dev-only dependencies, not shipped in the deployed app.

## Context found
- `global.json`: runner Microsoft.Testing.Platform; `tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj` (OutputType Exe, xunit.v3 4.0.3, bunit 2.15.2).
- No `.config/dotnet-tools.json` and no `quality` or `assurance` key exist. `.devagents/config.json` is tracked and present in the worktree (keys `uxPreview`, `helpers`, `aliases`, `nameTheme`); edit it there.
- WORKFLOW.md "Quality tools and assurance": .NET row, `{files,}`, `{out}`.
- No coding-guidelines, architecture or security-model documents. `.editorconfig` absent.

## Work packages
| WP | Scope | Size | Files (exclusive) | Depends on |
|----|-------|------|-------------------|------------|
| WP1 | Tools, package, config | S | `.config/dotnet-tools.json`, `.config/stryker-mutate.mjs`, `tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj`, `.devagents/config.json` | none |

## Steps
### WP1
1. **Tool manifest**: `dotnet new tool-manifest` then `dotnet tool install dotnet-stryker` in the worktree, creating `.config/dotnet-tools.json` with the version pinned.
2. **Coverlet**: add `PackageReference coverlet.MTP` (latest stable; check its README/NuGet page for the exact CLI option names for MTP and the Cobertura format) to the test csproj. Verify `dotnet test --project tests/DBAnonymizer.Tests` still passes.
3. **Find working commands** by running them. Coverage: `dotnet test --project tests/DBAnonymizer.Tests --coverlet --results-directory {out} --coverlet-output-format cobertura --coverlet-file-prefix coverage` (check exact option names in coverlet.MTP docs; the file name must be fixed, no timestamp). Mutation: new Node wrapper `.config/stryker-mutate.mjs <outdir> <files...>` (no shell, so it works from cmd, PowerShell and Git Bash; the kit runs commands with `shell: true` at the scratch root) that calls `spawnSync('dotnet', ['stryker', '--test-project', 'tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj', '--test-runner', 'mtp', '--output', outdir, '--reporter', 'json', '--reporter', 'cleartext', ...])` and exits with Stryker's exit code, with one `-m "**/<repo-relative path>"` per file argument (Stryker.NET does not split comma lists or support `{a,b}`; it matches the absolute or project-relative path, hence `**/`). The wrapper takes the output dir as its first argument. Check `dotnet stryker --help` for the installed version. If Stryker cannot drive MTP tests, report BLOCKED rather than changing the test runner.
4. **Config**: in the worktree's `.devagents/config.json` add `quality.mutation` {command: `node .config/stryker-mutate.mjs {out}/stryker {files}`, `report`: `{out}/stryker/reports/mutation-report.json` (verify on the E1.2 run), `results`: survivors from the json/cleartext output, `timeoutMinutes` default}, `quality.coverage` {command from step 3, `report`: `{out}/coverage.cobertura.xml` (the fixed name found in step 3)}, and `"assurance": "standard"`. No `complexity`. Keep existing keys.

## Tests
Tooling item; no new unit tests. Each AC is checked by running commands.
| AC | Check | Type | WP |
|----|-------|------|----|
| AC1 / E1.1 | `dotnet tool restore` in a clean checkout, then `dotnet stryker --version` | manual run | WP1 |
| AC1 / E1.2 | configured mutation command with `{files}` filled as the kit does (repo-relative, forward slashes) for two real files in `src/`; JSON report exists at `quality.mutation.report` and has mutants for both. Run once from Git Bash and once from a PowerShell or cmd parent (not Git Bash). Run by hand: `mutate <key>` stops at "no changed production code" here | manual run | WP1 |
| AC2 / E2.1, E2.2 | configured coverage command, run twice by hand (`crap <key>` has nothing to run here), writes Cobertura XML at the same `quality.coverage.report` path both times, under MTP | manual run | WP1 |
| AC3 | `assurance` is `standard` in config | inspect | WP1 |
| AC4 | `node .devagents/devagents.mjs preflight` no longer says `Quality tools: not set up` | manual run | WP1 |
Existing tests: the integration tests need LocalDB or `DBANONYMIZER_TEST_SQL`; run what the environment supports. CI: the workflow file is unchanged; `dotnet tool restore` is not required there.

## Security considerations
Dev-only: Stryker.NET (`dotnet-stryker`, local tool, mutates a scratch copy) and `coverlet.MTP` (test project only, not referenced by `src`, not deployed). Pin exact versions from NuGet.org; Security Reviewer checks them. No inputs, secrets, auth or data exposure; no trust boundary crossed. Stryker mutation runs execute tests against LocalDB/`DBANONYMIZER_TEST_SQL`; the Tester must not point it at a shared database.

## UX considerations
None: not UI-facing.

## Risks and rollback
- Stryker.NET may not support MTP/xunit.v3 in the pinned version: then BLOCKED and the user decides (e.g. VSTest runner mode).
- Integration tests under mutation need SQL Server; slow or unavailable runs may need the unit tests only.
- Rollback: revert the commit; remove the config keys.

## Out of scope
Production code, CI changes, coverage thresholds, new tests.

## Revisions
- P1: added `.config/stryker-mutate.sh`, one `-m "**/<path>"` per file (steps 3-4, WP1 files, E1.2).
- P2: `--output {out}/stryker`, report path `{out}/stryker/reports/mutation-report.json` (step 4).
- P3: config edited in the worktree (Context found, step 4).
- P4: Security-sensitive set to yes.
- P5: fixed coverage file name; E2.1 runs twice.
- P6: E1.2/E2.1 stated as hand runs.
- P7: wrapper is Node (`.config/stryker-mutate.mjs`), no shell; E1.2 also from PowerShell/cmd.
- P8: wrapper passes `--test-project`.
- P9: step 5 and `.gitignore` removed.
