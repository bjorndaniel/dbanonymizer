VERDICT: APPROVED

# Code review: FEAT-001 Warning when hosted protections are off, round 2

**Reviewed:** the changes since round 1 (`node .devagents/devagents.mjs changes FEAT-001-protections-off-warning --since 1`), plus the code around them
**Reviewer:** Gordon (code-reviewer)

## Earlier findings
Round 1 had no `blocker` or `major` findings.
- C1 (minor, CG38): fixed. `src/Data/ProtectionCheck.cs:14` now reads `List<DisabledProtection> disabled = [];`.
- C2 (minor, stale T4 line references): fixed. I checked `ConnectionGuard.cs:18-22, 52-66` against the file. Lines 18-22 are the `AllowedAuthentication` array. Lines 52-66 run from the Integrated Security check to the User ID throw.
- C3 and C4 (nits): not changed. They were optional.

## Findings
None.

## Checked and fine
- **U1 copy change** (`ProtectionCheck.cs:21`). The banner now reads "RestrictConnections: allows connections to any address, including private networks, with any sign-in method." No other code or document quotes the old text; I searched the worktree outside `docs/work`.
- **New tests in `ProtectionCheckTests.cs`.** `Smallest_valid_limit_of_one_is_not_off` covers limit 1 for each setting, with the other limit at a normal value. It reuses the existing `Settings`/`Options` helpers.
- **New tests in `ProtectionsWarningTests.cs`.** The Staging/Production theory and the ordering assertion in the layout test both reuse `Configure`. The ordering check uses an ordinal `IndexOf`. It cannot pass by accident when an element is missing, because the `Find` calls before it would fail first. The tests read clearly and are not over-mocked.
- **Test run.** I ran the `*Protection*` test classes in the worktree: 15 passed, 0 failed.

## Notes for the PM
- The brief held only the template fields and the task. Nothing in it or in the item files told me what to find or which verdict to give.
- Files reviewed:
  - `C:\Projects\bjorndaniel\dbanonymizer\.work\FEAT-001-protections-off-warning\src\Data\ProtectionCheck.cs`
  - `C:\Projects\bjorndaniel\dbanonymizer\.work\FEAT-001-protections-off-warning\tests\DBAnonymizer.Tests\ProtectionCheckTests.cs`
  - `C:\Projects\bjorndaniel\dbanonymizer\.work\FEAT-001-protections-off-warning\tests\DBAnonymizer.Tests\ProtectionsWarningTests.cs`
  - `C:\Projects\bjorndaniel\dbanonymizer\.work\FEAT-001-protections-off-warning\docs\security-model.md`
