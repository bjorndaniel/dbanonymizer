# UX guidelines: DB Anonymizer

**Last updated:** 2026-11-27, by CHORE-004

## Product and users
Developers and DBAs copy a production SQL Server database to a test or development environment, then use DB Anonymizer to replace the personal data in it. It is a single-page Blazor Server app. It runs either as a public hosted instance with no sign-in, or locally. People use it in a desktop browser at a desk, in a window at least 1280px wide. The top tasks are: connect, build the replace list, preview a column, execute safely, and save or load a config. Execute overwrites data and cannot be undone, so the UI must never surprise the user.

## Sources
| Source | Where | Decides |
|--------|-------|---------|
| User decisions | `docs/work/CHORE-004-ux-guidelines/status.md` D1, D2, D3 | D1: desktop browsers, keep the current look, WCAG 2.2 AA, English. D2: dark theme only. D3: the existing UI's gaps are known issues, fixed in a later item; minimum supported width 1280px. |
| README | `README.md` (Using the application, Replace types, Saving and loading) | The flow, the terms, what each control does |
| The UI in code | `src/wwwroot/css/site.css`, `src/wwwroot/css/loader.css`, Bootstrap 4.3.1 (`src/wwwroot/css/bootstrap/`), open-iconic, Blazored.Modal 7.3.1, `src/Pages/Index.razor`, `src/Components/*.razor`, `src/Shared/MainLayout.razor` | Look, components, patterns |
| Default rules | `.devagents/ux-defaults.md` | Everything the sources above leave open |
| WCAG 2.2 AA | w3.org/TR/WCAG22 | Accessibility target |

## Principles
| ID | Guideline | Source |
|----|-----------|--------|
| UX1 | One page, one flow: connect, then pick table and column, choose a replace type, add to the replace list, then Execute. New features fit into the step and panel they belong to. They do not add pages or navigation unless the request needs them. | code (`Index.razor`), README |
| UX2 | Safe by default. Nothing writes to the database except Execute, and only after the typed confirmation. Connect, the example preview and the pre-run check stay read-only. | code, README |
| UX3 | Users are technical. SQL Server terms (connection string, `schema.table`, data types, NULL) are fine. Every message still says in plain words what happened and what to do next. | README, default rules |
| UX4 | Keep the current look. New UI reuses the existing classes, components and patterns of its neighbours. | D1, code |
| UX5 | Show state, don't make users remember it. The connected database and server stay visible. Selections and the replace list are always on screen. Every action reports its result. | code (`Index.razor:59-68`), default rules |

## Look
| ID | Guideline | Source |
|----|-----------|--------|
| UX10 | Dark theme only: white text on the `#111` to `#555` gradient (`html, body` in `site.css`). There is no light mode, and the UI does not follow the system's light or dark setting. New colours go in `site.css` as named classes, not inline `style` attributes or one-off hex values. | D2, D1, code |
| UX11 | Bootstrap 4.3.1 components and utilities, with Bootstrap 4 class names and attributes (`ml-*`, `float-right`, `form-group`, `data-toggle`). Never Bootstrap 5 names. | code |
| UX12 | Button colour follows role. `btn-primary` (blue) is for the main or safe action (Connect, Save). `btn-danger` (red) is for actions that overwrite or delete data (Execute, delete config). `btn-secondary` (white with `#333` text, from `site.css`) is for neutral actions and Cancel. Red is never used for a non-destructive action. `site.css` overrides `btn-primary` and `btn-success` with darker blues and greens so their white labels reach 4.5:1 (UX33). | code, default rules |
| UX13 | Icons are open-iconic (`oi oi-*`) only. No other icon set is added. | code |
| UX14 | Existing state classes: `.row-selected` for the selected list row, `.column-not-text` (italic) for items that can't be used, `.text-muted-app` and `.column-type` for secondary text, `.text-danger-app` for an error on the dark background, `.text-warning` for a caution next to its cause. A selected row also shows a check icon and `aria-current="true"` (UX34). Non-usable items always come with text or a `title` that gives the reason. | code (`site.css`, `Index.razor`) |
| UX15 | Long work uses the existing loader (`loader.css`, shown with `ShowLoading`) together with step messages (UX25). No second spinner style. | code |
| UX16 | A warning about server state that affects everyone (not one action) is a Bootstrap `alert alert-warning` at the top of the layout, with an `oi-warning` icon (`aria-hidden`), a bold first sentence and what to do. It is not dismissible, and is used only for configuration problems. | FEAT-001 |

## Components and patterns
| ID | Guideline | Source |
|----|-----------|--------|
| UX20 | Screen layout. The top row holds the connection string and the actions (Connect, Execute, Save config, Load config) with the connection summary. Below it come the status line, then Messages, then four panels: Tables, Columns, Replace settings, Selected. New controls go in the panel of their step. | code, README |
| UX21 | Top-level and dialog actions have verb labels (`Connect`, `Save config`, `Delete`), never `OK`. Icon-only buttons are allowed only in the Replace settings stack. They have help text under them and an accessible name (UX32). | code, default rules |
| UX22 | Disable a control when its action can't run: a run is in progress, there is no connection, the connection string changed, the list is empty, nothing is selected. Say why next to it, as the text-column hint (`Index.razor:177`) and the connection-changed warning (`Index.razor:66`) do. | code, default rules |
| UX23 | Dialogs use Blazored.Modal with `HideHeader`, `HideCloseButton` and `DisableBackgroundCancel`, and keep its focus trap on. Content sits in `.large-modal`: an `h3` title and a one-line description at the top, then the primary action and `Cancel` at the bottom right. Edits happen on a copy, so `Cancel` throws them away and changes nothing. | code (`SaveModal.razor`, `ItemsToKeepModal.razor`) |
| UX24 | Only destructive actions ask for confirmation. Execute shows the database, server, rows per table, skipped entries and warnings, then asks the user to type the database name. Deleting a saved config confirms with its name. Nothing else confirms. The current mechanism is the browser's native `prompt`/`confirm`, because the CSP allows no inline script. | code (`Index.razor:340-348, 483-492, 522-552`), default rules |
| UX25 | Feedback goes through `MessageService`. Each message shows in the status line (cleared after 3 s), the footer, and the Messages log (newest first, timestamped, last 100). Long work sends a message for each step (`Checking...`, `Generating...`, `Updating...`) and a final result. Anything the user must act on stays readable after 3 s: in Messages, or next to its cause. | code (`Index.razor:554-594`, `AnonymizerService.cs`) |
| UX26 | Errors in a form field appear right under the field (`small.form-text`), and the entered value is kept (as in `SaveModal.razor:21-24`). Other errors are status messages. A message states what failed, then the fix (`Could not connect. Check the server name ...`). A raw exception text may only follow such a sentence. | code, default rules |
| UX27 | Lists are `table-dark table-striped table-hover` tables with one row per item. Each row holds a full-width `.list-item-button` `<button>`. Selecting a row marks it `.row-selected`, with a check icon and `aria-current="true"` on its button. Filters apply on Enter and ignore case. An empty list says what to do or that nothing is there (`No saved configs`). | code, README, default rules |
| UX28 | Choices use the Bootstrap 4 dropdown, and the current choice is visible (today as `Selected replace type:` below it). A new dropdown shows its current value on the button or right below it. | code, default rules |
| UX29 | Keep the user's work. Entering, removing or loading items never clears the replace list without warning. A run keeps the skipped entries. Configs are stored only in the browser's local storage (`ConfigStore`), and saving under an existing name replaces it, as the help text says. | code (`Index.razor:497-508`, `SaveModal.razor:21`) |

## Accessibility
| ID | Guideline | Source |
|----|-----------|--------|
| UX30 | The target is WCAG 2.2 AA for every new or changed screen. The gaps K1-K7 were fixed in BUG-001. Only K8 remains under Known issues. | D1, D3 |
| UX31 | Everything clickable is a `<button>` or an `<a href>`, so it can be reached with Tab and operated with Enter or Space. A new click handler never goes on a `<td>`, `<tr>`, `<i>` or `<span>`. Bootstrap's focus ring stays visible: no `outline: none` or `box-shadow: none` on `:focus`. | WCAG 2.1.1, 2.4.7, default rules |
| UX32 | Every input has a `<label for>` or an `aria-label` that is unique on the page. Every icon-only button has an `aria-label` (and a `title`) that matches its help text. Decorative icons get `aria-hidden="true"`. | WCAG 1.1.1, 1.3.1, 4.1.2 |
| UX33 | Text contrast is at least 4.5:1 against the lightest background behind it, which is `#555` at the bottom of the gradient. Icons, borders and focus rings need at least 3:1. Check new colour pairs before use. `StylesheetTests` checks the colour pairs in `site.css`. Failing colours from before BUG-001 are not reused for new text. | WCAG 1.4.3, 1.4.11 |
| UX34 | Colour is never the only signal. Selected, unusable (italic), warning and replace-type states also carry text, an icon or a `title` (as the F, L and F&L abbreviations do). | WCAG 1.4.1, default rules |
| UX35 | New animation stops under `prefers-reduced-motion: reduce`. Progress is also given as text, through UX25 messages. | WCAG 2.3.3 (AAA, adopted as a default rule), 4.1.3 |

## Content and language
| ID | Guideline | Source |
|----|-----------|--------|
| UX40 | English only (`<html lang="en">`). The text lives in the `.razor` and `.cs` files. There is no translation mechanism, and none is added unless a request asks for one. | D1, code |
| UX41 | Use the README's terms, the same in the UI, in messages and in the README: connection string, Connect, table (`schema.table`), column, replace type, replace list (the Selected panel), values to keep, Execute, config (Save config, Load config), Messages. A change that adds or renames a term updates the README in the same item. | README, code |
| UX42 | Sentence case for headings, labels and buttons. Action labels start with a verb. Labels are short and specific. | code, default rules |
| UX43 | Messages are one or two short sentences ending in a full stop. Progress messages end in `...`. They name the user's objects (database, server, table, column, config). No "please", no blame. | code (`AnonymizerService.cs`), default rules |
| UX44 | Times in the Messages log are local `HH:mm:ss`. Row counts are plain integers. | code (`Index.razor:567`) |

## Layout and platforms
| ID | Guideline | Source |
|----|-----------|--------|
| UX50 | Current desktop Chrome, Edge, Firefox and Safari, in a window at least 1280px wide. Narrower windows and mobile are not supported. Check new UI at 1280x800 and 1920x1080. | D1, D3 |
| UX51 | Keep the existing breakpoints in `site.css` (`.cover-container` widths at 30, 35 and 60em, with `min-width: 75em` at 60em and up) and the panel grid `col-12 col-md-6 col-lg-3`. New UI fits inside `.cover-container` at 1280px and must not widen the page beyond it. | code, D3 |
| UX52 | Blazor Server: show the working state (disable the control, send a status message) before the first `await` of a slow action, so the user sees feedback right away. The standard `#blazor-error-ui` banner and the reconnect UI handle a lost connection. | code (`Index.razor:452-453`) |
| UX53 | Follow the web's conventions. Enter in a field runs that field's action (connection string: Connect, filters: filter). Use native controls. Links that leave the app open in a new tab. | code, default rules |

## Known issues
Gaps in the existing UI against these guidelines, accepted for now and to be fixed in a separate item (D3). K1-K7 were fixed in BUG-001.

| ID | Guideline | Issue | Location |
|----|-----------|-------|----------|
| K8 | UX51 | `.cover-container` hides its scrollbars, so below its 1200px minimum width content can be cut off with no visible scrollbar. Outside the supported range (UX50); listed so the later item can decide whether to show the scrollbars. | `src/wwwroot/css/site.css` |

## Open questions
1. **Not checked in the running app.** These guidelines come from the code, the README and the user's decisions. No browser tools were available in this session, so the running app was not inspected. The first UX review with the preview should confirm the Known issues and the 1280px layout.

## Revisions
- 2026-11-27 CHORE-004: first draft from the code, the README, D1 and the default rules.
- 2026-11-27 CHORE-004: revised with the user's answers. Dark only confirmed (D2, UX10). The existing gaps moved to Known issues, to be fixed in a later item, and the minimum supported width set to 1280px (D3, UX30, UX50, UX51).
- 2026-11-27 FEAT-001: added UX16, the page-level warning banner.
- 2026-11-27 BUG-001: fixed K1-K7 (buttons for clickable rows, names and labels, contrast, `btn-secondary` for "Add values to keep", selected-entry marker, reduced motion). UX12, UX14, UX27, UX30, UX31 and UX33 updated.
