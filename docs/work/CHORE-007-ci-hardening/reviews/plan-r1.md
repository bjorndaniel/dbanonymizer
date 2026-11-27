VERDICT: APPROVED

# Plan review: CHORE-007 CI hardening, round 1

**Reviewed:** plan
**Reviewer:** Elizebeth (plan-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| P1 | minor | Tests, row AC1/E1.1 | The regex uses `\w`, `\d` and `\s`. POSIX `grep -E` does not support `\d`, so a tester running plain `grep -E` gets a false failure or a false pass. | Say that the check runs with `grep -P` or Python `re`. Alternatively, write the regex with `[0-9]`, `[A-Za-z0-9_.-]` and `[[:space:]]`. |
| P2 | nit | plan.md overall | The plan is 7.6 KB, against a budget of about 4 KB for S. The Summary repeats the Security considerations and the Risks sections. | No change needed this round. Keep later revisions short. |

## Attacks the plan survived
- **SHAs:** I ran `git ls-remote` on all five actions (2026-11-27). Each pinned SHA equals the commit its major tag points to and the full version in its comment. That covers checkout v4 and v4.4.0 (`11d5960a…`), setup-dotnet v4 and v4.3.1 (`67a3573c…`), upload-artifact v4 and v4.6.2 (`ea165f8d…`), and download-artifact v4 and v4.3.0 (`d3f86a10…`). For webapps-deploy, `v3^{}` and v3.0.8 are both `02a81bea…`; the plan correctly avoids the annotated tag object `b686016b…`. E1.2 holds.
- **A step failing with 403 under `contents: read`:**
  - checkout only needs to read contents.
  - setup-dotnet uses no token here.
  - upload-artifact and download-artifact v4 in the same run use `ACTIONS_RUNTIME_TOKEN`, not `GITHUB_TOKEN`.
  - The `environment: Production` deployment record is created by GitHub itself, not through the job token.
  - The publish-profile deploy needs no token scope.
  - Azure's own generated publish-profile workflows use the same `contents: read`.

  None of these needs job-level permissions, so AC2 is met as written.
- **Triggers and YAML:** the plan changes neither the `on:` nor `jobs:` structure. The PyYAML check accounts for `on` being read as `True` and for `workflow_dispatch:` being read as `None`.
- **The diff check:** the header comments at lines 1-2 contain no `uses:`, so the line-by-line check sees exactly the five `uses:` lines plus the new block.
- **AC3 not provable before merge:** the plan admits this and puts a manual check on the user after merge. The pinned SHAs equal today's tags, so behaviour does not change. Rollback is a revert.
- **Documents:**
  - TB6 (line 43) and T19 (line 68) in `docs/security-model.md` quote the exact gap text that step 4 replaces. OIDC (open question 5) and the other gaps are kept, and T19 stays `partly`.
  - `docs/architecture.md` A7 and the CI row of `docs/coding-guidelines.md` do not mention tags or permissions, so neither needs an update.
- **Scope:** the plan respects D1 (no OIDC, no Azure changes) and the request's "no Dependabot". It does not pin the image digest or set `persist-credentials`.
- **Classification:** S (one workflow file and one document, about 20 lines) and Security-sensitive `yes` (CI/CD) are correct, and the single work package is right.

## Checked and fine
- `.github/workflows/main_anonymizer.yml`: five `uses:` lines (31, 34, 50, 64, 70) and no existing `permissions:` block.
- The worktree is clean against `base_commit` apart from the item folder and `TRACKER.md`.
- The plan adds no dependency. PyYAML is used only by the tester as a tool, not added to the project.
