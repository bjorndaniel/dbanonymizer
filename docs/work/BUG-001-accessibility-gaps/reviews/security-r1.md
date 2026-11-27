VERDICT: APPROVED

# Security review: BUG-001 Accessibility gaps on the main page, round 1

## Threat model
- Entry point: TB1 (browser to app over the Blazor Server circuit). The diff changes markup only. Handlers move from `<td>`/`<i>` to `<button>`/`<a href>` and call the same C# methods with the same arguments. There is no new input, handler, JS interop call or endpoint.
- Data rendered: table, column and config names and replace types, which come from the database or from localStorage. These fall under T11 (XSS through DB-supplied names). They now also appear in `aria-label`/`title` attributes and inside the new list buttons.
- Actors AC1-AC5, boundaries TB2-TB8 and the access model are not touched. No actor, permission, boundary or threat changes, so `docs/security-model.md` needs no update.
- CSP (`src/Startup.cs:49-51`) is unchanged. No inline script is added and no inline style either (`style=` attributes were removed from `ItemsToKeepModal.razor`).

## Findings
None.

## Checked and fine
- **XSS (T11):** `aria-label="Delete @config.Name"` (`src/Pages/Index.razor:49`), the new `title` attributes, the `aria-label="Value to keep @n"` / `"Remove value @n"` attributes (`src/Components/ItemsToKeepModal.razor`), and the names rendered inside `.list-item-button` all go through Razor attribute or text encoding. No `MarkupString` was added. `aria-current` is either the literal `"true"` or null, so the attribute is omitted.
- **Behaviour at the boundary:** `TableSelected`, `ColumnSelected`, `ReplaceObjectSelected`, `AddItem`, `RemoveItem`, `DeleteConfig` and `ShowItemsToKeepModal` get the same arguments as before. The `for` loop in `ItemsToKeepModal.razor` captures `item` per iteration, so Remove deletes the right entry, and the test checks this. Disabled states (`IsAddDisabled`, `IsItemsToKeepDisabled` and the others) are unchanged.
- **Error banner (`src/Pages/_Host.cshtml:33`):** the dismiss control is now a `type="button"` with the `.dismiss` class, which Blazor's script still targets. The `<environment>` split between detailed and generic messages is unchanged, so no extra error detail is exposed.
- **CSS (`site.css`, `loader.css`):** colours, a focus outline and a reduced-motion media query only. No `url()`, `@import` or external resources.
- **Tests:** `ItemsToKeepModalTests.cs`, `SaveModalTests.cs` and `StylesheetTests.cs` contain no credentials or connection strings. Integration tests use the existing `_db.ConnectionString` fixture. `StylesheetTests` reads only repo CSS files found under `src/wwwroot/css`.
- **Dependencies and CI:** none changed. No manifest, lockfile, workflow or infrastructure file is in the diff.
- **Secrets and committed item folder:** `docs/work/BUG-001-accessibility-gaps/*`, `README.md`, `docs/ux-guidelines.md` and `docs/work/TRACKER.md` contain no secrets.
- **AI-agent content:** no text in the diff tries to instruct an agent.

## Notes for the PM
- The brief held only its template fields and the task. Nothing told me what to find or which verdict to give.
- I ran no scanners. The project has no approved scanner for me, and this change touches no dependency.
- Files reviewed are all in `C:\Projects\bjorndaniel\dbanonymizer\.work\BUG-001-accessibility-gaps`: `src\Pages\Index.razor`, `src\Components\ItemsToKeepModal.razor`, `src\Components\SaveModal.razor`, `src\Pages\_Host.cshtml`, `src\wwwroot\css\site.css`, `src\wwwroot\css\loader.css` and `src\Startup.cs` (the CSP), plus the new files under `tests\DBAnonymizer.Tests\`.
