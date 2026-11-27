VERDICT: APPROVED

# Code review: FEAT-001 Warning when hosted protections are off, round 1

**Reviewed:** diff vs base_commit 5cd9337 + untracked files
**Reviewer:** Gordon (code-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| C1 | minor | src/Data/ProtectionCheck.cs:15 | `var disabled = new List<DisabledProtection>();` departs from CG38 (`should`): new code uses collection expressions for empty collections. | Use `List<DisabledProtection> disabled = [];`. |
| C2 | minor | docs/security-model.md (T4 row, also T3) | T4 still cites `ConnectionGuard.cs:13-18, 48-59`. After this change the list is at lines 18-22 and the authentication checks at 52-63, so the line references are now out of date. T3 cites the file without lines, which is fine. | Update T4's line references to match the current file, or drop the line numbers as T3 does. |
| C3 | nit | tests/DBAnonymizer.Tests/ProtectionCheckTests.cs:31-33 | `Development_settings_show_no_warning` passes `isDevelopment: true`. The helper returns `[]` before it reads the options, so binding `appsettings.Development.json` has no effect on the result. The bUnit test `Shows_nothing_in_development` covers the real case. | Optional: drop the binding and assert directly on `GetDisabledProtections(Options(false, 0, 0), true)`, or keep it as it is. |
| C4 | nit | src/Data/ConnectionGuard.cs:15-21, 56-59 | The why-comment sits on `AllowedAuthentication`, but the explicit check at line 56 does the rejection, which makes removing the item from the list a fallback. This is correct and defensive. | Optional: move the comment, or add a short one at the explicit check. |

## Checked and fine
- The guard change: under restriction, `ActiveDirectoryServicePrincipal` (both spellings) is rejected before `ParseDataSource`/DNS. The message is generic and has no `RunLocally` (plan review P2). When unrestricted, the early return on line 47 still lets it through (E3.2).
- `<= 0` in `ProtectionCheck` matches how the code applies the limits (`AnonymizerService.cs:131,354` uses `> 0`). The negative-value tests are consistent with this (P1).
- The component: the options and environment are read once in `OnInitialized`. It has no subscriptions, so no `Dispose` is needed (CG33). Nothing renders when the list is empty. Razor encodes the output, with no `MarkupString`. `DBAnonymizer.Components` is already in `_Imports.razor` (CG13).
- Layout: `<ProtectionsWarning />` is the only change and sits before `@Body` inside `.cover-container`.
- CG10, CG15, CG16, CG25, CG37, CG54, CG56, CG60 are followed: a static pure helper in `src/Data`, the record in the same file, file-scoped namespace, no logging, a sealed record, behaviour-sentence test names, and no mocking library.
- The tests: `ProtectionsWarningTests` disposes asynchronously (needed by `MediaQueryService`). The appsettings walk-up fails with a clear message.
- I ran the ProtectionCheck, ProtectionsWarning and ConnectionGuard test classes: 65 passed.
- README Settings, the project structure, the UX16 row and the security-model AC1/TB4/TB7/T3/T4/T18 and open questions 1 and 4 match the code.
