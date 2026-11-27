---
id: CHORE-007
name: CI hardening
key: CHORE-007-ci-hardening
type: CHORE
phase: done  # intake | planning | plan-review | awaiting-approval | implementing | testing | review | done | needs-input | blocked | parked | cancelled | escalated
size: S  # S | M | L (PM estimate at intake; the plan's value once written)
security_sensitive: yes
ui_facing: no  # yes: the item gets a UX review
plan_round: 1
impl_round: 1
worktree: .work/CHORE-007-ci-hardening
branch: devagents/CHORE-007-ci-hardening
base_branch: main
base_commit: 5cd9337d8101118cf49d0dcc73e77fd6f088cc39
blocked_by: none  # ID of the item this one waits for
---

# Status: CHORE-007 CI hardening

## Work packages
<!-- Copied from the plan once approved: WP, depends on, state (pending | running | done). -->
| WP | Depends on | State |
|----|-----------|-------|
| WP1 | none | done |

## Decisions
<!-- The user's answers to escalations. Every agent reads these as requirements.
     "D1 (2026-10-13): plan finding P2 (deadlocked: one table or two?) → planner is right: keep one table"
     "D2 (2026-10-13): Tommy (WP2) DISPUTE on C3 (rename API) → drop the finding, keep the name" -->
D1 (2026-11-27): include the move from publish profile to OIDC? → "SHA pins + permissions only": no Azure changes, OIDC later
D2 (2026-11-27): approval gate → "Approve"

## Accepted risks
<!-- Security findings the user explicitly accepted. "S2 (medium): ... — accepted by user on YYYY-MM-DD" -->
none

## Log
<!-- One line per dispatch, transition, escalation or failure, newest last, with the
     team member's name, role, round, tier and model. Tokens and cost are in usage.md. E.g.
     "- 2026-10-13 11:05 Marian (planner) r2 balanced/opus: PLAN WRITTEN — P1 accepted, P2 disputed"
     "- 2026-10-13 11:12 Elizebeth (plan-reviewer) r2 balanced/opus: CHANGES_REQUESTED — P1 resolved, P2 maintained"
     "- 2026-10-13 11:20 Marian (planner) r3 balanced/opus: PLAN WRITTEN — P2 deadlocked"
     "- 2026-10-13 11:31 Alan (PM): tie-break P2 → planner is right (D1)"
     "- 2026-10-13 14:20 Tommy (implementer WP1) r1 balanced/opus: IMPLEMENTED"
     "- 2026-10-13 14:41 Joan (tester) r1 balanced/opus: ESCALATION BLOCKED — needs Docker for integration tests"
     "- 2026-10-13 14:43 Alan (PM): asked user (needs-input)" -->
- 2026-11-27 21:00 Alan (PM): created (intake)
- 2026-11-27 21:00 Marian (planner) r1 balanced/opus: dispatched
- 2026-11-27 21:03 Marian (planner) r1 balanced/opus: PLAN WRITTEN — S, WP1, SHA pins + permissions
- 2026-11-27 21:03 Elizebeth (plan-reviewer) r1 balanced/opus: dispatched
- 2026-11-27 21:04 Elizebeth (plan-reviewer) r1 balanced/opus: APPROVED — open minor P1 (regex portability), nit P2
- 2026-11-27 21:04 Alan (PM): approval gate
- 2026-11-27 21:05 Alan (PM): user approved plan (D2); no file overlap with CHORE-005; deps restored
- 2026-11-27 21:05 Tommy (implementer WP1) r1 light/haiku: dispatched
- 2026-11-27 21:06 Tommy (implementer WP1) r1 light/haiku: IMPLEMENTED — P1 addressed, no deviations
- 2026-11-27 21:06 Joan (tester) r1 fast/sonnet: dispatched
- 2026-11-27 21:07 Joan (tester) r1 fast/sonnet: PASS — 4/4 ACs (AC3 live run after merge), static checks
- 2026-11-27 21:07 Alan (PM): snapshot r1; dispatching Agnes, Gordon, Bruce
- 2026-11-27 21:11 Gordon (code-reviewer) r1 balanced/opus: APPROVED — no findings
- 2026-11-27 21:11 Bruce (security-reviewer) r1 deep/opus: APPROVED — nits S1 (persist-credentials), S2 (unpinned image/sdk)
- 2026-11-27 21:11 Agnes (qa-reviewer) r1 balanced/opus: APPROVED — 5/5 breaks caught; nit Q1
- 2026-11-27 21:11 Alan (PM): snapshot check clean (only TRACKER.md); committed
