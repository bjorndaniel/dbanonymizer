---
id: BUG-002
name: Integration tests leak LocalDB databases
key: BUG-002-test-db-leak
type: BUG
phase: done  # intake | planning | plan-review | awaiting-approval | implementing | testing | review | done | needs-input | blocked | parked | cancelled | escalated
size: S  # S | M | L (PM estimate at intake; the plan's value once written)
security_sensitive: no
ui_facing: no  # yes: the item gets a UX review
plan_round: 2
impl_round: 3
worktree: .work/BUG-002-test-db-leak
branch: devagents/BUG-002-test-db-leak
base_branch: main
base_commit: 5cd9337d8101118cf49d0dcc73e77fd6f088cc39
blocked_by: none  # ID of the item this one waits for
---

# Status: BUG-002 Integration tests leak LocalDB databases

## Work packages
<!-- Copied from the plan once approved: WP, depends on, state (pending | running | done). -->
| WP | Depends on | State |
|----|-----------|-------|
| WP1 | none | done |

## Decisions
<!-- The user's answers to escalations. Every agent reads these as requirements.
     "D1 (2026-10-13): plan finding P2 (deadlocked: one table or two?) → planner is right: keep one table"
     "D2 (2026-10-13): Tommy (WP2) DISPUTE on C3 (rename API) → drop the finding, keep the name" -->
D1 (2026-11-27): approval gate → "Approve"
D2 (2026-11-27): Tommy QUESTION, the 156 leftover DBAnonymizerTests_* databases → "You clean-up": the PM runs the README one-time cleanup when no test runs are active
D3 (2026-11-27): QA Q4, the manual Ctrl+C check needs a person → "Add the safety net anyway": implement plan step 4 (cleanup on ProcessExit) without the check; the Tester tests it by killing a test process
D4 (2026-11-27): QA Q2/Q3, retry and failed-init cleanup untested → "Add the hook and tests": an internal test seam in the fixture (execute step and retry check), tests by the Tester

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
- 2026-11-27 21:00 Marian (planner) r1 fast/sonnet: dispatched
- 2026-11-27 21:01 Marian (planner) r1 fast/sonnet: PLAN WRITTEN — S, WP1; cause to be confirmed in step 1
- 2026-11-27 21:01 Elizebeth (plan-reviewer) r1 balanced/opus: dispatched
- 2026-11-27 21:05 Elizebeth (plan-reviewer) r1 balanced/opus: CHANGES_REQUESTED — P1, P2 major (concurrent runs deadlock cleanup; manual drop kills other runs), P3-P5 minor, P6 nit
- 2026-11-27 21:05 Marian (planner) r2 fast/sonnet: dispatched
- 2026-11-27 21:06 Marian (planner) r2 fast/sonnet: PLAN WRITTEN — P1-P6 accepted
- 2026-11-27 21:06 Elizebeth (plan-reviewer) r2 balanced/opus: dispatched
- 2026-11-27 21:07 Elizebeth (plan-reviewer) r2 balanced/opus: APPROVED — P1-P5 resolved; open minor P7, P8; nit P6
- 2026-11-27 21:07 Alan (PM): approval gate
- 2026-11-27 21:10 Alan (PM): user approved plan (D1); no file overlap with items in build; deps restored
- 2026-11-27 21:10 Tommy (implementer WP1) r1 light/haiku: dispatched
- 2026-11-27 21:15 Tommy (implementer WP1) r1 light/haiku: IMPLEMENTED — P7, P8 fixed; leak not reproduced (0 SQL errors), ProcessExit handler skipped; ESCALATION QUESTION leftovers + manual checks
- 2026-11-27 21:15 Alan (PM): manual checks go to Tester (plan Tests table); Docker check impossible here (no runtime), CI after merge covers AC2; leftover cleanup asked to user
- 2026-11-27 21:15 Joan (tester) r1 fast/sonnet: dispatched
- 2026-11-27 21:16 Alan (PM): user asked PM to clean up leftovers (D2); deferred until no test runs are active
- 2026-11-27 21:21 Joan (tester) r1 fast/sonnet: PASS — 145 passed, 3/3 breaks caught; E1.2 (Ctrl+C) and AC2 (Docker) not run, no environment
- 2026-11-27 21:21 Alan (PM): snapshot r1; dispatching Agnes, Gordon, Bruce
- 2026-11-27 21:22 Bruce (security-reviewer) r1 balanced/opus: APPROVED — nit S1 (README script: say dedicated test server)
- 2026-11-27 21:23 Gordon (code-reviewer) r1 balanced/opus: APPROVED — minor C1 (regression test leaks if CreateDatabaseAsync throws before try); nits C2 (README -E vs -U), C3
- 2026-11-27 21:26 Agnes (qa-reviewer) r1 balanced/opus: CHANGES_REQUESTED — Q1-Q4 major (failure paths untested, Ctrl+C check not run), Q5, Q6 minor
- 2026-11-27 21:26 Alan (PM): asked user about Q4 (Ctrl+C) and Q2/Q3 (test seam) (needs-input)
- 2026-11-27 21:26 Alan (PM): user decisions D3 (ProcessExit safety net), D4 (test seam)
- 2026-11-27 21:26 Tommy (implementer WP1) r2 light/haiku: dispatched — Q2/Q3 seam, Q4 step 4, Q5, Q6, code C2, C3, security S1
- 2026-11-27 21:28 Tommy (implementer WP1) r2 light/haiku: IMPLEMENTED — seam (Q2/Q3), ProcessExit handler (Q4, D3), Q5, Q6, C2, C3, S1
- 2026-11-27 21:28 Joan (tester) r2 fast/sonnet: dispatched — tests for Q1-Q4, C1
- 2026-11-27 21:32 Joan (tester) r2 fast/sonnet: PASS — 7 tests added (Q1-Q4, C1), 152 passed, 6/6 breaks caught; Q5 skip path untestable (no SqlException ctor)
- 2026-11-27 21:32 Alan (PM): snapshot r2
- 2026-11-27 21:33 Agnes (qa-reviewer) r2, Gordon (code-reviewer) r2 balanced/opus: dispatched; security later
- 2026-11-27 21:35 Gordon (code-reviewer) r2 balanced/opus: APPROVED — C1-C3 fixed; minor C4 (child helper test passes as empty Fact), C5 (skip-path drop may double timeout); nits C6, C7; CI Linux risk for child-process test noted
- 2026-11-27 21:37 Agnes (qa-reviewer) r2 balanced/opus: CHANGES_REQUESTED — Q1-Q6 resolved; Q7 major (skip-path cleanup untested), Q8-Q10 minor
- 2026-11-27 21:37 Alan (PM): round 3 — Q8, code C5 to implementer (light); Q7, Q8 test, Q10/C4, C6, C7 to tester
- 2026-11-27 21:37 Tommy (implementer WP1) r3 light/haiku: dispatched
- 2026-11-27 21:38 Tommy (implementer WP1) r3 light/haiku: IMPLEMENTED — Q8 (predicate internal static); C5 not changed, reasoning in WP1.md (treated as disputed, Gordon re-reviews)
- 2026-11-27 21:38 Joan (tester) r3 fast/sonnet: dispatched — Q7, Q8, Q10, C4, C6, C7
- 2026-11-27 21:40 Joan (tester) r3 fast/sonnet: PASS — tests for Q7, Q8; Q10/C4, C6, C7 fixed; 153 passed, 2/2 breaks caught
- 2026-11-27 21:40 Alan (PM): snapshot r3
- 2026-11-27 21:41 Alan (PM): rerun r3 — QA runs, code skipped (only tests changed; C5 stays open minor), security later
- 2026-11-27 21:41 Agnes (qa-reviewer) r3 balanced/opus: dispatched
- 2026-11-27 21:44 Agnes (qa-reviewer) r3 balanced/opus: APPROVED — Q7, Q10 resolved; minor Q8 (positive retry case untested), Q9, Q11 open
- 2026-11-27 21:45 Bruce (security-reviewer) r3 balanced/opus: APPROVED — final check, nits only
- 2026-11-27 21:45 Alan (PM): snapshot check clean (only TRACKER.md); all reviews APPROVED; open minors Q8, Q9, Q11 (QA), C5 (code, declined by implementer); committed
