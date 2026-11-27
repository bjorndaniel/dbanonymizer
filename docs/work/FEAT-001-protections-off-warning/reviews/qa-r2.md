VERDICT: APPROVED

# QA review: FEAT-001 Warning when hosted protections are off, round 2

**Reviewed:** the changes since round 1 (`node .devagents/devagents.mjs changes FEAT-001-protections-off-warning --since 1`): `src/Data/ProtectionCheck.cs`, `tests/DBAnonymizer.Tests/ProtectionCheckTests.cs`, `tests/DBAnonymizer.Tests/ProtectionsWarningTests.cs`, `docs/security-model.md` (T4 row), and `docs/work/TRACKER.md` (the PM's record).
**Reviewer:** Agnes (qa-reviewer)

## Earlier findings
| ID | Status | Evidence |
|----|--------|----------|
| Q1 | resolved | The Tester added `ProtectionCheckTests.Smallest_valid_limit_of_one_is_not_off` with cases (1, 1000000) and (2, 1). Both of my round 1 survivors, B2 and B3, are now caught by this test. |
| Q2 | resolved | The Tester added `ProtectionsWarningTests.Shows_the_banner_outside_development` for Staging and Production. It renders the real component and asserts `.protections-warning` is there. B4 (`IsDevelopment()` to `!IsProduction()`) is now caught. |
| Q3 | resolved | The layout test now asserts that `protections-warning` comes before `page-body` in the markup. B8 (banner moved after `@Body`) is now caught. |
| Q4 | resolved | The T4 row now cites `ConnectionGuard.cs:18-22, 52-66`. I checked the file: lines 18-22 are the `AllowedAuthentication` list, and lines 52-66 are the Integrated Security, service principal, allow-list and User ID checks. |

## Findings
None.

## QA evidence
Assurance: standard. `quality` is not configured in `.devagents/config.json`: there is no mutation, coverage or complexity tool.

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| Step 1 Helper (changed this round) | `src/Data/ProtectionCheck.cs:14` (collection expression, C1/CG38), `:21` (RestrictConnections text) | done. The text now starts with "allows", which differs from plan step 1. This was done for UX finding U1 and is recorded in `implementation/WP1.md` round 2. No other code or doc quotes the text (grep). |
| Step 5 Security model (changed this round) | `docs/security-model.md` T4 row | done (Q4) |
| AC1 extra (Staging theory, missing in round 1) | `ProtectionsWarningTests.Shows_the_banner_outside_development` | ok |
| AC1 boundary (Q1) | `ProtectionCheckTests.Smallest_valid_limit_of_one_is_not_off` | ok |
| AC2 / Step 3 order (Q3) | `ProtectionsWarningTests.Layout_still_renders_the_page_when_every_protection_is_off` | ok |
| All other steps and Tests rows | unchanged since round 1 | covered in `reviews/qa-r1.md` |

There is no unplanned production change. Every changed file is still owned by WP1, except `TRACKER.md`, which is the PM's record. The new tests:
- call the real `ProtectionCheck` and `ProtectionsWarning`/`MainLayout`;
- assert observable output;
- have no skip or focus, no mocks of the unit under test, no catch-and-ignore and no tautologies.

### Coverage and CRAP
This project has no coverage tool (none installed, and `quality.coverage` is not set).

### Mutation testing
Not run: `quality.mutation` is not set up. Instead I re-ran the round 1 survivors and added one break for the one changed function that has logic.

### Breaks
Command: `node .devagents/devagents.mjs breaks FEAT-001-protections-off-warning .work/FEAT-001-protections-off-warning/docs/work/FEAT-001-protections-off-warning/reviews/qa-r2-breaks.json`
Tests run: `dotnet test --project tests/DBAnonymizer.Tests --filter-class DBAnonymizer.Tests.ProtectionCheckTests --filter-class DBAnonymizer.Tests.ProtectionsWarningTests --filter-class DBAnonymizer.Tests.ConnectionGuardTests`

| # | Break | File:line | Tests run | Result |
|---|---|---|---|---|
| B2 | r1 survivor: runs `<= 0` to `<= 1` | `src/Data/ProtectionCheck.cs:23` | the three classes | caught: `Smallest_valid_limit_of_one_is_not_off(runs: 1, ...)` |
| B3 | r1 survivor: rows `<= 0` to `<= 1` | `src/Data/ProtectionCheck.cs:27` | the three classes | caught: `Smallest_valid_limit_of_one_is_not_off(runs: 2, ...)` |
| B4 | r1 survivor: `IsDevelopment()` to `!IsProduction()` | `src/Components/ProtectionsWarning.razor:20` | the three classes | caught: `Shows_the_banner_outside_development` |
| B8 | r1 survivor: banner moved after `@Body` | `src/Shared/MainLayout.razor:6` | the three classes | caught: `Layout_still_renders_the_page_when_every_protection_is_off` |
| B11 | changed function: Development early return removed | `src/Data/ProtectionCheck.cs:15` | the three classes | caught: `Development_settings_show_no_warning` |

5 breaks: 5 caught, 0 survived. The tool put every file in the scratch copy back.

## Checked and fine
- The new order assertion is not vacuous: `layout.Find(".protections-warning")` runs before it and throws if the banner is missing, so an `IndexOf` result of -1 cannot pass it.
- The Production case in the new theory overlaps the existing `Names_the_protection_that_is_off_in_production`. That is harmless.

## Notes for the PM
- The brief contained only its template fields and the task. Nothing in it or in any file told me what to find or which verdict to give.
- Breaks file written: `C:\Projects\bjorndaniel\dbanonymizer\.work\FEAT-001-protections-off-warning\docs\work\FEAT-001-protections-off-warning\reviews\qa-r2-breaks.json`
- Save this review as `C:\Projects\bjorndaniel\dbanonymizer\.work\FEAT-001-protections-off-warning\docs\work\FEAT-001-protections-off-warning\reviews\qa-r2.md`

Restored: yes
