VERDICT: APPROVED

# UX review: FEAT-001 Warning when hosted protections are off, round 2

**Reviewed:** the changes since round 1 (`devagents.mjs changes FEAT-001-protections-off-warning --since 1`), checked against `src/Components/ProtectionsWarning.razor` as it renders the changed copy. Sources: `docs/ux-guidelines.md` (UX16, UX41-UX43), the existing UI and `.devagents/ux-defaults.md`. I did not see the running app (see Notes).
**Reviewer:** Mavis (ux-reviewer)

## Earlier findings
- U1 (minor), fixed: `src/Data/ProtectionCheck.cs:21` now reads "allows connections to any address, including private networks, with any sign-in method". The banner shows it as "**RestrictConnections**: allows connections to any address, including private networks, with any sign-in method." That says plainly what is now allowed. No other text quotes the old wording (I searched README, the UX guidelines and src).
- U2 (nit), not taken up. It is optional and still optional.

## Findings
none

## Checked and fine
- The only user-facing change this round is the U1 copy. The other changes are a collection expression with no change in behaviour (`ProtectionCheck.cs:14`), a line reference in the security model, and tests. None of them changes markup, styles or states.
- The new copy follows UX41-UX43: sentence case, a full sentence ending in the component's period, and the setting name kept exactly.
- The new test in `ProtectionsWarningTests.cs` confirms the banner comes before the page body in `MainLayout`, which matches the placement I checked in round 1.

## Notes for the PM
- I had no Playwright tools in this session. I did not start `preview`, so there is nothing to stop and no changed files to report. In any case, the `uxPreview` command forces Development, where the banner never shows. The round 1 suggestion still applies: a preview profile that runs Production with `Anonymizer__RestrictConnections=false`, plus working Playwright tools.
- The brief held only its template fields and the task. There was nothing to ignore.
