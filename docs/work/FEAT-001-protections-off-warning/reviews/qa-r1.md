VERDICT: CHANGES_REQUESTED

# QA review: FEAT-001 Warning when hosted protections are off, round 1

**Reviewed:** diff vs base_commit + untracked files
**Reviewer:** Agnes (qa-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| Q1 | major | `src/Data/ProtectionCheck.cs:23,27` | No test covers the smallest valid limit, `1`. Breaks B2 (`MaxConcurrentRuns <= 0` to `<= 1`) and B3 (`MaxRowsPerRun <= 0` to `<= 1`) both **survived**. With either break, a valid limit of 1 would show a false warning. The tests only use 0, -1 and the defaults 2 and 1000000. This matters because it is the AC1 condition (which protections are "off"). | Add `ProtectionCheckTests` cases where `MaxConcurrentRuns=1` and where `MaxRowsPerRun=1`, in Production, each expecting an empty list. |
| Q2 | major | `src/Components/ProtectionsWarning.razor:20`; plan Tests row "AC1 extra" | AC1 says "outside Development", but no test renders the banner in an environment other than Production or Development. Break B4 (`Environment.IsDevelopment()` to `!Environment.IsProduction()`, which hides the banner in Staging) **survived**. The implementer dropped the planned Staging/Production theory on the grounds that "the helper takes a bool". That is true of the helper, but the environment-to-bool mapping lives in the component, and that mapping is left untested. This matters because it is the AC1 condition. | Add a `[Theory]` to `ProtectionsWarningTests` over `"Staging"` and `"Production"` with `RestrictConnections=false`, each asserting that `.protections-warning` is rendered. |
| Q3 | minor | `src/Shared/MainLayout.razor:6`; plan step 3 | Step 3 puts the banner before `@Body` so that it sits above everything on the page. No test checks the order: break B8 (banner moved after `@Body`) **survived**. This is placement only, and no AC is about it. | In `Layout_still_renders_the_page_when_every_protection_is_off`, assert that `.protections-warning` comes before `#page-body` in the markup. |
| Q4 | minor | `docs/security-model.md`, T4 row | The T4 row was edited in this item but still cites `ConnectionGuard.cs:13-18, 48-59`. Those lines are now `ConnectionGuard.cs:18-22` (allow-list) and `52-65` (authentication and User ID checks). | Update the line references in the edited T4 row. |

## QA evidence
Assurance: standard. `quality` is not configured in `.devagents/config.json` (no mutation, coverage or complexity tool).

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| Step 1 Helper | `src/Data/ProtectionCheck.cs:4` (record), `:12-31` | done; `<= 0` instead of `== 0` (plan-review P1, recorded in WP1.md) |
| Step 2 Component | `src/Components/ProtectionsWarning.razor:1-21` | done; markup and text as planned, no `role="alert"`, no `<code>` |
| Step 3 Layout | `src/Shared/MainLayout.razor:6` | done |
| Step 4 Guard | `src/Data/ConnectionGuard.cs:15-22` (removed from list, why-comment), `:56-59` (explicit rejection without RunLocally) | done; own message (P2, recorded) |
| Step 5 Security model | `docs/security-model.md` AC1, TB4, TB7, T3, T4, T18, OQ1, OQ4, Revisions, Last updated | done (Q4) |
| Step 6 UX16 | `docs/ux-guidelines.md` UX16 row + Revisions | done |
| Step 7 README | Settings row, warning paragraph, Extensions.Azure note, project structure | done |
| Step 8 Verify | build, format and test (Tester report); target classes ran green as the baseline of `breaks` | done |
| AC1 E1.1 | `ProtectionCheckTests.Lists_restrict_connections_when_it_is_off_in_production` | ok |
| AC1 E1.2 | `ProtectionCheckTests.Hosted_defaults_have_no_disabled_protections` (binds the real `src/appsettings.json`) | ok |
| AC1 E1.3 | `ProtectionCheckTests.Development_settings_show_no_warning` | ok (empty whatever the options are, because `isDevelopment=true`; the component test covers the real path) |
| AC1 E1.4 | `ProtectionCheckTests.Lists_only_the_row_limit_when_only_it_is_off` | ok |
| AC1 extra | `ProtectionCheckTests.Lists_every_protection_in_order_when_all_are_off`, `Negative_limits_count_as_off` | Staging theory missing (Q2) |
| AC1 bUnit | `ProtectionsWarningTests.Names_the_protection_that_is_off_in_production`, `Shows_nothing_with_the_hosted_defaults`, `Shows_nothing_in_development` | ok |
| AC2 | `ProtectionsWarningTests.Layout_still_renders_the_page_when_every_protection_is_off` | ok (Q3) |
| AC3 E3.1 | `ConnectionGuardTests.Rejects_what_the_hosted_version_must_not_do` (`.invalid` host, both spellings), plus `Service_principal_rejection_does_not_suggest_running_locally` | ok |
| AC3 E3.2 | `ConnectionGuardTests.Allows_everything_when_not_restricted` (SP row) | ok |
| AC4 | document diff | ok (Q4) |

All changed production hunks map to steps 1-4; there is no unplanned change. Every changed file is owned by WP1, except `docs/work/TRACKER.md`, which is the PM's record. The new tests contain no skip or focus, no catch-and-ignore, no tautology and no mocks of the unit under test.

### Coverage and CRAP
No coverage tool in this project (no coverlet or Microsoft.Testing.Extensions.CodeCoverage, and `quality.coverage` is not set).

### Mutation testing
Not run: `quality.mutation` is not set up. Breaks were done by hand at the M limit (10).

### Breaks
Command: `node .devagents/devagents.mjs breaks FEAT-001-protections-off-warning .work/FEAT-001-protections-off-warning/docs/work/FEAT-001-protections-off-warning/reviews/qa-r1-breaks.json`. Tests: `dotnet test --project tests/DBAnonymizer.Tests --filter-class ...ProtectionCheckTests --filter-class ...ProtectionsWarningTests --filter-class ...ConnectionGuardTests`.

| # | Break | File:line | Result |
|---|---|---|---|
| B1 | runs `<= 0` to `< 0` | `src/Data/ProtectionCheck.cs:23` | caught: `Lists_every_protection_in_order_when_all_are_off` |
| B2 | runs `<= 0` to `<= 1` | `src/Data/ProtectionCheck.cs:23` | **SURVIVED** (Q1) |
| B3 | rows `<= 0` to `<= 1` | `src/Data/ProtectionCheck.cs:27` | **SURVIVED** (Q1) |
| B4 | `IsDevelopment()` to `!IsProduction()` | `src/Components/ProtectionsWarning.razor:20` | **SURVIVED** (Q2) |
| B5 | `Count > 0` to `Count > 1` | `src/Components/ProtectionsWarning.razor:3` | caught: `Names_the_protection_that_is_off_in_production` |
| B6 | list shows Effect instead of Setting | `src/Components/ProtectionsWarning.razor:10` | caught: `Layout_still_renders_the_page_when_every_protection_is_off` |
| B7 | component ignores the configured options | `src/Components/ProtectionsWarning.razor:20` | caught: `Shows_nothing_with_the_hosted_defaults` |
| B8 | banner moved after `@Body` | `src/Shared/MainLayout.razor:6` | **SURVIVED** (Q3) |
| B9 | SP added back to `AllowedAuthentication` | `src/Data/ConnectionGuard.cs:21` | survived, **equivalent**: the explicit check at `:56` rejects SP before the allow-list is reached, so the list entry has no effect on behaviour. Not a finding. |
| B10 | SP rejected also when unrestricted | `src/Data/ConnectionGuard.cs:47` | caught: `Allows_everything_when_not_restricted` |

My breaks differ from the Tester's B1-B5. Every file in the scratch copy was put back.

## Checked and fine
- The SP rejection (`ConnectionGuard.cs:56`) runs before `ParseDataSource` and DNS, and the `.invalid` host test proves it. The spaced form parses to the same enum.
- The unrestricted path returns before any authentication check, so local behaviour is unchanged (E3.2).
- The P1, P2 and P4 deviations are recorded in `implementation/WP1.md`. The dropped theory is recorded too (its gap is Q2).
- `ProtectionsWarning` uses the global usings only; there is no new dependency.

Restored: yes
