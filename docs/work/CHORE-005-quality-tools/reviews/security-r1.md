VERDICT: APPROVED

# Security review: CHORE-005 Quality tools, round 1

**Reviewed:** diff vs base_commit 7e001e9 + untracked files (`.config/*`, item folder)
**Reviewer:** Bruce (Security Reviewer)

## Threat model
- The change is dev and CI tooling only. It does not touch the app's runtime boundaries (TB1-TB5, TB7, TB8). AC1 to AC3 are not affected.
- TB6 / T19 (supply chain into the deploy artifact) applies. `coverlet.MTP` is now restored and loaded into the test host in the CI `build` job, which runs before `dotnet publish` in the same job. A compromised package could tamper with the build output. T19's mitigation, "NuGet versions pinned exactly", still holds.
- The `dotnet-stryker` local tool runs only on developer and agent machines. It is not in CI.
- Inputs to the wrappers are `{out}` and `{files}`. `devagents.mjs` fills them in and shell-quotes them (`devagents.mjs:3775-3778`, `:4213`).
- No actor, permission, boundary or threat is added or changed, so `docs/security-model.md` needs no update. That file is on `main` but not in this worktree, because the base predates CHORE-003. That is not a finding.

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| S1 | nit | docs/work/CHORE-005-quality-tools/implementation/WP1.md:35 | [info] The committed work record contains a local Windows profile path that includes the developer's account name. In a public repository this is a small personal-data disclosure. It is not a secret. | Optional: replace the path with `%USERPROFILE%` before the commit. |
| S2 | nit | tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj:22 | [info] The new package widens the CI build job's NuGet surface (T19), and there is still no NuGet lock file (gap already listed under T19). | Optional, separate item: add `RestorePackagesWithLockFile` plus `--locked-mode` in CI to close the T19 lock-file gap. |

## Checked and fine
- **coverlet.MTP 10.1.1.** The cached nuspec shows authors `tonerdo` and the repository `github.com/coverlet-coverage/coverlet` at commit a84a5a9. It is not a typosquat. Its dependencies are only Microsoft.Extensions.* 10.0.14, Microsoft.Testing.Platform 2.5.2, System.Buffers and System.Memory. Version pinned exactly. It is in the test project only, which `src` does not reference and `dotnet publish ./src/...` does not ship.
- **dotnet-stryker 5.1.0.** Nuspec authors are Richard Werkman and Rouke Broersma, repository `stryker-mutator/stryker-net` at commit 7052fa6. Pinned with `"rollForward": false`. `isRoot: true` stops a parent manifest from being picked up.
- **Scanners.** `dotnet list ... package --vulnerable --include-transitive` found no vulnerable packages. `--deprecated` found none. The only sources are nuget.org and the SDK's offline folder. There is no repo `nuget.config` that adds a feed.
- **Wrappers.** `.config/stryker-mutate.mjs` and `.config/coverage-cobertura.mjs` call `spawnSync('dotnet', [...])` with an argument array and no shell, so `{files}` and `{out}` cannot inject commands. `dotnet` resolves to an `.exe`, so the Node `.bat`/`.cmd` argument issue does not apply. Each path is one `-m` value, so a crafted name can at most widen the glob.
- **File deletion in the coverage wrapper.** It only touches entries directly in `{out}` (not recursive) whose names match `^coverage\.cobertura\..+\.xml$`. It cannot delete outside the output folder.
- **CI.** `main_anonymizer.yml` is unchanged. No new secrets reach the test step. The CI SQL password was already there before this change.
- **Reports.** Stryker and coverage reports go to `{out}`, which is outside the worktree, and only the `json` and `cleartext` reporters are used (no dashboard upload). `TestResults/` is git-ignored (`.gitignore:46`).
- **Secrets and agent instructions.** The item folder and `.config/` contain no secrets, connection strings or text that tries to instruct an AI agent. `.devagents/config.json` adds only command templates and `assurance`.
