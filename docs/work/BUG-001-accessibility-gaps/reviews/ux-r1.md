VERDICT: APPROVED

# UX review: BUG-001 Accessibility gaps on the main page, round 1

**Reviewed:** diff vs base_commit + untracked files. Sources: `docs/ux-guidelines.md` (UX4, UX10-14, UX21-23, UX27, UX30-35), README, the existing UI, `.devagents/ux-defaults.md`, WCAG 2.2 AA. Running app: started, but not viewed interactively because I had no Playwright tools. I checked only the server-rendered HTML with curl, then stopped the preview.
**Reviewer:** Mavis (UX Reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| U1 | minor | src/wwwroot/css/site.css:374-377, 392-395 | `.btn-primary:hover` and `.btn-success:hover` are not scoped. Because `site.css` loads after Bootstrap, they override Bootstrap's `.btn-primary:disabled` / `.btn-success:disabled` (same specificity, earlier in the cascade). A pointer user hovering the disabled + or shuffle button sees it darken, as if it could be used. Basis: default rules "Make disabled states understandable" and "Do not make static decoration look clickable". Bootstrap scopes only `:active`, but its later `:disabled` rule cancels hover. | Scope the hover and focus rules to `:not(:disabled):not(.disabled)`, as the `:active` rules already are. |
| U2 | minor | src/Components/ItemsToKeepModal.razor:28-29 | When a keyboard user presses Remove on the last value row, that row's DOM is removed with the focused button. Focus drops to `body` inside the dialog, and the next Tab may land outside the dialog's focus trap. Basis: WCAG 2.4.3 Focus Order. | After a remove that leaves the focused row gone, move focus to the previous row's Remove button, or to Add value when the list is empty. |
| U3 | nit | docs/ux-guidelines.md:57 | UX34 still lists "dimmed" states, but `.column-not-text` is now italic (UX14). | Change "dimmed" to "unusable" or "italic". |
| U4 | nit | src/Components/ItemsToKeepModal.razor:14 | After Add value, focus stays on the button and the new empty input is at the bottom of the list, so a keyboard user has to Tab through every row to reach it. | Optionally focus the new input. |
| U5 | nit | src/Pages/Index.razor:108-111 | Each table row is now its own Tab stop. On a database with hundreds of tables, a user Tabs through all of them to reach Columns. The filter softens this. | None needed now. A roving-tabindex list would be a later item. |

## Checked and fine
- AC1: every `@onclick` in `src/**/*.razor` is on a `<button>` or an `<a href="#">`. The rows use `.list-item-button` (`type="button"`, full width, `font`/`color: inherit`, padding as before). The dialog's add and remove are buttons. The error banner's dismiss is a `<button>`, and Blazor wires it by `.dismiss` class, so it still works.
- Focus ring: `.list-item-button:focus-visible` is a 2px white outline, inset so the cell cannot clip it. That is 11:1 on `table-dark`, 7.5:1 on `#555` and 6:1 on `.row-selected`. There is no `outline: none` anywhere, and Bootstrap's `button:focus` ring stays for the other buttons.
- AC2: in the rendered HTML, the four icon buttons have `aria-label` = `title` = their help text, with icons `aria-hidden`. The filters are named "Filter tables" and "Filter columns", `#replaceType` exists, and the question-mark icons are gone. `label for="configName"` is fixed. The dialog's "Remove value n" names contain the visible "Remove" (WCAG 2.5.3).
- AC3: I recomputed some ratios. `#ffc0c0`, `#99d6ff`, `#d6ccff`, `#ffc2e3` and `#c8d4ff` on `#555` are 4.8-5.1:1, and `#e0e0e0` on `#626262` is 4.6:1. The modal background is the same dark gradient (`.blazored-modal`), so `.text-danger-app` is readable. `#blazor-error-ui a` (`#333`) overrides the global white link colour.
- AC4: "Add values to keep" uses `btn-secondary`, and the README now says "white ban button".
- AC5: the Selected panel marks the selected entry with `.row-selected`, a check icon and `aria-current`. `!important` keeps it from being overridden by the hover tint.
- AC6: `animation: none` under reduced motion comes later in the cascade than `animation` and its `-webkit-` alias, so it wins. Only `.cssload-cssload-loader-line-wrap-wrap` animates.
- The new pattern and the colour overrides are recorded in UX12, UX14, UX27 and UX33. K1-K7 are removed and K8 is kept.

## Notes for the PM
- I had no Playwright tools in this session, so I did not do the manual checks the plan and WP1 (P5) leave to the UX review: Tab order and Enter/Space through the four panels and both dialogs, how the focus ring and the row height look at 1280 and 1920 px, the reduced-motion emulation, and Tab to Reload/Dismiss on the error banner. My findings come from the code and the server-rendered HTML. Having the `playwright` helper available would let a later round cover these.
- The preview stop reported no files changed while the app ran.
