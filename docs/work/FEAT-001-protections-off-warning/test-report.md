# Test report: FEAT-001

## Round 1
RESULT: PASS

ACs verified: AC1 (E1.1-E1.4, ProtectionCheckTests + ProtectionsWarningTests), AC2 (layout test), AC3 (E3.1, E3.2 in ConnectionGuardTests), AC4 by document diff (not automated; review).

| Suite | Result |
|---|---|
| tests | 159 passed, 1 skipped (TCP-only test on LocalDB), 0 failed |
| build | 0 warnings |
| format | only the 2 allowed pre-existing diffs (MessageService.cs, Startup.cs) |

Tests added: `ConnectionGuardTests.Service_principal_rejection_does_not_suggest_running_locally` (killed break B4; the implementer tests were the rest).

Breaks (`test-breaks-r1.json`): 5/5 caught after the new test (B4 survived first).

Mutation: not run (breaks only).

## Round 2
RESULT: PASS

ACs verified: 4/4 (AC1-AC3 by tests; AC4 by document diff). Round 1 results stand for unchanged code; Q4 doc refs checked (`security-model.md` T4 now cites `ConnectionGuard.cs:18-22, 52-66`).

| Suite | Result |
|---|---|
| tests | 163 passed, 1 skipped (TCP-only on LocalDB), 0 failed |
| format | only the 2 pre-existing diffs (MessageService.cs, Startup.cs) |

Tests added (4 cases):
- `tests/DBAnonymizer.Tests/ProtectionCheckTests.cs`: `Smallest_valid_limit_of_one_is_not_off` (Q1)
- `tests/DBAnonymizer.Tests/ProtectionsWarningTests.cs`: `Shows_the_banner_outside_development` (Staging, Production; Q2); banner-before-body assertion in the layout test (Q3)

Breaks (`test-breaks-r2.json`): 4/4 caught (QA's B2, B3, B4, B8).

Mutation: not run (not set up).
