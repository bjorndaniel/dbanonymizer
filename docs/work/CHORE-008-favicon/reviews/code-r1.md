VERDICT: APPROVED

# Code review: CHORE-008 Favicon from bjorndaniel.se, round 1

**Reviewed:** diff vs base_commit 1d3f4fa + untracked files
**Reviewer:** Gordon (Code Reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| C1 | nit | tests/DBAnonymizer.Tests/FaviconTests.cs:40 | `var links = new List<Dictionary<string, string>>();` followed by a foreach. CG38 (should) asks for a collection expression for an empty collection, and a LINQ projection would be simpler anyway. | Optional: `return [.. LinkTagRegex().Matches(Head()).Select(tag => AttributeRegex().Matches(tag.Value).ToDictionary(a => a.Groups[1].Value, a => a.Groups[2].Value))];` |

## Checked and fine
- I computed the SHA-256 of all five vendored files on disk. Every one matches the plan's table, and the SVG has LF line endings (0 CR, 5413 bytes).
- `git check-attr` reports `binary` as set for `favicon.ico` and `img/icons/**`. The rules are scoped to those paths, so the tracked `open-iconic.svg` is not affected.
- `_Host.cshtml`: the five links are relative and resolve through `<base href="~/" />`. There is no manifest link and no inline script (CG14). The CSP is untouched.
- No other `favicon.ico` and no stray references under `src`, outside bin and obj (E1.2).
- FaviconTests follows the walk-up pattern of `StylesheetTests`. It is `sealed partial` with `[GeneratedRegex]`, its names follow CG54, and it uses a `[Theory]` for the hash table. The assertions use exact values, so they would catch a wrong file or a wrong attribute.
- The README tech stack lists the vendored icons (CG40). The project-structure line `wwwroot/  # Bootstrap, icons, CSS, JS` already covers the new folder (CG62).
- The SVG is used only as a `mask-icon` and is never inlined, so its DOCTYPE reaching an external DTD is not fetched or run in the page.

## Notes for the PM
- The test report says the Tester's dev server on port 5199 (DBAnonymizer.exe) is still running. Please stop it before the worktree is cleaned up.
