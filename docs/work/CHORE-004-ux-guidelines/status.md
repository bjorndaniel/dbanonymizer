---
id: CHORE-004
name: UX guidelines
key: CHORE-004-ux-guidelines
type: CHORE
phase: done  # intake | planning | plan-review | awaiting-approval | implementing | testing | review | done | needs-input | blocked | parked | cancelled | escalated
size: S  # S | M | L (PM estimate at intake; the plan's value once written)
security_sensitive: no
ui_facing: yes  # yes: the item gets a UX review
plan_round: 0
impl_round: 0
worktree: .work/CHORE-004-ux-guidelines
branch: devagents/CHORE-004-ux-guidelines
base_branch: main
base_commit: fc17ab97758298b3f90b359580283d479d7f9e73
blocked_by: none  # ID of the item this one waits for
---

# Status: CHORE-004 UX guidelines

## Work packages
<!-- Copied from the plan once approved: WP, depends on, state (pending | running | done). -->

## Decisions
<!-- The user's answers to escalations. Every agent reads these as requirements. -->
D1 (2026-11-27): No design docs found. Use defaults (desktop browsers, keep current Blazor look, WCAG 2.2 AA, English) and set up UX preview? → "Defaults + preview"
D2 (2026-11-27): dark theme only, no light mode (UX10)? → "Dark only"
D3 (2026-11-27): known gaps in the existing UI (keyboard, accessible names, contrast, red Add-values-to-keep button, width below 1200px)? → "Separate item later": approve guidelines with the gaps as known issues, fix in a later item; minimum supported width 1280px
D4 (2026-11-27): approve docs/ux-guidelines.md? → "Approve"

## Accepted risks
<!-- Security findings the user explicitly accepted. "S2 (medium): ... — accepted by user on YYYY-MM-DD" -->
none

## Log
<!-- One line per dispatch, transition, escalation or failure, newest last, with the
     team member's name, role, round, tier and model. Tokens and cost are in usage.md. -->
- 2026-11-27 20:11 Maya (PM): created (intake)
- 2026-11-27 20:17 Maya (PM): user answered intake (D1); UX preview set up in main checkout (preview --set, --playwright)
- 2026-11-27 20:17 Nora (ux-reviewer) r1 balanced/opus: dispatched — draft the UX guidelines
- 2026-11-27 20:23 Mavis (ux-reviewer) r1 balanced/opus: draft written, saved to docs/ux-guidelines.md; 5 open questions
- 2026-11-27 20:23 Alan (PM): showing draft to user (needs-input)
- 2026-11-27 20:29 Alan (PM): user decisions D2, D3
- 2026-11-27 20:29 Mavis (ux-reviewer) r1 balanced/opus: REVISED — known issues K1-K8, saved to docs/ux-guidelines.md
- 2026-11-27 20:31 Alan (PM): user approved (D4); committed docs/ux-guidelines.md
