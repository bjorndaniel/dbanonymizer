VERDICT: APPROVED

# QA review: BUG-001 Accessibility gaps on the main page, round 2

**Reviewed:** changes since round 1 (`changes BUG-001-accessibility-gaps --since 1`)
**Reviewer:** Agnes (qa-reviewer)

## Earlier findings
| ID | Severity | Status | Why |
|----|----------|--------|-----|
| Q1 | major | resolved | `StylesheetTests.Pairs()` now checks white on the hover, focus, active and disabled states of `.btn-primary` and `.btn-success`. The r1 survivor B7 is now caught by `Text_colours_meet_4_5_to_1`. |
| Q2 | minor | resolved | `site.css:374-378` and `:398-402` limit hover and focus to `:not(:disabled):not(.disabled)` (specificity 0,4,0). The new `:disabled`/`.disabled` rules at `:387-391` and `:411-415` load after Bootstrap's `:hover` rule at the same 0,2,0 specificity, so they win. B15 is caught. |
| Q3 | minor | resolved | `Tables_rows_are_buttons_that_select_the_table` now clicks a column and checks `aria-current` and `.oi-check` on that column and on another one. B10 is caught. |
| Q4 | minor | resolved | `Value_inputs_have_unique_labels` checks "Remove value 1/2". B3 is caught. |
| Q5 | minor | resolved | `Icon_buttons_have_names_matching_their_help` checks `aria-describedby="addHelp"` and that `#addHelp` exists. B5 is caught. |

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| Q6 | minor | `src/Components/ItemsToKeepModal.razor:90` (focus target in `OnAfterRenderAsync`), `:97` (`_focusIndex`); `tests/DBAnonymizer.Tests/ItemsToKeepModalTests.cs` `Removing_a_row_moves_focus_to_a_remove_button_or_add_value` | The U2 focus fix is tested only by counting `domWrapper.focus` calls, not by checking which element gets focus. Break B11 always focused Add value and break B12 moved focus to the next row instead of the previous one. Every test passed for both. This is minor because focus placement serves U2 (a UX finding), not an AC, a Tests row, a security control, error handling or data. | Check where focus goes. Take each focus invocation's `ElementReference` argument (`((ElementReference)inv.Arguments[0]).Id`) and compare it with the `blazor:elementReference` attribute of the button you expect. With 3 rows, removing row 3 must focus "Remove value 2", and removing row 1 must focus the new "Remove value 1". With no rows left, focus must go to "Add value". |

## QA evidence
Assurance: standard. No `quality` tools are set up. Production code changed in round 2: `ItemsToKeepModal.razor` and `site.css`. Test code changed in `IndexPageTests.cs`, `ItemsToKeepModalTests.cs` and `StylesheetTests.cs`. Round 1 covered the tracing and breaks of the unchanged code.

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| 7 Colours (C1/Q2/U1 fix: hover limited to enabled buttons, disabled colours) | `site.css:374-391, 398-415` | done, recorded in WP1.md r2 |
| 7 Colours (C2: preview text at opacity 1 only on row hover) | `site.css:437-444` | done, recorded |
| 4 Dialog (U2: focus moves after Remove) | `ItemsToKeepModal.razor:13, 28, 64-105` | done. Not a plan step, but it addresses review finding U2 and is recorded in WP1.md r2 |
| 12 Docs (C3/U3: UX34 wording) | `docs/ux-guidelines.md:57` | done |
| T AC3/E3.1 button states | `StylesheetTests.Text_colours_meet_4_5_to_1` (8 new cases) | done, checks the row |
| extra: faded text opacity | `StylesheetTests.Faded_text_is_not_dimmed_with_opacity` | done, follows the hover rule |
| extra: U2 focus | `ItemsToKeepModalTests.Removing_a_row_moves_focus_to_a_remove_button_or_add_value` | counts calls only (Q6) |

Work packages: every changed file belongs to WP1. `docs/work/TRACKER.md` is the PM's record.

### Coverage and CRAP
This project has no coverage tool: no `quality.coverage`, and no coverlet in the test project. The new C# (`EnsureButtonRefs`, `OnAfterRenderAsync`, `RemoveItem`, `AddItem`) is small, with complexity of 2 or less. I relied on the breaks.

### Mutation testing
Not run: no mutation framework is set up (`mutate --status`: no mutation run yet).

### Breaks
File: `C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-001-accessibility-gaps\docs\work\BUG-001-accessibility-gaps\reviews\qa-r2-breaks.json`. Tests run for every break: `dotnet test --project tests/DBAnonymizer.Tests --filter-class DBAnonymizer.Tests.IndexPageTests --filter-class DBAnonymizer.Tests.ItemsToKeepModalTests --filter-class DBAnonymizer.Tests.StylesheetTests`. The baseline run passed.

| # | Break | File:line | Result |
|---|---|---|---|
| B3 | r1 survivor (Q4): Remove label no longer numbered | src/Components/ItemsToKeepModal.razor:28 | caught: Value_inputs_have_unique_labels |
| B5 | r1 survivor (Q5): `aria-describedby="addHelp"` removed | src/Pages/Index.razor:181 | caught: Icon_buttons_have_names_matching_their_help |
| B7 | r1 survivor (Q1): primary hover/focus back to `#007bff` | src/wwwroot/css/site.css:376 | caught: Text_colours_meet_4_5_to_1 |
| B10 | r1 survivor (Q3): Columns `aria-current` inverted | src/Pages/Index.razor:138 | caught: Tables_rows_are_buttons_that_select_the_table |
| B11 | U2: focus always goes to Add value | src/Components/ItemsToKeepModal.razor:90 | **SURVIVED** (Q6) |
| B12 | U2: `_focusIndex` points at the next row, not the previous one | src/Components/ItemsToKeepModal.razor:97 | **SURVIVED** (Q6) |
| B13 | AddItem no longer grows the ref array | src/Components/ItemsToKeepModal.razor:103 | caught: Add_and_remove_are_buttons |
| B14 | EnsureButtonRefs condition inverted | src/Components/ItemsToKeepModal.razor:75 | caught: Value_inputs_have_unique_labels |
| B15 | disabled `.btn-success` back to `#28a745` | src/wwwroot/css/site.css:412 | caught: Text_colours_meet_4_5_to_1 |

9 breaks: 7 caught, 2 survived. The kit reported every file in the scratch copy back as it was.

## Checked and fine
- `@ref="_removeButtons[n - 1]"`: `n` is a per-iteration local (`var n = i + 1`), so each ref closure gets the right slot. The array is resized before each render that needs more slots.
- After Remove, `Math.Min(_focusIndex, Items.Count - 1)` stays in range. `Items.Count == 0` falls back to Add value.
- `Removing_a_row_...` sets bUnit JS interop to Loose mode for the whole class. No other test in that class relies on strict interop.
- The `StylesheetTests` `:disabled` case resolves the exact `.btn-primary:disabled` / `.btn-success:disabled` selectors from the comma-split rules.
- The new and changed tests have no skipped or focused tests, no swallowed exceptions and no tautologies.

Restored: yes
