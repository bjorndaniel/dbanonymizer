# Implementation: BUG-001 Accessibility gaps on the main page — WP1

## Round 1
**Plan steps covered:** WP1 steps 1-12 (extras included, D2)
**Addresses findings:** P1, P2, P3, P4, P5, P7 (plan-r1)
**Disputes findings:** none

### Files changed
| File | Change |
|------|--------|
| `src/Pages/Index.razor` | modified: row buttons, labels, aria, `btn-secondary`, check marker |
| `src/Components/ItemsToKeepModal.razor` | modified: Add value / Remove buttons, labelled inputs |
| `src/Components/SaveModal.razor` | modified: label for, `text-danger-app` |
| `src/Pages/_Host.cshtml` | modified: dismiss button |
| `src/wwwroot/css/site.css` | modified: colours, `.list-item-button`, button overrides, JSON viewer |
| `src/wwwroot/css/loader.css` | modified: reduced motion |
| `tests/DBAnonymizer.Tests/IndexPageTests.cs` | modified: row button helper, 6 new tests |
| `tests/DBAnonymizer.Tests/ItemsToKeepModalTests.cs` | added |
| `tests/DBAnonymizer.Tests/SaveModalTests.cs` | added |
| `tests/DBAnonymizer.Tests/StylesheetTests.cs` | added |
| `docs/ux-guidelines.md` | modified: K1-K7 removed, UX12/14/27/30/31/33, revision |
| `README.md` | modified: keyboard, italic columns, white ban button, Add value, Remove |

### Deviations from plan
- P1: `.json-formatter-children.json-formatter-empty` and `.json-formatter-preview-text` overridden to `#e0e0e0`, opacity 1. Only the preview-text selector is checked by the test (the combined selector is not an exact-match rule); the empty one has the same colour.
- P2: `.column-not-text` is tested on `#555`, `#626262` and the selected background, and for no `opacity`.
- P4: `td p-0`, button padding `0.25rem`.
- JSON tints chosen: number `#d6ccff`, boolean `#ffc2e3`, bracket `#c8d4ff`, key and url `#99d6ff`.
- P5 (manual check): at the UX review, show `#blazor-error-ui`, Tab to Reload and Dismiss, Enter dismisses, text is readable. Not automatable (bUnit cannot render `_Host`).
- P7: the plan's line references were not used.
- `tests/.../IndexPageTests.cs` is LF; kept.

### Commands run
- `dotnet run` in `tests/DBAnonymizer.Tests` → 175 total, 0 failed, 1 skipped (TCP-only test)
- `dotnet format src/DBAnonymizer.sln --verify-no-changes` → only the 2 allowed diffs (CG81)

## Round 2
**Addresses findings:** C1, C2, C3, Q2, U1, U2, U3
**Disputes findings:** none

### Files changed
| File | Change |
|------|--------|
| `src/wwwroot/css/site.css` | modified: hover/focus scoped to enabled buttons, disabled primary/success keep the base colour, preview text shown at opacity 1 only on row hover |
| `src/Components/ItemsToKeepModal.razor` | modified: focus moves after Remove (U2) |
| `tests/DBAnonymizer.Tests/StylesheetTests.cs` | modified: summary reworded, opacity check follows the hover rule |
| `tests/DBAnonymizer.Tests/ItemsToKeepModalTests.cs` | modified: loose JS interop, focus test |
| `docs/ux-guidelines.md` | modified: UX34 "dimmed" to "unusable (italic)" |

### Findings addressed
- C1, Q2, U1: fixed (`:not(:disabled):not(.disabled)` plus disabled rules).
- C2: fixed as suggested; the library's hidden-until-hover preview is kept.
- C3, U3: fixed.
- U2: fixed; after Remove, focus goes to the previous row's Remove button (first row if none before), or Add value when empty. Test counts the JS focus calls.

### Deviations from plan
- none

### Commands run
- `dotnet run` in `tests/DBAnonymizer.Tests` → 176 total, 0 failed, 1 skipped
- `dotnet format src/DBAnonymizer.sln --verify-no-changes` → only the 2 allowed diffs (CG81)

## Round 3
**Addresses findings:** U6 (ux-r2)
**Disputes findings:** none

### Files changed
| File | Change |
|------|--------|
| `src/wwwroot/css/site.css` | modified: `#jsonContainer .json-formatter-children.json-formatter-empty` gets `opacity: 1` in its own rule |
| `tests/DBAnonymizer.Tests/StylesheetTests.cs` | modified: asserts `opacity: 1` on the empty-children selector |

### Findings addressed
- U6: fixed as suggested. The empty-children rule (specificity 1,2,0) beats the library's `.json-formatter-dark.json-formatter-row .json-formatter-children.json-formatter-empty` (0,4,0) opacity 0.5. The preview text stays hover-only.

### Deviations from plan
- none

### Commands run
- `dotnet test --filter FullyQualifiedName~StylesheetTests` in `tests/DBAnonymizer.Tests` → 29 passed, 0 failed
- `dotnet format src/DBAnonymizer.sln --verify-no-changes --include tests/DBAnonymizer.Tests/StylesheetTests.cs` → clean
- CSS formatter: none configured in the repo (no prettier config or node_modules), so none run
