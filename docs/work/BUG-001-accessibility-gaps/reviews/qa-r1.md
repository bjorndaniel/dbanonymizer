VERDICT: CHANGES_REQUESTED

# QA review: BUG-001 Accessibility gaps on the main page, round 1

**Reviewed:** diff vs base_commit 5cd9337 + untracked files
**Reviewer:** Agnes (qa-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| Q1 | major | `src/wwwroot/css/site.css:374-388` and `:395-408` (the `.btn-primary`/`.btn-success` `:hover, :focus` and `:active` rules); `tests/DBAnonymizer.Tests/StylesheetTests.cs` `Pairs()` | AC3 (D2 extras): `StylesheetTests` checks only the base `.btn-primary`/`.btn-success` colours. Break B7 put `.btn-primary:hover, :focus` back to `#007bff` (white on it is 3.98:1) and every test passed. The focus state is what keyboard users see after Tab or a click, so this is AC3 code. One test change closes the whole gap. | Add `white` pairs on `.btn-primary:hover`, `.btn-primary:not(:disabled):not(.disabled):active`, `.btn-success:hover` and `.btn-success:not(:disabled):not(.disabled):active` to `Pairs()`. The `Rule` helper already splits on commas, so these exact selectors resolve. |
| Q2 | minor | `src/wwwroot/css/site.css:374-378`, `:395-399` | This visual change was not planned. Bootstrap 4.3.1 declares `.btn-primary:disabled{background-color:#007bff}` after its `:hover` rule (both 0,2,0), so a disabled button keeps its look on hover. `site.css` loads later (`_Host.cshtml:16-17`), so its `.btn-primary:hover` / `.btn-success:hover` now also hits disabled buttons. The disabled +, shuffle and Execute-adjacent buttons (disabled by default, `Index.razor:180,195`) darken on hover as if they were active. Disabled buttons also stay `#007bff`/`#28a745`, lighter than the enabled colour. This is presentation only. | After the hover rules, add `.btn-primary.disabled, .btn-primary:disabled` and `.btn-success.disabled, .btn-success:disabled` with the new base colours, or scope hover to `:not(:disabled):not(.disabled)`. |
| Q3 | minor | `src/Pages/Index.razor:138-143` (Columns row `aria-current` and check icon) | Step 1 gives every list's selected row `aria-current` and a check icon. Only Tables (aria-current) and Selected (both) are tested. Break B10 inverted the Columns `aria-current` condition and every test passed. This serves the plan's "not by colour alone" choice, but no AC or Tests row covers Columns, hence minor. | In an existing DB-backed test (for example after `RowButton(... "Id ")` in `Tables_rows_are_buttons_that_select_the_table`), click a column and assert that only its button has `aria-current="true"` and an `.oi-check`. |
| Q4 | minor | `src/Components/ItemsToKeepModal.razor:28` | Step 4: the `aria-label="Remove value @n"` is untested. Break B3 made every Remove button "Remove value" and the tests passed. Remove has visible text, so it is not one of AC2's icon-only buttons. | In `ItemsToKeepModalTests.Value_inputs_have_unique_labels`, also assert that the Remove buttons are labelled "Remove value 1" and "Remove value 2". |
| Q5 | minor | `src/Pages/Index.razor:181` | Step 2: the + button's `aria-describedby="addHelp"` (UX22 dynamic hint) is untested. Break B5 removed it and the tests passed. | In `Icon_buttons_have_names_matching_their_help`, assert that the + button's `aria-describedby` names an existing element `#addHelp`. |

## QA evidence
Assurance: standard. No `quality` tools are configured in `.devagents/config.json`. The DB-backed tests ran: the unfiltered baseline passed before the breaks.

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| 1 List rows as buttons, check icon, aria-current, row-selected on Selected, aria-hidden replace icons | `Index.razor:107-117, 133-147, 167, 234-250` | done (td `p-0` + button padding per P4) |
| 2 Filter aria-labels, question marks removed, `id=replaceType`, four icon buttons, `addHelp`, config delete aria-label | `Index.razor:100, 128, 158, 179-209, 49-50` | done |
| 3 K5 `btn-secondary` | `Index.razor:203` | done |
| 4 Dialog Add value / Remove buttons, labelled inputs, inline styles dropped | `ItemsToKeepModal.razor:14-31` | done |
| 5 Save dialog label and `text-danger-app` | `SaveModal.razor:15, 21` | done |
| 6 Error banner dismiss button | `_Host.cshtml:33` | done (manual check P5) |
| 7 Colours | `site.css:180, 188-212, 215-220, 327, 344-349, 369-430` | done; JSON tints and the P1 extras are recorded in WP1.md |
| 8 `.list-item-button` + focus-visible | `site.css:352-367` | done (padding 0.25rem per P4, recorded) |
| 9 Reduced motion | `loader.css:227-231` | done |
| 10 `PageWithReplaceList` uses `RowButton` | `IndexPageTests.cs:39-41, 56-60` | done |
| 12 Docs | `docs/ux-guidelines.md`, `README.md:92-94, 138-140` | done (README 93/139 per P3, recorded) |
| T AC1/E1.1 | `IndexPageTests.Tables_rows_are_buttons_that_select_the_table` | done, checks the row |
| T AC1 | `IndexPageTests.Only_buttons_and_links_have_click_handlers` | done, checks the row (B2 caught) |
| T AC1/E1.2 | `ItemsToKeepModalTests.Add_and_remove_are_buttons` | done, checks the row |
| T AC2 icon buttons | `IndexPageTests.Icon_buttons_have_names_matching_their_help` | done; help text only checked to be somewhere in the markup |
| T AC2/E2.1 | `IndexPageTests.Inputs_have_unique_labels` | done (B4 caught) |
| T AC2 dialog inputs | `ItemsToKeepModalTests.Value_inputs_have_unique_labels` | done |
| T AC2 Save | `SaveModalTests.Name_label_points_to_the_input_and_the_error_uses_the_readable_colour` | done |
| T AC3/E3.1 | `StylesheetTests.Text_colours_meet_4_5_to_1` | done for the planned pairs; button states missing (Q1) |
| T AC4 | `IndexPageTests.Add_values_to_keep_is_secondary` | done |
| T AC5 | `IndexPageTests.Selected_entry_is_marked_by_class_icon_and_aria_current` | done (B8 caught) |
| T AC6 | `StylesheetTests.Loader_stops_under_reduced_motion` | done (B9 caught) |
| extra | `StylesheetTests.Faded_text_is_not_dimmed_with_opacity` | P2, recorded |
| unplanned | `site.css` hover rules now also apply to disabled buttons | Q2 |

Work packages: every changed source, test and doc file is in WP1's list. `docs/work/TRACKER.md` is the PM's workflow record, not WP code.

### Coverage and CRAP
There is no coverage tool in this project: no `quality.coverage`, and no coverlet or code-coverage package in `DBAnonymizer.Tests.csproj`. The change is Razor markup and CSS only, with no new C# logic. I relied on the breaks.

### Mutation testing
Not run: no mutation framework is set up (`quality` is not configured).

### Breaks
File: `.work/BUG-001-accessibility-gaps/docs/work/BUG-001-accessibility-gaps/reviews/qa-r1-breaks.json`. Tests run for every break: `dotnet test --project tests/DBAnonymizer.Tests --filter-class DBAnonymizer.Tests.IndexPageTests --filter-class DBAnonymizer.Tests.ItemsToKeepModalTests --filter-class DBAnonymizer.Tests.StylesheetTests`.

| # | Break | File:line | Result |
|---|---|---|---|
| B1 | AC1/E1.1: Tables `aria-current` inverted | src/Pages/Index.razor:109 | caught: Tables_rows_are_buttons_that_select_the_table |
| B2 | AC1: `@onclick` on the `<small>` in the Columns row | src/Pages/Index.razor:145 | caught: Only_buttons_and_links_have_click_handlers |
| B3 | AC2: Remove aria-label no longer numbered | src/Components/ItemsToKeepModal.razor:28 | **SURVIVED** (Q4) |
| B4 | AC2: `id="replaceType"` removed | src/Pages/Index.razor:158 | caught: Inputs_have_unique_labels |
| B5 | step 2: `aria-describedby="addHelp"` removed | src/Pages/Index.razor:181 | **SURVIVED** (Q5) |
| B6 | AC3: `.btn-success` base back to `#28a745` | src/wwwroot/css/site.css:388 | caught: Text_colours_meet_4_5_to_1 (white, .btn-success) |
| B7 | AC3: `.btn-primary:hover, :focus` back to `#007bff` | src/wwwroot/css/site.css:376 | **SURVIVED** (Q1) |
| B8 | AC5: check icon on the unselected Selected rows | src/Pages/Index.razor:239 | caught: Selected_entry_is_marked_by_class_icon_and_aria_current |
| B9 | AC6: media query on `no-preference` | src/wwwroot/css/loader.css:227 | caught: Loader_stops_under_reduced_motion |
| B10 | step 1: Columns `aria-current` inverted | src/Pages/Index.razor:138 | **SURVIVED** (Q3) |

10 breaks: 6 caught, 4 survived. I chose them apart from the Tester's B1-B7. Every file in the scratch copy was put back.

## Checked and fine
- No stray click handlers: every `@onclick` in `src` is on a `<button>` or an `<a href>`.
- `aria-current="@(cond ? "true" : null)"` drops the attribute when the row is not selected. B1, B8 and B10 confirm the attribute renders.
- The `ItemsToKeepModal` `for` loop takes `item` per iteration, so the Remove closure captures the right object (`Add_and_remove_are_buttons` checks `b`, `""`).
- `#jsonContainer .json-formatter-*` (1,1,0) beats the library's dark-theme rules (0,3,0). The JSON viewer sits on the `.blazored-modal` `#111`→`#555` gradient, so testing it on `#555` is right.
- The `StylesheetTests` `Rule` helper merges every rule that lists the exact selector, last value wins, and strips `!important`. The WCAG luminance formula is correct.
- No skipped or focused tests, no swallowed exceptions, and no assertions only on mocks in the new or changed tests.

Restored: yes
