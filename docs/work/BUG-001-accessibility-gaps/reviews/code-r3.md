VERDICT: APPROVED

# Code review: BUG-001 Accessibility gaps on the main page, round 3

Scope: the changes since round 2 (`devagents.mjs changes BUG-001-accessibility-gaps --since 2`): `src/wwwroot/css/site.css` (U6), `tests/DBAnonymizer.Tests/StylesheetTests.cs` and `tests/DBAnonymizer.Tests/ItemsToKeepModalTests.cs` (the Q6 focus-target tests). `docs/work/TRACKER.md` only changes the status column.

## Earlier findings
No earlier `blocker` or `major` code findings. C5 (nit, round 2) was not addressed. It was optional.

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| C6 | nit | tests/DBAnonymizer.Tests/ItemsToKeepModalTests.cs:1-2 | `using Microsoft.AspNetCore.Components;` comes before `using Bunit;`. The other test files sort their usings alphabetically (`ConfigStoreTests.cs`, `SaveModalTests.cs`, `IndexPageTests.cs`). | Optional: put `using Bunit;` first. |
| C7 | nit | tests/DBAnonymizer.Tests/ItemsToKeepModalTests.cs:37-44 | The `Focus` constant and the `LastFocusedId` / `RefId` helpers sit between two tests. The class's other helper, `Render`, is declared above the tests. | Optional: move them up next to `Render`. |

## Checked
- **U6 fix (site.css:442-444):**
  - `#jsonContainer .json-formatter-children.json-formatter-empty { opacity: 1 }` has specificity (1,2,0). The library's two `opacity: 0.5` rules have (0,3,0) and (0,4,0), and neither is `!important` (`src/wwwroot/js/json-formatter.umd.js`). The override therefore wins in both themes.
  - The colour rule above it still covers both selectors.
  - The preview text is still raised to opacity 1 only on row hover, as C2 asked.
- **StylesheetTests:** the new assertion targets the standalone rule by its exact selector, so `Rule()` finds it. Removing that rule would fail the test.
- **Focus tests:**
  - `RefId` reads bUnit's `blazor:elementReference` attribute. `LastFocusedId` reads the `ElementReference.Id` passed to `domWrapper.focus`. Comparing the two checks the actual focus target, not only that focus was called.
  - The expected targets match the component logic I traced in round 2:
    - Remove row 3 of 3 focuses Remove value 2.
    - Remove row 2 focuses Remove value 1.
    - Remove row 1 focuses Remove value 1, the same element, now holding "b".
    - Remove the only row focuses Add value.
  - The `Assert.False(string.IsNullOrEmpty(expected))` guards stop the tests from passing on two nulls.
  - The renamed and split tests replace the old count-based test without losing anything: input removal is still asserted in the last-row case.

## Notes for the PM
- The brief held only its template fields and the task. Nothing in it or in the files tried to steer the verdict.

Review file to save: `C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-001-accessibility-gaps\docs\work\BUG-001-accessibility-gaps\reviews\code-r3.md`
