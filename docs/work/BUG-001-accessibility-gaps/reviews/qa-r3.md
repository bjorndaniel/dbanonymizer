VERDICT: APPROVED

# QA review: BUG-001 Accessibility gaps on the main page, round 3

**Reviewed:** changes since round 2 (`changes BUG-001-accessibility-gaps --since 2`)
**Reviewer:** Agnes (qa-reviewer)

## Earlier findings
| ID | Severity | Status | Why |
|----|----------|--------|-----|
| Q6 | minor | resolved | The call-counting test is replaced by four tests in `tests/DBAnonymizer.Tests/ItemsToKeepModalTests.cs`. Each one compares the focused `ElementReference.Id` with the `blazor:elementReference` id of the button it expects (`LastFocusedId`, `RefId`). The r2 survivors are now caught: B11 by `Removing_the_first_row_focuses_the_new_first_remove_button`, and B12 by `Removing_a_middle_row_focuses_the_previous_remove_button`. |

## Findings
None.

## QA evidence
Assurance: standard. No `quality` tools are set up.

Round 3 changed one production file, `src/wwwroot/css/site.css:442-444`: a new rule for `#jsonContainer .json-formatter-children.json-formatter-empty` that sets `opacity: 1` (the fix for U6). It changed two test files, `ItemsToKeepModalTests.cs` and `StylesheetTests.cs:128`. `docs/work/TRACKER.md` is the PM's record. Rounds 1 and 2 covered the tracing and breaks of all other code.

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| 7 Colours (U6: empty JSON children not dimmed) | `src/wwwroot/css/site.css:442-444` | done, recorded in WP1.md r3. Its specificity is 1,2,0. The library's rules in `src/wwwroot/js/json-formatter.umd.js` set opacity 0.5 at 0,3,0 and 0,4,0, so the new rule wins. |
| T AC3 (faded text not dimmed) | `StylesheetTests.Faded_text_is_not_dimmed_with_opacity`, new assertion at `:128` | checks the exact selector and `opacity: 1` |
| extra: U2/Q6 focus target | `ItemsToKeepModalTests`: `Removing_the_last_row_focuses_the_previous_remove_button`, `Removing_the_first_row_focuses_the_new_first_remove_button`, `Removing_a_middle_row_focuses_the_previous_remove_button`, `Removing_the_last_remaining_row_focuses_Add_value` | each one checks which element gets focus |

Work packages: every changed file belongs to WP1.

New tests, read as in 2a: each one renders the real `ItemsToKeepModal`, clicks the real Remove button and asserts on the focus call the component makes. Each one also asserts that the expected id is not empty, so two missing references cannot match by accident. There are no skipped or focused tests, no swallowed exceptions and no tautologies.

### Coverage and CRAP
This project has no coverage tool: no `quality.coverage` and no coverlet. The only production change this round is a CSS rule with no logic.

### Mutation testing
Not run: no mutation framework is set up.

### Breaks
Breaks file: `C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-001-accessibility-gaps\docs\work\BUG-001-accessibility-gaps\reviews\qa-r3-breaks.json`

Every break ran with `dotnet test --project tests/DBAnonymizer.Tests --filter-class DBAnonymizer.Tests.ItemsToKeepModalTests --filter-class DBAnonymizer.Tests.StylesheetTests`, and the baseline run passed. B16 differs from the Tester's U6 break, which changed the opacity value: B16 weakens the selector instead.

| # | Break | File:line | Result |
|---|---|---|---|
| B11 | r2 survivor (Q6): focus always goes to Add value | src/Components/ItemsToKeepModal.razor:90 | caught: `Removing_the_first_row_focuses_the_new_first_remove_button` |
| B12 | r2 survivor (Q6): `_focusIndex` points at the next row | src/Components/ItemsToKeepModal.razor:97 | caught: `Removing_a_middle_row_focuses_the_previous_remove_button` |
| B16 | U6 fix: selector without `#jsonContainer` (0,2,0, loses to the library's rules) | src/wwwroot/css/site.css:442 | caught: `StylesheetTests.Faded_text_is_not_dimmed_with_opacity` |

3 breaks: 3 caught, 0 survived. The kit reported every file in the scratch copy back as it was.

## Notes for the PM
- The brief held only its template fields and the task. Nothing in it or in the item files told me what to find or which verdict to give.
- The brief says "Save as: reviews/qa-r3.md". My role lets me write only the breaks file, so this response is the review for you to save at `C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-001-accessibility-gaps\docs\work\BUG-001-accessibility-gaps\reviews\qa-r3.md`.

Restored: yes
