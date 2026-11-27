VERDICT: APPROVED

# Code review: BUG-001 Accessibility gaps on the main page, round 2

Scope: the changes since round 1 (`devagents.mjs changes BUG-001-accessibility-gaps --since 1`). That covers `src/Components/ItemsToKeepModal.razor`, `src/wwwroot/css/site.css`, `docs/ux-guidelines.md` (UX34) and the three changed test files.

## Earlier findings
| ID | Severity | Status |
|----|----------|--------|
| C1 | minor | fixed. Hover and focus are now limited to `:not(:disabled):not(.disabled)`. The new `:disabled` and `.disabled` rules have the same specificity as Bootstrap's `:hover` and `:focus` rules and load after them, so a disabled button stays at the base colour. |
| C2 | minor | fixed. `opacity` is only raised under `.json-formatter-row:hover > a >`, which matches the library's own hover rule. The open state's `display: none` still hides the preview. |
| C3 | nit | fixed |
| C4 | nit | not addressed (it was optional) |

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| C5 | nit | src/Components/ItemsToKeepModal.razor:68-71 | The new private fields sit between `OnInitialized` and the other methods. The component's other state, `Items`, is declared above the methods. | Optional: move the four fields up next to `Items`. |

## Checked
- **Focus after Remove (U2):**
  - The rows are rendered by position with no `@key`. Removing a row deletes the last row's elements and keeps the elements at positions `0..Count-1`, so the captured `_removeButtons[i]` still points to the button now at position `i`.
  - Each `@ref` closure captures its own per-iteration `n`.
  - `EnsureButtonRefs` grows the array in `OnInitialized` and `AddItem`, before the render that fills the new slot. Shrinking is not needed, because `Math.Min(_focusIndex, Items.Count - 1)` never reads past the live rows.
  - Removing the only row focuses `_addButton`. Removing row 1 when more rows are left focuses the new row 1. `IndexOf` returning -1 is clamped to 0, which is harmless.
- **CSS:**
  - Bootstrap's `:not(:disabled):not(.disabled):active` rule, and ours, still win over the scoped hover and focus rules, because they come later with the same specificity.
  - The JSON preview keeps the library's `transition`.
- **Tests:**
  - `JSRuntimeMode.Loose` applies to the whole class. That is reasonable, since only `FocusAsync` uses interop there.
  - The focus test counts calls to `Blazor._internal.domWrapper.focus`, which is the identifier `FocusAsync` calls.
  - The `StylesheetTests` contrast data now covers the scoped and disabled states.
- **Docs:** the UX34 wording ("unusable (italic)") matches the round 1 removal of the dimmed-opacity style.

## Notes for the PM
- The brief held only its template fields and the task. Nothing in it or in the files tried to steer the verdict.

Review file to save: `C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-001-accessibility-gaps\docs\work\BUG-001-accessibility-gaps\reviews\code-r2.md`
