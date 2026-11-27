# Plan: BUG-001 Accessibility gaps on the main page

| | |
|---|---|
| **ID** | BUG-001 |
| **Type** | BUG |
| **Status** | implemented 2026-11-27 |
| **Size** | M — about 10 files and 300 lines, all in the UI layer (markup, CSS, bUnit tests), existing patterns, no new dependency |
| **Security-sensitive** | no — markup, styles and tests only; no input handling, access or dependency change |
| **UI-facing** | yes — changes the main page, both dialogs and the error banner |
| **Opened** | 2026-11-27 |
| **Plan round** | 1 |

## Summary
This fixes K1-K7 in `docs/ux-guidelines.md` with markup and CSS changes only. Clickable list rows become full-width `<button>`s styled to look like today's rows, so Tab, Enter and Space work natively. Icon-only buttons get `aria-label` and `title`. Failing colours are replaced with tints that pass 4.5:1. The loader stops under reduced motion. Once fixed, K1-K7 are removed from the guidelines.

Choices:
- AC3 says "all text". It also covers four failing pairs that K4 does not list: the `btn-primary` labels (3.98:1, now the darker Bootstrap blue `#0062cc`), the `btn-success` labels (3.13:1, now `#1e7e34`), the dimmed non-text columns (opacity 0.5, about 3.2:1, now italic light grey) and four JSON viewer colours in the Save dialog. You can drop these at approval.
- The selected row in Tables, Columns and Selected gets a check icon and `aria-current`, so selection is not shown by colour alone.
- The dead question-mark icons are removed.
- The dialog's add and remove icons become text buttons ("Add value", "Remove"), because UX21 allows icon-only buttons only in Replace settings.
- A new `StylesheetTests` reads `site.css` and checks every changed colour pair against WCAG.

WP1 does everything. Security: no new input, dependency or boundary. UX: follows UX30-35 and keeps the current look (UX4).

## Context found
- UI: `src/Pages/Index.razor` (rows at 112-113, 137-141, 224-233; filters 99-107, 123-131; replace type 150-165; icon buttons 172-199; config delete 49-50), `src/Components/ItemsToKeepModal.razor:13-27`, `src/Components/SaveModal.razor:95-102` (`label for="Name"` also points to no element, because the input is `configName`), `src/Pages/_Host.cshtml:33` (`<a class="dismiss">` has no href), `src/Shared/MainLayout.razor:736` (footer `.mastfoot`).
- Styles: `src/wwwroot/css/site.css` (`.mastfoot`, `#blazor-error-ui`, `.text-muted-app`, `.row-selected`, `.column-type`, `.column-not-text`), `src/wwwroot/css/loader.css:37` (the animation). Bootstrap 4.3.1 `.text-danger` is `#dc3545`. It stays for the delete link on the white dropdown (4.53:1).
- Blazor's error UI wires `#blazor-error-ui .dismiss` by class selector, with `preventDefault` (aspnetcore `Web.JS/src/BootErrors.ts`), so a `<button class="dismiss">` keeps working.
- bUnit 2.15.2 renders event handlers as `blazor:on<event>` attributes in the markup (checked in `bunit.dll`). A test can therefore find every element with a click handler.
- Tests: `tests/DBAnonymizer.Tests/IndexPageTests.cs`. Its `PageWithReplaceList` clicks `td`s, so it must click the new row buttons instead. Its `Saved_configs_can_be_deleted` loads configs through faked `localStorage.getItem` without a database.
- Contrast figures (WCAG relative luminance, background `#555` per UX33, `#626262` = `#555` plus Bootstrap's 7.5% hover overlay):

  | Text | Background | Ratio |
  |---|---|---|
  | `#e0e0e0` | `#555` | 5.65:1 |
  | `#e0e0e0` | `#626262` | 4.62:1 |
  | `#e0e0e0` | `#005adc` | 4.55:1 |
  | white | `#005adc` | 6.01:1 |
  | white | `#0062cc` | 5.80:1 |
  | white | `#1e7e34` | 5.14:1 |
  | `#ffc0c0` | `#555` | 4.81:1 |
  | `#333` | `#ffffe0` | 12.4:1 |

  `.text-warning` (4.57:1) and `btn-danger` (4.53:1) already pass. Disabled controls (opacity .65) are inactive components, so WCAG 1.4.3 exempts them.
- Rules relied on: UX4, UX10, UX11, UX12, UX13, UX14, UX21, UX23, UX27, UX28, UX30, UX31, UX32, UX33, UX34, UX35, UX41, UX42; D1 (`btn-secondary`); A3, A5; CG52, CG53, CG54, CG80, CG81, CG50/CG51 (DB-backed bUnit tests use `SqlServerFixture` and `SkipIfUnavailable`); CG62 (README); `src/.editorconfig`.
- No container runtime and no Testcontainers. The DB-backed tests keep the existing `SqlServerFixture` (LocalDB or `DBANONYMIZER_TEST_SQL`).

## Work packages
| WP | Scope | Size | Files (exclusive) | Depends on |
|----|-------|------|-------------------|------------|
| WP1 | Markup, styles, tests, docs | M | `src/Pages/Index.razor`, `src/Components/ItemsToKeepModal.razor`, `src/Components/SaveModal.razor`, `src/Pages/_Host.cshtml`, `src/wwwroot/css/site.css`, `src/wwwroot/css/loader.css`, `tests/DBAnonymizer.Tests/IndexPageTests.cs`, `tests/DBAnonymizer.Tests/ItemsToKeepModalTests.cs` (new), `tests/DBAnonymizer.Tests/SaveModalTests.cs` (new), `tests/DBAnonymizer.Tests/StylesheetTests.cs` (new), `docs/ux-guidelines.md`, `README.md` | — |

## Steps
### WP1
1. **List rows as buttons (K1, K6)**, in `Index.razor`. For the Tables, Columns and Selected rows, move each `@onclick` from the `<td>` to a `<button type="button" class="list-item-button">` inside it. Move the Columns row's `title` from the `<tr>` to the button. Selected rows get `row-selected` when `replace == SelectedReplaceObject`. On the selected row in each list, the button gets `aria-current="true"` and starts with `<i class="oi oi-check" aria-hidden="true"></i>`. Mark the existing replace-type icons in the rows and in the dropdown items `aria-hidden="true"`.
2. **Names and labels (K2, K3)**, in `Index.razor`.
   - Filter inputs: `aria-label="Filter tables"` and `aria-label="Filter columns"`. Remove both `input-group-append` question-mark spans.
   - Replace type: add `id="replaceType"` to the dropdown button.
   - The four icon buttons get `aria-label` and `title`, the same as their help text without the full stop: "Add to replace list", "Remove from replace list", "Show example for column", "Add values to keep". Their icons get `aria-hidden="true"`. The + button also gets `aria-describedby="addHelp"`, with that id on its dynamic hint (UX22).
   - Config delete link: `aria-label="Delete @config.Name"`, icon `aria-hidden`.
3. **K5**, in `Index.razor`: the "Add values to keep" button becomes `btn btn-secondary w-100` (D1).
4. **Values-to-keep dialog (K1, K3)**, in `ItemsToKeepModal.razor`.
   - Replace the span and `<i @onclick>` with `<button type="button" class="btn btn-sm btn-secondary">`: plus icon (`aria-hidden`) and "Add value".
   - Each row: the input gets `aria-label="Value to keep @(n)"`, where n counts from 1. The trash `<i>` becomes a `btn-sm btn-secondary` button with the text "Remove" and `aria-label="Remove value @(n)"`.
   - Drop the inline `style` attributes (UX10).
5. **Save dialog**, in `SaveModal.razor`: `label for="configName"`, and the error `small` uses `text-danger-app` instead of `text-danger` (K4).
6. **Error banner (K1, K4)**, in `_Host.cshtml`: `.dismiss` becomes `<button type="button" class="dismiss" aria-label="Dismiss" title="Dismiss">`, with the glyph in `<span aria-hidden="true">`.
7. **Colours (K4, AC3)**, in `site.css`. Use hex values only, so the test can read them.
   - `.mastfoot`, `.text-muted-app` and `.column-type`: `color: #e0e0e0`.
   - `.row-selected`: background `#005adc !important`.
   - New `.text-danger-app`: `color: #ffc0c0`.
   - `#blazor-error-ui`: `background: #ffffe0`, `color: #333`. `#blazor-error-ui a, #blazor-error-ui .dismiss`: `color: #333`, plus a transparent background and no border on `.dismiss`.
   - `.column-not-text`: replace `opacity: 0.5` with `color: #e0e0e0; font-style: italic;`.
   - `.btn-primary`: base `#0062cc` (border `#005cbf`); hover and focus `#0056b3`; active and `.show > .dropdown-toggle` `#004a99`.
   - `.btn-success`: base `#1e7e34`; hover and focus `#19692c`; active `#155724`.
   - Keep Bootstrap's focus `box-shadow`.
   - `#jsonContainer .json-formatter-key`, `-number`, `-boolean`, `-bracket` and `-url`: lighter tints of the library's hues, each at least 4.5:1 on `#555` (for example key `#99d6ff`). The library's string and null colours already pass.
8. **List button style (UX31)**, in `site.css`. New `.list-item-button`: block, full width, left-aligned, `font: inherit`, `color: inherit`, transparent background, no border, no padding, `cursor: pointer`. `.list-item-button:focus-visible`: `outline: 2px solid #fff; outline-offset: -2px` (7.5:1 on `#555`, 6:1 on `#005adc`). Never `outline: none`.
9. **Reduced motion (K7)**, in `loader.css`: `@media (prefers-reduced-motion: reduce) { .cssload-cssload-loader-line-wrap-wrap { animation: none; } }`, after the existing rules.
10. **Existing tests**, in `IndexPageTests.cs`: `PageWithReplaceList` clicks the row `button.list-item-button` (add a small `RowButton(page, predicate)` helper) instead of the `td`. The other assertions stay.
11. **New tests**: see **Tests**.
12. **Docs**.
    - `docs/ux-guidelines.md`:
      - Remove K1-K7, keep K8, and add a note that BUG-001 fixed them.
      - UX12: drop "(existing exception: K5)".
      - UX14: add `.text-danger-app` and the check-icon marker, and change `.column-not-text` to italic.
      - UX27 and UX31: rows are `.list-item-button` buttons, and selection is `.row-selected` plus a check icon and `aria-current`.
      - UX30: the known gaps are fixed.
      - UX33: the colour values are checked by `StylesheetTests`.
      - Add a Revisions line.
    - `README.md:138-139`: "red **ban** button" becomes "white **ban** button", and "click the **+** icon" becomes "click **Add value**". Lines 92-93: add "or Tab to it and press Enter".

## Tests
| AC | Test | Type | WP |
|----|------|------|----|
| AC1, E1.1 | `IndexPageTests.Tables_rows_are_buttons_that_select_the_table`: after Connect, the `dbo.<table>` row is a `button[type=button]`. Clicking it gives its `tr` `row-selected` and `aria-current="true"`, and lists the table's columns. Needs the DB (`SkipIfUnavailable`). | integration (bUnit) | WP1 |
| AC1 | `IndexPageTests.Only_buttons_and_links_have_click_handlers`: after `PageWithReplaceList` (tables, columns and Selected rows are rendered), every element with a `blazor:onclick` attribute is a `BUTTON` or an `A` with `href`. Needs the DB. | integration (bUnit) | WP1 |
| AC1, E1.2 | `ItemsToKeepModalTests.Add_and_remove_are_buttons`: render with values `["a","b"]`. "Add value" is a `button[type=button]`, and clicking it gives 3 inputs. Clicking "Remove" on row 1 leaves 2 inputs, valued `b` and empty. No element other than a button has `blazor:onclick`. | unit (bUnit) | WP1 |
| AC2 | `IndexPageTests.Icon_buttons_have_names_matching_their_help`: on a fresh render, each of the four buttons has `aria-label` == `title` == its help text without the full stop. Their `i.oi` is `aria-hidden="true"`. | unit (bUnit) | WP1 |
| AC2, E2.1 | `IndexPageTests.Inputs_have_unique_labels`: on a fresh render, the filters' aria-labels are "Filter tables" and "Filter columns". Every `label[for]` points to an existing id, `#replaceType` among them. All `aria-label` values are distinct. There is no `.oi-question-mark`. | unit (bUnit) | WP1 |
| AC2 | `ItemsToKeepModalTests.Value_inputs_have_unique_labels`: the inputs for 2 values are labelled "Value to keep 1" and "Value to keep 2". | unit (bUnit) | WP1 |
| AC2 | `SaveModalTests.Name_label_points_to_the_input_and_the_error_uses_the_readable_colour`: `label[for=configName]` exists. Save with an empty name shows "Enter a name for the config." in `small.text-danger-app`. | unit (bUnit) | WP1 |
| AC3, E3.1 | `StylesheetTests.Text_colours_meet_4_5_to_1` (Theory): reads `src/wwwroot/css/site.css`, found by walking up from `AppContext.BaseDirectory`, and checks the pairs below. Fails before the fix (CG53). | unit | WP1 |
| AC4 | `IndexPageTests.Add_values_to_keep_is_secondary`: the button named "Add values to keep" has `btn-secondary` and not `btn-danger`. | unit (bUnit) | WP1 |
| AC5 | `IndexPageTests.Selected_entry_is_marked_by_class_icon_and_aria_current`: load a saved config with 2 entries (faked `localStorage`, as in `Saved_configs_can_be_deleted`) and click the second entry's button. Only its `tr` has `row-selected`, and only its button has `aria-current="true"` and an `.oi-check`. Then the remove button is enabled. | unit (bUnit) | WP1 |
| AC6 | `StylesheetTests.Loader_stops_under_reduced_motion`: `loader.css` has a `prefers-reduced-motion: reduce` block that sets `animation: none` on `.cssload-cssload-loader-line-wrap-wrap`. | unit | WP1 |

Pairs checked by `StylesheetTests.Text_colours_meet_4_5_to_1`:
- On `#555`: `.mastfoot`, `.text-muted-app`, `.column-type`, `.text-danger-app` and the five `#jsonContainer` overrides.
- `.column-type` on `#626262` (hover) and on the `.row-selected` background.
- White on the `.row-selected` background, on `.btn-primary` and on `.btn-success`.
- `#blazor-error-ui` colour on its background.

`StylesheetTests` holds a small private helper: find a rule by exact selector, read a hex colour, compute the WCAG ratio. Test-only code, so nothing is added to `src/Data`.

Manual check at the UX review, which bUnit cannot do:
- Tab order through all four panels and both dialogs, with Enter and Space on a row.
- The focus ring is visible on rows.
- The reduced-motion emulation in DevTools.

## Security considerations
- TB1 (browser to app): nothing new crosses it. There is no new input, handler or JS call.
- T11 (XSS): the new attributes (`aria-label="Delete @config.Name"`, the `title`s) are Razor-encoded, like the existing `title`.
- AC1-AC5 (access model) and TB2-TB8 are not affected. The CSP is unchanged: no inline script, and removing the inline styles only reduces what `'unsafe-inline'` covers.
- No new dependency, secret or data exposure. `docs/security-model.md` needs no update.

## UX considerations
- **Screens and states:** the main page (all four panels, the footer, the error banner), the values-to-keep dialog and the Save dialog's error state. The empty, loading and disabled states are unchanged. The loader is static under reduced motion, and progress still comes through UX25 messages.
- **Look:** rows look as today, with a visible white focus ring (UX4, UX31). Selection adds a check icon (UX34). The blue and green buttons are slightly darker. Secondary text is lighter grey. Non-text columns are italic instead of faded. "Add values to keep" is white (UX12, D1).
- **Text:**
  - The dialog's "Click on the plus to add more rows" becomes an "Add value" button.
  - Each row gets a "Remove" button.
  - Sentence case, verbs first (UX42).
- **Guidelines followed:** UX4, UX10-14, UX21, UX23, UX27, UX30-35, UX41-42.
- **Departures:** none. The new `.list-item-button` pattern and the colour changes are recorded in `docs/ux-guidelines.md` (step 12).

## Risks and rollback
- **Risk:** the button inside a `td` could change row height or alignment. **Mitigation:** `.list-item-button` resets padding, border and font, and the UX review checks it at 1280x800 and 1920x1080 (UX50).
- **Risk:** the `.btn-primary` and `.btn-success` overrides must match Bootstrap 4.3.1's state selectors (`:not(:disabled):not(.disabled):active`), or hover and active fall back to the failing colours. **Mitigation:** `StylesheetTests` checks the base colour, and the implementer copies Bootstrap's selectors.
- **Risk:** DB-backed tests skip without LocalDB or `DBANONYMIZER_TEST_SQL`. CI runs them against its SQL Server service (A7).
- **Rollback:** revert the commit. There is no data, config or API change.

## Out of scope
- K8 (scrollbars below 1200px), a light theme (UX10), heading levels, the Bootstrap 5 `text-end` class in the dialogs, and the unlabelled display `<label>`s ("Selected column:"). The last two are not in K1-K7.

## Revisions
- Round 1: first plan.
