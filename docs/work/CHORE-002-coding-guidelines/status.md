---
id: CHORE-002
name: Coding guidelines
key: CHORE-002-coding-guidelines
type: CHORE
phase: done  # intake | planning | plan-review | awaiting-approval | implementing | testing | review | done | needs-input | blocked | parked | cancelled | escalated
size: S  # S | M | L (PM estimate at intake; the plan's value once written)
security_sensitive: no
ui_facing: no  # yes: the item gets a UX review
plan_round: 0
impl_round: 0
worktree: .work/CHORE-002-coding-guidelines
branch: devagents/CHORE-002-coding-guidelines
base_branch: main
base_commit: fc17ab97758298b3f90b359580283d479d7f9e73
blocked_by: none  # ID of the item this one waits for
---

# Status: CHORE-002 Coding guidelines

## Work packages
<!-- Copied from the plan once approved: WP, depends on, state (pending | running | done). -->

## Decisions
<!-- The user's answers to escalations. Every agent reads these as requirements. -->
D1 (2026-11-27): make dotnet format a gate? → "Gate, local check": move .editorconfig to root (root=true, [*], file-scoped ns), fix 2 diffs, dotnet format --verify-no-changes as the check (implemented in a later item)
D2 (2026-11-27): server-side logging? → "No server logging": keep current state; connection strings, passwords, DB values never in messages/logs/configs (must)
D3 (2026-11-27): Async suffix rule? → "Rename existing too": separate chore renames the 5 AnonymizerService methods and enforces it in .editorconfig
D4 (2026-11-27): types per file and namespace style? → "Owner file + file-scoped"
D5 (2026-11-27): collection idioms in new code? → "Collection expressions": C# 12 [] in all new code
D6 (2026-11-27): other areas and must/should levels as proposed? → "Accept as proposed"
D7 (2026-11-27): approve docs/coding-guidelines.md? → "Approve"

## Accepted risks
<!-- Security findings the user explicitly accepted. "S2 (medium): ... — accepted by user on YYYY-MM-DD" -->
none

## Log
<!-- One line per dispatch, transition, escalation or failure, newest last, with the
     team member's name, role, round, tier and model. Tokens and cost are in usage.md. -->
- 2026-11-27 20:11 Maya (PM): created (intake)
- 2026-11-27 20:11 Omar (code-reviewer) r1 balanced/opus: dispatched — propose the coding guidelines
- 2026-11-27 20:17 Omar (code-reviewer) r1 balanced/opus: proposal saved to coding-guidelines-proposal.md, 5 questions
- 2026-11-27 20:17 Maya (PM): grilling user (needs-input)
- 2026-11-27 20:23 Alan (PM): user answered formatter (D1) and logging (D2)
- 2026-11-27 20:26 Alan (PM): user answered remaining questions (D3-D6)
- 2026-11-27 20:26 Gordon (code-reviewer) r1 balanced/opus: dispatched — write the coding guidelines
- 2026-11-27 20:29 Gordon (code-reviewer) r1 balanced/opus: WRITTEN — saved to docs/coding-guidelines.md (CG1-CG82)
- 2026-11-27 20:29 Alan (PM): showing summary to user (needs-input)
- 2026-11-27 20:31 Alan (PM): user approved (D7); committed docs/coding-guidelines.md
