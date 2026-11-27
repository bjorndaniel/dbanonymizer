# Plan: CHORE-007 CI hardening

| | |
|---|---|
| **ID** | CHORE-007 |
| **Type** | CHORE |
| **Status** | implemented 2026-11-27 |
| **Size** | S — two files, about 20 changed lines, no new dependency |
| **Security-sensitive** | yes — changes CI/CD (the deploy pipeline, T19) |
| **UI-facing** | no — workflow and documentation only |
| **Opened** | 2026-11-27 |
| **Plan round** | 1 |

## Summary
Pin the five actions in `.github/workflows/main_anonymizer.yml` to the commit their current major tag points to, with the exact version in a comment, and add a top-level `permissions: contents: read`. Nothing else in the workflow changes, so build, test and deploy behave as before. Update TB6 and T19 in `docs/security-model.md`.
- No job gets job-level permissions: none of the steps uses `GITHUB_TOKEN` beyond reading the repo. The artifact actions use the runner's own token, and the deploy uses the publish profile secret.
- The SHAs are resolved with `git ls-remote` when the change is made, so they match whatever the major tag points to then (values as of planning are in step 1).
- Verification is static: the YAML parses, the triggers are unchanged, and every SHA matches its tag. The workflow only runs on `main` (and a dispatch deploys to Production), so the first real run of AC3 is the push to `main` after merge. Rollback is a revert.
- WP1: the workflow and the security model.
- Security: least-privilege token and immutable action refs. OIDC stays open (D1).

## Context found
- `.github/workflows/main_anonymizer.yml`: `build` job (checkout, setup-dotnet, build, test against the `sqlserver` service, publish, upload-artifact) and `deploy` job (`Production` environment, download-artifact, `azure/webapps-deploy` with `secrets.AZUREAPPSERVICE_PUBLISHPROFILE`). Triggers: `push` to `main`, `workflow_dispatch`. No `permissions:`.
- `docs/security-model.md`: TB6 (line 43), T19 (line 68), open question 5 (line 85, OIDC, stays open), header "Last updated", Revisions.
- `docs/architecture.md` A7 (CI and publish-profile deploy): unchanged, so no update. Its Revisions line notes OIDC was not adopted.
- `docs/coding-guidelines.md`: the CI row of the Tools table; no rule on workflow style. Request D1: no OIDC, no Azure changes. No Dependabot (request).
- YAML has no linter or `.editorconfig` rule in the repo (`src/.editorconfig` covers C# only). Keep the file's 2-space indentation.

## Work packages
| WP | Scope | Size | Files (exclusive) | Depends on |
|----|-------|------|-------------------|------------|
| WP1 | SHA pins, permissions block, security-model update | S | `.github/workflows/main_anonymizer.yml`, `docs/security-model.md` | — |

## Steps
### WP1
1. **Resolve SHAs** — for each action, run `git ls-remote --tags https://github.com/<owner>/<repo>.git` and take the commit of the major tag in use (the `^{}` line if the tag is annotated), plus the full version tag that has the same commit. As of planning:
   | Action | Tag | Commit | Version |
   |---|---|---|---|
   | `actions/checkout` | v4 | `11d5960a326750d5838078e36cf38b85af677262` | v4.4.0 |
   | `actions/setup-dotnet` | v4 | `67a3573c9a986a3f9c594539f4ab511d57bb3ce9` | v4.3.1 |
   | `actions/upload-artifact` | v4 | `ea165f8d65b6e75b540449e92b4886f43607fa02` | v4.6.2 |
   | `actions/download-artifact` | v4 | `d3f86a106a0bac45b974a628896c90dbdf5c8093` | v4.3.0 |
   | `azure/webapps-deploy` | v3 | `02a81bead70021f5284939794bcec79c271ab383` (the `v3^{}` commit, not the tag object `b686016…`) | v3.0.8 |
   If a tag has moved since, use the new value and note it in the implementation notes.
2. **Pin** — `.github/workflows/main_anonymizer.yml`: replace each `uses: <action>@vN` with `uses: <action>@<sha> # vX.Y.Z`. Change nothing else on those steps.
3. **Permissions** — same file: add a top-level block between `on:` and `jobs:`: `permissions:` / `contents: read`. No job-level `permissions:`. Do not change triggers, service container, env, step commands, environment or secrets.
4. **Security model** — `docs/security-model.md`:
   - TB6 controls: replace "Actions pinned to major tags. No `permissions:` block." with: actions pinned to full commit SHAs, version in a comment; top-level `permissions: contents: read`, no job asks for more.
   - T19 mitigation: add the SHA pins and the read-only token. Remove those two gaps. Keep the others: publish profile instead of OIDC, no NuGet lock file, Bootstrap 4, unknown `Production` protection rules. Add one gap: pins are not updated automatically (no Dependabot), so updates are manual. Status stays `partly`.
   - Leave open question 5 as it is. Set "Last updated" to 2026-11-27, by CHORE-007, and add a Revisions line.

## Tests
There is no test project for workflow files, and no new dependency for one (PyYAML 6 is on the dev machine, used only as a tool). The Tester runs these checks and records the output in the test report:

| AC | Check | Type | WP |
|----|-------|------|----|
| AC1, E1.1 | Every `uses:` line matches `^\s*(- )?uses: [\w.-]+/[\w.-]+@[0-9a-f]{40} # v\d+\.\d+\.\d+$`. Five of them, none left on a tag | static (grep) | WP1 |
| AC1, E1.2 | For each action, `git ls-remote` shows the pinned SHA as the commit of both the major tag in use (v4/v3, dereferenced) and the version in the comment | static (git) | WP1 |
| AC2 | The parsed YAML has top-level `permissions == {contents: read}`, and neither `build` nor `deploy` has a `permissions` key | static (PyYAML) | WP1 |
| AC3, E3.1 | `python -c "import yaml; yaml.safe_load(open(...))"` succeeds. The triggers equal `{push: {branches: [main]}, workflow_dispatch: None}`. PyYAML reads the `on` key as `True`. `git diff <base_commit> -- .github/` shows only the five `uses:` lines and the added block | static (PyYAML, git) | WP1 |
| AC3 | The first workflow run on `main` after merge: build, test and deploy succeed. This happens after the item is done. The user checks it | manual (CI) | WP1 |
| AC4 | TB6 and T19 read as in step 4. Open question 5 and the OIDC gap are still there | review | WP1 |

## Security considerations
- Boundary TB6 and threat T19 (asset AS6). The change narrows both and adds no new boundary, actor or threat. The update is step 4.
- Inputs: none new. Secrets: `AZUREAPPSERVICE_PUBLISHPROFILE` is used as before and is not moved or exposed. The SA password is a throwaway test password, as the security model's assumptions say.
- `contents: read` limits what a compromised step can do with `GITHUB_TOKEN`: no pushes, releases or workflow edits. Artifact upload and download use `ACTIONS_RUNTIME_TOKEN`, which the `permissions` block does not govern. With publish-profile auth, the deploy action needs no token scope.
- A SHA pin protects against a moved or re-pointed tag in these five actions. It does not cover actions those actions pull in themselves, or the `mssql/server:2022-latest` image. Both are out of scope here.
- No new dependency.

## UX considerations
None: not UI-facing.

## Risks and rollback
- If an action needed a token scope, a step would fail with 403 on the first run on `main`. Analysis says none does. Fix: grant that scope at job level only.
- AC3 is only proven by the first run on `main`, which also deploys. The pinned commits are the ones `v4`/`v3` resolve to today, so behaviour is unchanged.
- Rollback: `git revert` the merge commit. Nothing outside the repo changes.

## Out of scope
OIDC and Azure changes (D1). Dependabot or Renovate (request). Pinning the SQL Server image by digest, and `persist-credentials: false` on checkout. NuGet lock file. Bootstrap.

## Revisions
- Round 1: first draft.
