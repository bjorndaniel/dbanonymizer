VERDICT: APPROVED

# Code review: BUG-001 Accessibility gaps on the main page, round 1

Scope: the whole change against `5cd9337`. That covers `src/Pages/Index.razor`, `src/Components/ItemsToKeepModal.razor`, `src/Components/SaveModal.razor`, `src/Pages/_Host.cshtml`, `src/wwwroot/css/site.css`, `src/wwwroot/css/loader.css`, the changed and new tests, `README.md` and `docs/ux-guidelines.md`.

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| C1 | minor | src/wwwroot/css/site.css:374-376, 392-394 | The new `.btn-primary:hover` and `.btn-success:hover` rules have the same specificity as Bootstrap 4.3.1's `.btn-primary:disabled` and `.btn-success:disabled`, and load after them. In stock Bootstrap the disabled rule comes after hover and wins. Now hovering a disabled Connect, shuffle or + button darkens it to `#0056b3` or `#19692c`, so it looks active. Separately, a disabled button falls back to Bootstrap's `#007bff` or `#28a745`, not the new base colour. | Scope the hover and focus rules to `:not(:disabled):not(.disabled)`, as the active rules already are. Optionally add `.btn-primary:disabled, .btn-primary.disabled` (and the same for success) with the new base colour. |
| C2 | minor | src/wwwroot/css/site.css:425-429 | `#jsonContainer .json-formatter-preview-text { opacity: 1 }` overrides the library rule `.json-formatter-dark.json-formatter-row > a > .json-formatter-preview-text { opacity: 0 }`, because an id selector beats any number of classes. Before, the preview of a collapsed node appeared only on hover, at 0.6. Now it always shows. That changes the Save dialog's look, which UX4 says to keep. | Keep the library's default and raise only the hover state: `#jsonContainer .json-formatter-row:hover > a > .json-formatter-preview-text { opacity: 1 }`. Adjust the opacity check in `StylesheetTests.Faded_text_is_not_dimmed_with_opacity` to match. Or record the always-visible preview as intended in the implementation notes. |
| C3 | nit | tests/DBAnonymizer.Tests/StylesheetTests.cs:26 | The summary says the helper returns "the declarations of the last rule" for the selector. It actually merges every matching rule, with later rules winning. | Reword it to "the merged declarations of every rule that lists exactly this selector". |
| C4 | nit | src/Pages/Index.razor:180-184 | In the normal state the + button's `aria-describedby="addHelp"` points to "Add to replace list.", which is the same as its `aria-label`, so screen readers say it twice. The plan asked for this (UX22). It only adds anything when the hint changes to "Only text columns can be anonymized." | Optional: point `aria-describedby` at the hint only when `IsSelectedColumnNotText` is true. |

## Checked
- **Correctness:**
  - When the condition is false, `aria-current` gets `null` and Blazor leaves the attribute out.
  - The Selected panel compares `replace == SelectedReplaceObject` by reference. `ReplaceObject` is a class and is the same object that `ReplaceObjectSelected` stores.
  - In the `ItemsToKeepModal` `for` loop, `item` and `n` are declared inside the loop, so each closure gets its own copy.
  - The `#blazor-error-ui .dismiss` button still matches Blazor's class-based dismiss wiring.
  - `site.css` loads after Bootstrap (`_Host.cshtml:16-17`), so the base, active and `.show > .dropdown-toggle` overrides take effect.
  - The `#jsonContainer` colour overrides beat the library's dark-theme rules on specificity. I checked those rules in `json-formatter.umd.js`.
- **Fit:**
  - Each new test file is named after its subject and uses behaviour-sentence names (CG54).
  - The DB-backed tests call `SkipIfUnavailable` first and use Guid table names (CG51). `_db.ExecuteAsync` takes no token, as in the existing tests.
  - bUnit fakes only the browser (CG52).
  - No inline styles remain (UX10). There is no `outline: none`, and the focus ring uses `:focus-visible` (UX31).
- **Docs:** the README (CG62) and the UX guidelines are updated as plan step 12 says.

## Notes for the PM
- The brief held only its template fields and the task. Nothing in it or in the files tried to steer the verdict.
- C1 and C2 are visual. The UX review can confirm them: hover over a disabled blue or green button, and expand a nested node in the Save dialog's JSON view.
