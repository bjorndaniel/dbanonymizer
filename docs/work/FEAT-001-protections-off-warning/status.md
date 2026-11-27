---
id: FEAT-001
name: Warning when hosted protections are off
key: FEAT-001-protections-off-warning
type: FEAT
phase: done  # intake | planning | plan-review | awaiting-approval | implementing | testing | review | done | needs-input | blocked | parked | cancelled | escalated
size: M  # S | M | L (PM estimate at intake; the plan's value once written)
security_sensitive: yes
ui_facing: yes  # yes: the item gets a UX review
plan_round: 1
impl_round: 2
worktree: .work/FEAT-001-protections-off-warning
branch: devagents/FEAT-001-protections-off-warning
base_branch: main
base_commit: 5cd9337d8101118cf49d0dcc73e77fd6f088cc39
blocked_by: none  # ID of the item this one waits for
---

# Status: FEAT-001 Warning when hosted protections are off

## Work packages
<!-- Copied from the plan once approved: WP, depends on, state (pending | running | done). -->
| WP | Depends on | State |
|----|-----------|-------|
| WP1 | none | done |

## Decisions
<!-- The user's answers to escalations. Every agent reads these as requirements.
     "D1 (2026-10-13): plan finding P2 (deadlocked: one table or two?) → planner is right: keep one table"
     "D2 (2026-10-13): Tommy (WP2) DISPUTE on C3 (rename API) → drop the finding, keep the name" -->
D1 (2026-11-27): how to tell hosted from self-hosted at startup? → "Warn only": no startup failure; show a warning when protections are off outside Development
D2 (2026-11-27): allow service-principal sign-in on the hosted instance (T3)? → "Verify first, then decide": the planner checks whether SqlClient/MSAL validates the STS URL a server supplies; if not, disallow it when RestrictConnections is on
D3 (2026-11-27): approval gate → "Approve"
D4 (2026-11-27): README.md shared with BUG-002 (different sections) → "Build in parallel"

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
- 2026-11-27 21:06 Marian (planner) r1 balanced/opus: PLAN WRITTEN — M, WP1; SP sign-in found unsupported in this build (no Extensions.Azure package)
- 2026-11-27 21:06 Elizebeth (plan-reviewer) r1 balanced/opus: dispatched
- 2026-11-27 21:11 Elizebeth (plan-reviewer) r1 balanced/opus: APPROVED — open minor P1 (<=0 limits), P2 (SP message wording), P3 (size); nit P4
- 2026-11-27 21:11 Alan (PM): approval gate
- 2026-11-27 21:12 Alan (PM): user approved plan (D3); README overlap with BUG-002, build in parallel (D4); deps restored
- 2026-11-27 21:12 Tommy (implementer WP1) r1 fast/sonnet: dispatched
- 2026-11-27 21:15 Tommy (implementer WP1) r1 fast/sonnet: IMPLEMENTED — P1, P2, P4 fixed; small deviations (async disposal in test, theory dropped)
- 2026-11-27 21:15 Joan (tester) r1 fast/sonnet: dispatched
- 2026-11-27 21:18 Joan (tester) r1 fast/sonnet: PASS — 4/4 ACs, 159 passed; 1 test added (break B4 survived first), 5/5 breaks caught
- 2026-11-27 21:18 Alan (PM): snapshot r1; dispatching Agnes, Gordon, Bruce, Mavis
- 2026-11-27 21:19 Bruce (security-reviewer) r1 deep/opus: APPROVED — nits S1 (banner discloses which protections are off, per D1), S2 (Development on host)
- 2026-11-27 21:19 Gordon (code-reviewer) r1 balanced/opus: APPROVED — minor C1 (CG38 collection expression), C2 (stale T4 line refs); nits C3, C4
- 2026-11-27 21:19 Mavis (ux-reviewer) r1 balanced/opus: APPROVED — minor U1 (RestrictConnections copy unclear), nit U2; running app not seen (no Playwright this session; preview forces Development)
- 2026-11-27 21:21 Agnes (qa-reviewer) r1 balanced/opus: CHANGES_REQUESTED — Q1, Q2 major (untested boundaries: limit 1, Staging), Q3, Q4 minor
- 2026-11-27 21:21 Alan (PM): round 2 — production/doc findings C1, C2/Q4, U1 to implementer (mechanical, light); test findings Q1-Q3 to tester
- 2026-11-27 21:21 Tommy (implementer WP1) r2 light/haiku: dispatched
- 2026-11-27 21:22 Tommy (implementer WP1) r2 light/haiku: IMPLEMENTED — C1, C2/Q4, U1 fixed
- 2026-11-27 21:22 Joan (tester) r2 fast/sonnet: dispatched — tests for Q1-Q3
- 2026-11-27 21:23 Joan (tester) r2 fast/sonnet: PASS — 4 test cases for Q1-Q3, 163 passed, 4/4 QA breaks caught
- 2026-11-27 21:23 Alan (PM): snapshot r2; rerun: QA, code, UX run; security later
- 2026-11-27 21:23 Agnes (qa-reviewer) r2, Gordon (code-reviewer) r2, Mavis (ux-reviewer) r2 balanced/opus: dispatched
- 2026-11-27 21:24 Mavis (ux-reviewer) r2 balanced/opus: APPROVED — U1 fixed, no findings
- 2026-11-27 21:24 Gordon (code-reviewer) r2 balanced/opus: APPROVED — C1, C2 fixed, no findings
- 2026-11-27 21:25 Agnes (qa-reviewer) r2 balanced/opus: APPROVED — Q1-Q4 resolved, 5/5 breaks caught
- 2026-11-27 21:25 Bruce (security-reviewer) r2 deep/opus: dispatched — final check
- 2026-11-27 21:26 Bruce (security-reviewer) r2 deep/opus: APPROVED — final check, nits only
- 2026-11-27 21:27 Alan (PM): snapshot check clean (only TRACKER.md); all reviews APPROVED round 2; committed
