# Request: BUG-001 Accessibility gaps on the main page

**ID:** BUG-001  **Type:** BUG
**Requested by:** user, 2026-11-27

## What the user asked for
Follow-up of CHORE-004 (its D3): fix the known issues K1-K7 in `docs/ux-guidelines.md`.

## Problem / motivation
See the referenced project documents.

## Acceptance criteria
- [ ] AC1: every clickable element on the main page and in the values-to-keep dialog is a `<button>` or `<a href>`, reachable with Tab and operable with Enter/Space (K1, UX31)
  - E1.1: Tab to a table row in Tables, press Enter → the table is selected, as a click does (docs/ux-guidelines.md K1)
  - E1.2: the add and remove icons in the values-to-keep dialog work by keyboard (K1)
- [ ] AC2: every icon-only button has an `aria-label` and `title` matching its help text; inputs have unique labels; `label for="replaceType"` points to a real element; the dead question-mark icons are removed or do something (K2, K3, UX32)
  - E2.1: the two filter inputs have different accessible names (K3)
- [ ] AC3: all text meets 4.5:1 contrast against the lightest background behind it (K4, UX33)
  - E3.1: footer text, `.text-muted-app`, `.column-type`, the Save dialog error, `.row-selected` and `#blazor-error-ui` each reach 4.5:1 (K4)
- [ ] AC4: "Add values to keep" uses `btn-secondary` (K5, D1)
- [ ] AC5: the selected entry in the Selected panel is visibly marked `.row-selected` and not by colour alone (K6, UX34)
- [ ] AC6: the loader animation stops under `prefers-reduced-motion: reduce` (K7, UX35)

## Questions
- Q1 → D1

## Project context
- `docs/architecture.md`: A1-A23, the stack and patterns as the code is (Blazor Server monolith, SqlClient set-based SQL, xunit.v3 on MTP, GitHub Actions deploy).
- `docs/coding-guidelines.md`: CG1-CG82; CG5 (Async suffix, renames by a separate chore), CG81 (format gate), CG50/CG51 (integration tests on real SQL Server).
- `docs/security-model.md`: AC1-AC5, TB1-TB8, T1-T20.
- `docs/ux-guidelines.md`: UX1-UX53, known issues K1-K8 (to be fixed in a later item).
- `README.md`: Settings (`Anonymizer` section, self-hosters may switch protections off by environment variable), Running the tests (LocalDB or `DBANONYMIZER_TEST_SQL`).

## For bugs: reproduction
Open the app, try to select a table with the keyboard only: rows cannot be focused. Expected: rows operable by keyboard. Full list: `docs/ux-guidelines.md` Known issues K1-K7.

## Constraints and non-goals
K8 (hidden scrollbars below 1200px) is out of scope: below the supported 1280px width (UX50, assumed). No light theme (UX10).
