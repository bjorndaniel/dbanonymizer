VERDICT: CHANGES_REQUESTED

# UX review: BUG-001 Accessibility gaps on the main page, round 2

**Reviewed:** changes since round 1 (`devagents.mjs changes --since 1`). Sources: `docs/ux-guidelines.md` (UX31, UX33, UX34), the existing UI, the bundled `src/wwwroot/js/json-formatter.umd.js` stylesheet, `.devagents/ux-defaults.md`, WCAG 2.2 AA. I did not see the running app: no Playwright tools were available, so I did not start the preview.
**Reviewer:** Mavis (UX Reviewer)

## Earlier findings
| ID | Severity | Status | Why |
|----|----------|--------|-----|
| U1 | minor | resolved | Hover and focus are scoped to `:not(:disabled):not(.disabled)`. The `:disabled` / `.disabled` rules keep the base colours `#0062cc` and `#1e7e34`, so a disabled button no longer darkens on hover, and white text on it still meets the contrast target. |
| U2 | minor | resolved | After Remove, `OnAfterRenderAsync` moves focus to the previous row's Remove button, or to Add value when no rows are left. The rows have no `@key`, so Blazor reuses the row DOM by position, and the index-based `_removeButtons` refs stay valid. Removing row 1 keeps focus on the same element, which now belongs to the next value. |
| U3 | nit | resolved | UX34 now says "unusable (italic)". |
| U4 | nit | open (optional) | Not addressed. That is fine for a nit. |
| U5 | nit | open (none needed) | No change asked. |

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| U6 | major | src/wwwroot/css/site.css:437-444 | The C2 fix moved `opacity: 1` out of the rule that covers both `#jsonContainer .json-formatter-children.json-formatter-empty` and `.json-formatter-preview-text`. The empty-children text has therefore lost its override. The library rule `.json-formatter-dark.json-formatter-row .json-formatter-children.json-formatter-empty { opacity: 0.5 }` applies again. In the Save dialog's JSON preview (`site.js:4`, dark theme), a user who opens an empty array or object, such as an empty values-to-keep list, sees "[]" or "No properties" at about `#9b9b9b` on `#555`. That is about 2.7:1, below the 4.5:1 target, and it was fixed in round 1. Basis: UX33, WCAG 1.4.3, AC3 with the JSON viewer extras (D2). `StylesheetTests` checks only the preview-text selector, so this regression went unnoticed. | Give `#jsonContainer .json-formatter-children.json-formatter-empty` `opacity: 1` again in a rule of its own, and keep the preview text hover-only as C2 asked. A `StylesheetTests` assertion for that selector would keep it from coming back. |

## Checked and fine
- The preview text is rendered only when `hoverPreviewEnabled` is set. `site.js` does not set it, so the hover-only rule has no visible effect and does not hide anything from keyboard users.
- `#jsonContainer ... :hover > a > .json-formatter-preview-text` contains an ID selector, so it overrides the library's `opacity: 0.6` hover rule whenever the preview is turned on.
- After Remove, focus never goes to a removed element. `Math.Min(_focusIndex, Items.Count - 1)` limits the index, and `EnsureButtonRefs` grows the refs array before rendering after Add value.
- The Remove buttons are still named "Remove value n" (WCAG 2.5.3), and the new tests check it.

## Notes for the PM
- No Playwright tools were available again, so the manual checks left to the UX review are still not done: Tab and Enter/Space through the panels and dialogs, the focus ring and row height at 1280 and 1920 px, reduced-motion emulation, and the error banner's Reload and Dismiss (P5). I did not start the preview, so there is nothing to stop.
- The brief contained only its template fields and the task.
