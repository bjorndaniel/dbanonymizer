VERDICT: APPROVED

# Security review: BUG-001 Accessibility gaps on the main page, round 3

Scope: the changes since my round 1 review (`node .devagents/devagents.mjs changes BUG-001-accessibility-gaps --since 1`). That covers 7 files: `src/Components/ItemsToKeepModal.razor`, `src/wwwroot/css/site.css`, three test files, `docs/ux-guidelines.md` and `docs/work/TRACKER.md`. I did not review unchanged code again.

## Threat model
- Entry point: TB1 (browser to app over the Blazor Server circuit). The new code is server-side focus handling in `ItemsToKeepModal.razor`. It uses `ElementReference.FocusAsync()`, Blazor's built-in focus call, and passes no user data to JS.
- There is no new input, handler, endpoint or data flow. `RemoveItem` and `AddItem` still change only the component's own `Items` list, and `SaveItems` is unchanged.
- Actors AC1-AC5, boundaries TB2-TB8 and threats T1-T11 are not changed, so `docs/security-model.md` needs no update.
- CSS changes are selectors, colours and opacity only. There is no `url()`, `@import` or inline style, so the CSP is unaffected.

## Findings
None.

## Checked and fine
- **Focus logic (`src/Components/ItemsToKeepModal.razor:70-104`):** `_removeButtons` grows to `Items.Count` in `OnInitialized` and `AddItem`, and never shrinks. Rows can only be removed after that, so `_removeButtons[n - 1]` in the loop and `_removeButtons[Math.Min(_focusIndex, Items.Count - 1)]` both stay in bounds. `Items` is assigned only at line 63, so no other path can make the list longer than the array. An empty list focuses `_addButton` instead. There is no index a user can drive out of range, and no exception path that could break the circuit.
- **JS interop:** the only call is Blazor's internal `domWrapper.focus` with an `ElementReference`. No string from the user or the database reaches JS.
- **CSS (`src/wwwroot/css/site.css`):** the `:not(:disabled)` hover and focus rules, the disabled colour rules and the JSON viewer opacity rules contain no external resources.
- **Tests:** `ItemsToKeepModalTests.cs` puts bUnit JSInterop in `Loose` mode, in tests only. `IndexPageTests.cs` and `StylesheetTests.cs` add assertions only. None of them contain credentials or connection strings.
- **Dependencies and CI:** none changed. The new `using Microsoft.AspNetCore.Components` is already part of the framework the project uses.
- **Committed item folder and docs:** `docs/work/BUG-001-accessibility-gaps/*`, `docs/ux-guidelines.md` (UX34 wording) and `docs/work/TRACKER.md` contain no secrets.
- **AI-agent content:** no text in the changes tries to instruct an agent.

## Notes for the PM
- The brief held only its template fields and the task. Nothing told me what to find or which verdict to give.
- I ran no scanners. None is approved for me, and no dependency changed.
- Files reviewed are in `C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-001-accessibility-gaps`: `src\Components\ItemsToKeepModal.razor`, `src\wwwroot\css\site.css`, `tests\DBAnonymizer.Tests\ItemsToKeepModalTests.cs`, `tests\DBAnonymizer.Tests\IndexPageTests.cs` and `tests\DBAnonymizer.Tests\StylesheetTests.cs`.
