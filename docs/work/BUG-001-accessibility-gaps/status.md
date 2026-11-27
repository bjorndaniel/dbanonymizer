---
id: BUG-001
name: Accessibility gaps on the main page
key: BUG-001-accessibility-gaps
type: BUG
phase: done  # intake | planning | plan-review | awaiting-approval | implementing | testing | review | done | needs-input | blocked | parked | cancelled | escalated
size: M  # S | M | L (PM estimate at intake; the plan's value once written)
security_sensitive: no
ui_facing: yes  # yes: the item gets a UX review
plan_round: 1
impl_round: 3
worktree: .work/BUG-001-accessibility-gaps
branch: devagents/BUG-001-accessibility-gaps
base_branch: main
base_commit: 5cd9337d8101118cf49d0dcc73e77fd6f088cc39
blocked_by: none  # ID of the item this one waits for
---

# Status: BUG-001 Accessibility gaps on the main page

## Work packages
<!-- Copied from the plan once approved: WP, depends on, state (pending | running | done). -->
| WP | Depends on | State |
|----|-----------|-------|
| WP1 | none | done |

## Decisions
<!-- The user's answers to escalations. Every agent reads these as requirements.
     "D1 (2026-10-13): plan finding P2 (deadlocked: one table or two?) → planner is right: keep one table"
     "D2 (2026-10-13): Tommy (WP2) DISPUTE on C3 (rename API) → drop the finding, keep the name" -->
D1 (2026-11-27): colour of the "Add values to keep" button (now btn-danger)? → "btn-secondary"
D2 (2026-11-27): approval gate → "Approve with extras" (btn-primary/btn-success, dimmed columns, JSON viewer colours included)
D3 (2026-11-27): Index.razor/IndexPageTests.cs shared with CHORE-006 → "BUG-001 now, CHORE-006 after" (CHORE-006 stacks on BUG-001 branch); README/ux-guidelines shared with FEAT-001 and BUG-002 in different sections, built in parallel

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
- 2026-11-27 21:06 Marian (planner) r1 balanced/opus: PLAN WRITTEN — M, WP1; AC3 goes beyond K4 (btn-primary/success, dimmed columns, JSON viewer)
- 2026-11-27 21:06 Elizebeth (plan-reviewer) r1 balanced/opus: dispatched
- 2026-11-27 21:12 Elizebeth (plan-reviewer) r1 balanced/opus: APPROVED — open minor P1-P6, nit P7
- 2026-11-27 21:12 Alan (PM): approval gate
- 2026-11-27 21:13 Alan (PM): user approved plan with extras (D2); order vs CHORE-006 (D3); deps restored
- 2026-11-27 21:13 Tommy (implementer WP1) r1 fast/sonnet: dispatched
- 2026-11-27 21:16 Tommy (implementer WP1) r1 fast/sonnet: IMPLEMENTED — P1-P5, P7 addressed; JSON tints nudged lighter
- 2026-11-27 21:16 Joan (tester) r1 fast/sonnet: dispatched
- 2026-11-27 21:18 Joan (tester) r1 fast/sonnet: PASS — 6/6 ACs, 174 passed, 7/7 breaks caught; format diffs are the CG81-allowed ones
- 2026-11-27 21:18 Alan (PM): snapshot r1; dispatching Agnes, Gordon, Mavis; Bruce when a slot frees (8-agent ceiling)
- 2026-11-27 21:19 Bruce (security-reviewer) r1 balanced/opus: dispatched
- 2026-11-27 21:19 Bruce (security-reviewer) r1 balanced/opus: APPROVED — no findings
- 2026-11-27 21:20 Gordon (code-reviewer) r1 balanced/opus: APPROVED — minor C1 (hover beats disabled on btn-primary/success), C2 (JSON preview text always visible); nits C3, C4
- 2026-11-27 21:21 Mavis (ux-reviewer) r1 balanced/opus: APPROVED — minor U1 (same as code C1), U2 (focus lost after Remove last row); nits U3-U5; manual keyboard checks not done (no Playwright)
- 2026-11-27 21:22 Agnes (qa-reviewer) r1 balanced/opus: CHANGES_REQUESTED — Q1 major (button state contrast untested), Q2-Q5 minor
- 2026-11-27 21:22 Alan (PM): round 2 — code findings C1/Q2/U1, C2, C3, U2, U3 to implementer; test findings Q1, Q3-Q5 to tester
- 2026-11-27 21:22 Tommy (implementer WP1) r2 fast/sonnet: dispatched
- 2026-11-27 21:24 Tommy (implementer WP1) r2 fast/sonnet: IMPLEMENTED — C1, C2, C3, Q2, U1, U2, U3 fixed; 176 tests
- 2026-11-27 21:24 Joan (tester) r2 fast/sonnet: dispatched — tests for Q1, Q3-Q5
- 2026-11-27 21:27 Joan (tester) r2 fast/sonnet: PASS — 183 passed, tests for Q1, Q3-Q5, 4/4 breaks caught
- 2026-11-27 21:27 Alan (PM): snapshot r2; rerun: QA, code, UX run; security later
- 2026-11-27 21:27 Agnes (qa-reviewer) r2, Gordon (code-reviewer) r2, Mavis (ux-reviewer) r2 balanced/opus: dispatched
- 2026-11-27 21:28 Gordon (code-reviewer) r2 balanced/opus: APPROVED — C1-C3 fixed; nit C5
- 2026-11-27 21:28 Mavis (ux-reviewer) r2 balanced/opus: CHANGES_REQUESTED — U1-U3 resolved; U6 major (C2 fix dropped opacity override on empty JSON children, ~2.7:1)
- 2026-11-27 21:28 Alan (PM): waiting for Agnes r2 before round 3 (last allowed build round)
- 2026-11-27 21:29 Agnes (qa-reviewer) r2 balanced/opus: APPROVED — Q1-Q5 resolved; minor Q6 (focus target untested, B11/B12 survived)
- 2026-11-27 21:29 Alan (PM): round 3 (last allowed) — U6 to implementer (mechanical, light); Q6 and a U6 selector test to tester
- 2026-11-27 21:29 Tommy (implementer WP1) r3 light/haiku: dispatched
- 2026-11-27 21:30 Tommy (implementer WP1) r3 light/haiku: IMPLEMENTED — U6 fixed, selector asserted in StylesheetTests
- 2026-11-27 21:30 Joan (tester) r3 fast/sonnet: dispatched — test for Q6, full run
- 2026-11-27 21:33 Joan (tester) r3 fast/sonnet: PASS — 4 focus-target tests (Q6), 186 passed, 3/3 breaks caught
- 2026-11-27 21:33 Alan (PM): snapshot r3
- 2026-11-27 21:33 Agnes (qa-reviewer) r3, Gordon (code-reviewer) r3, Mavis (ux-reviewer) r3 balanced/opus: dispatched; security later
- 2026-11-27 21:34 Mavis (ux-reviewer) r3 balanced/opus: APPROVED — U6 resolved; manual browser checks still not done (no Playwright)
- 2026-11-27 21:34 Gordon (code-reviewer) r3 balanced/opus: APPROVED — nits C6, C7 only
- 2026-11-27 21:35 Agnes (qa-reviewer) r3 balanced/opus: APPROVED — Q6 resolved, 3/3 breaks caught
- 2026-11-27 21:35 Bruce (security-reviewer) r3 balanced/opus: APPROVED — final check, no findings
- 2026-11-27 21:35 Alan (PM): snapshot check clean (only TRACKER.md); all reviews APPROVED round 3; committed
