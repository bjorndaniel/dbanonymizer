# Implementation: CHORE-007 CI hardening — WP1

## Round 1
**Plan steps covered:** WP1 steps 1, 2, 3, 4
**Addresses findings:** n/a (round 1; plan finding P1 addressed below, P2 needs no change)
**Disputes findings:** none

### Files changed
| File | Change |
|------|--------|
| `.github/workflows/main_anonymizer.yml` | modified — five `uses:` lines pinned to SHAs with version comments; top-level `permissions: contents: read` added before `jobs:` |
| `docs/security-model.md` | modified — TB6 and T19 controls and gaps, "Last updated", Revisions line |
| `docs/work/CHORE-007-ci-hardening/implementation/WP1.md` | added — these notes |

### Deviations from plan
- Step 1 SHAs: all five match the plan's values on re-check (2026-11-27). No tag moved.
- Plan finding P1 (regex portability): the Tester check should use the POSIX-safe form `^ *(- )?uses: [A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+@[0-9a-f]{40} # v[0-9]+\.[0-9]+\.[0-9]+$` with `grep -E` (no `\w`, `\d`, `\s`). I ran it with `grep -nE`: 5 matches; a second grep for `uses:` lines without a SHA and version comment returned none.
- Formatter: the repo has no prettier or other formatter config (no `package.json`, no prettier file), so no format step was run.

### Findings with no change, and disputed findings
none

### Minor findings not fixed
none

### Commands run
- `git ls-remote --tags https://github.com/<owner>/<repo>.git` for the five actions: each major tag and version tag equals the pinned SHA; `azure/webapps-deploy` `v3^{}` = `02a81bea…`.
- `python -c "import yaml; …"` on the workflow: parses; `permissions == {'contents': 'read'}`; triggers `{'push': {'branches': ['main']}, 'workflow_dispatch': None}`; no job-level `permissions`.
- `grep -nE` pin regex: 5 matches; no unpinned `uses:` lines.
- `git diff -- .github/`: only the five `uses:` lines and the added block change.
