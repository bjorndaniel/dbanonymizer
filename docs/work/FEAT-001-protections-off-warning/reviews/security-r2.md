VERDICT: APPROVED

# Security review: FEAT-001 Warning when hosted protections are off, round 2

## Threat model
- Round 2 is a delta review against my round 1 snapshot (`devagents.mjs changes --since 1`). The changes are small: `ProtectionCheck.cs` (a collection expression, and the RestrictConnections effect text reworded), the T4 line references in `docs/security-model.md`, new tests in `ProtectionCheckTests.cs` and `ProtectionsWarningTests.cs`, and the tracker status.
- No change touches a trust boundary (TB2, TB4, TB7), an actor (AC1, AC2) or a threat (T3, T4, T18) beyond what round 1 reviewed. No visitor input reaches the changed code.
- The security model needs no further update. The T4 edit corrects line references only.

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| S1 | nit | src/Components/ProtectionsWarning.razor:4 | [info] Carried over from round 1: the banner tells anonymous visitors which protections are off. D1 chose this. It shows setting names only. | None. |
| S2 | nit | docs/security-model.md (T18) | [info] Carried over from round 1: with `ASPNETCORE_ENVIRONMENT=Development` on the host, no banner is shown. This is recorded in T18 and was ruled out of scope by D1. | None. |

## Checked and fine
- **Effect text:** the new string is a static constant. `ProtectionsWarning.razor` renders it through Razor output encoding (`@protection.Effect`), with no `MarkupString`. The rewording adds no data and no values, hosts or paths.
- **Collection expression:** `List<DisabledProtection> disabled = [];` behaves the same as before. The Development early return still gives an empty list.
- **T4 line references:** I checked them against `src/Data/ConnectionGuard.cs`. Lines 18-22 are the allow-list (`NotSpecified`, `SqlPassword`). Lines 52-66 cover the Integrated Security check, the ServicePrincipal rejection, the allow-list check and the User ID check. They are accurate.
- **Guard unchanged since round 1:** `ActiveDirectoryServicePrincipal` is still rejected before any DNS lookup or network call while `RestrictConnections` is on.
- **New tests:** they use only option values and environment names. They contain no credentials or connection strings.
- **Item folder:** a grep for credential-like strings across `docs/work/FEAT-001-protections-off-warning/` found no secrets.
- **Dependencies, CI and infrastructure:** none changed in this round.
- **Prompt injection:** the changed text contains nothing aimed at an AI agent.

## Notes for the PM
- The brief held only the standard fields and the task. Nothing in it or in the files suggested a verdict.
- I did not run the tests myself. The test report says 163 passed.

Save as: C:\Projects\bjorndaniel\dbanonymizer\.work\FEAT-001-protections-off-warning\docs\work\FEAT-001-protections-off-warning\reviews\security-r2.md
