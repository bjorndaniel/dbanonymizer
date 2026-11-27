---
id: CHORE-003
name: Security model
key: CHORE-003-security-model
type: CHORE
phase: done  # intake | planning | plan-review | awaiting-approval | implementing | testing | review | done | needs-input | blocked | parked | cancelled | escalated
size: S  # S | M | L (PM estimate at intake; the plan's value once written)
security_sensitive: yes
ui_facing: no  # yes: the item gets a UX review
plan_round: 0
impl_round: 0
worktree: .work/CHORE-003-security-model
branch: devagents/CHORE-003-security-model
base_branch: main
base_commit: fc17ab97758298b3f90b359580283d479d7f9e73
blocked_by: none  # ID of the item this one waits for
---

# Status: CHORE-003 Security model

## Work packages
<!-- Copied from the plan once approved: WP, depends on, state (pending | running | done). -->

## Decisions
<!-- The user's answers to escalations. Every agent reads these as requirements. -->
D1 (2026-11-27): Security model inputs (README: public hosted Azure Web App, anonymous users, user-typed SQL Server connection strings, app writes to their DB; sensitive = credentials + DB data; protections RestrictConnections, DNS-rebinding pin, run/row limits, CSP) — anything to add? → "That's the picture": draft from code + README, unknowns marked open
D2 (2026-11-27): approve the security model draft, its 5 open questions kept open for later items? → "Approve, keep open"

## Accepted risks
<!-- Security findings the user explicitly accepted. "S2 (medium): ... — accepted by user on YYYY-MM-DD" -->
none

## Log
<!-- One line per dispatch, transition, escalation or failure, newest last, with the
     team member's name, role, round, tier and model. Tokens and cost are in usage.md. -->
- 2026-11-27 20:11 Maya (PM): created (intake)
- 2026-11-27 20:16 Maya (PM): user answered intake questions (D1)
- 2026-11-27 20:16 Vera (security-reviewer) r1 deep/opus: dispatched — draft the security model
- 2026-11-27 20:23 Bruce (security-reviewer) r1 deep/opus: draft written, saved to docs/security-model.md; 5 open questions
- 2026-11-27 20:23 Alan (PM): showing draft to user (needs-input)
- 2026-11-27 20:28 Alan (PM): user approved (D2); committed docs/security-model.md
