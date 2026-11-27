VERDICT: APPROVED

# Code review: CHORE-007 CI hardening, round 1

**Reviewer:** Gordon (code-reviewer)
**Scope:** whole change (WP1). I left out `docs/work/` (the item records and the tracker row).
**Files reviewed:** `.github/workflows/main_anonymizer.yml`, `docs/security-model.md`

## Summary
The change does what the plan says and nothing more. It pins the five `uses:` lines to commit SHAs with the version in a comment, and adds one top-level `permissions: contents: read` block between `on:` and `jobs:`. No job-level permissions were added. The triggers, service container, env, step commands, environment and secret are unchanged. The TB6 and T19 updates in the security model are accurate. They keep the OIDC, NuGet lock file, Bootstrap and `Production` environment gaps, add the gap that pins are updated by hand, and include the "Last updated" line and a Revisions entry.

## What I checked myself
- **SHAs.** I ran `git ls-remote --tags` against each upstream repo:
  - checkout v4 = v4.4.0 = `11d5960a…`
  - setup-dotnet v4 = v4.3.1 = `67a3573c…`
  - upload-artifact v4 = v4.6.2 = `ea165f8d…`
  - download-artifact v4 = v4.3.0 = `d3f86a10…`
  - webapps-deploy: `v3^{}` = v3.0.8 = `02a81bea…`. The pin uses the commit, not the annotated tag object `b686016b…`.

  So the behaviour is the same as the current major tags.
- **Permissions.** `contents: read` is enough for these steps:
  - checkout only reads the repo.
  - upload-artifact and download-artifact v4 authenticate with the runtime token, which the `permissions` block does not govern.
  - the deploy authenticates with the publish profile.

  Nothing in the workflow uses a write scope or `id-token`, so no step loses a scope it needs.
- **Line endings.** Both the base and the new workflow file are stored with LF. The CRLF warning comes from the local autocrlf setting, not from the change.

## Findings
None.

## Acceptance criteria
| AC | Met? | Evidence |
|----|------|----------|
| AC1 | yes | `.github/workflows/main_anonymizer.yml:34,37,53,67,73`, SHAs checked against upstream |
| AC2 | yes | `.github/workflows/main_anonymizer.yml:12-13`, no job-level `permissions` |
| AC3 | yes (static) | Only the five `uses:` lines and the permissions block differ from the base. The proof from a live run on `main` comes after merge, as the plan says. |
| AC4 | yes | `docs/security-model.md:43,68,89` |

## Notes for the PM
- The brief held only the template fields and the task, so there was nothing to ignore.
- File paths:
  - C:\Projects\bjorndaniel\dbanonymizer\.work\CHORE-007-ci-hardening\.github\workflows\main_anonymizer.yml
  - C:\Projects\bjorndaniel\dbanonymizer\.work\CHORE-007-ci-hardening\docs\security-model.md
