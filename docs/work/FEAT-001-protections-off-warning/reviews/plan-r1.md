VERDICT: APPROVED

# Plan review: FEAT-001 Warning when hosted protections are off, round 1

**Reviewed:** plan
**Reviewer:** Elizebeth (plan-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| P1 | minor | Step 1, third bullet | The plan counts a limit as off only when it is exactly `0`, but it also notes that the code treats `<= 0` as no limit (`RunLimiter`: `max > 0`, `AnonymizerOptions.cs`; `AnonymizerService.cs:131,354`: `MaxRowsPerRun > 0`). With `Anonymizer__MaxRowsPerRun=-1`, a common way to write "unlimited", the protection is off and no warning shows. That is exactly the misconfiguration T18 is about. | Treat `<= 0` as off for both limits. Add a `-1` case to `ProtectionCheckTests`. |
| P2 | minor | Step 4 | The kept message ends "This is not allowed on the hosted version. Run the application locally instead." (`ConnectionGuard.cs:26,54`). The plan's own finding is that service-principal sign-in does not work locally in this build either, so the advice is wrong for this one method (UX3: say what to do next). | Either accept this and note it under Risks, or give `ActiveDirectoryServicePrincipal` the generic "not allowed. Use a SQL login." without the "Run the application locally" part. The E3.1 test asserts only "not allowed", so either choice passes. |
| P3 | minor | Whole plan | The plan is 14.9 KB, against a budget of about 10 KB for M. **Context found** and **UX considerations** repeat steps 2, 5 and 6, and the guideline lists (the CG and UX ID enumerations) restate the documents. | Trim the duplicated material in the next revision, if there is one. |
| P4 | nit | Step 2 | The `protections-warning` class is defined nowhere and used nowhere (the tests select `.alert-warning`). | Use it as the test selector or drop it. |

## Attacks the plan survived
- E3.1 "before any network call": in `PrepareAsync`, the authentication check (line 52) runs before `ParseDataSource` and DNS (lines 74-88). Every connection goes through `AnonymizerService.OpenAsync` -> `PrepareAsync` (`AnonymizerService.cs:391-397`), with no bypass. The `.invalid` host test would fail with "Could not find" if DNS ran first.
- Spaced form `Active Directory Service Principal`: it parses to the same enum, so removing it from the allow-list covers both forms. The theory case is in the plan.
- D2 evidence: confirmed in `~/.nuget/packages/microsoft.data.sqlclient/8.0.0/lib/net10.0/Microsoft.Data.SqlClient.xml:8108-8118` (the `SqlFedAuthInfo` remark, "without imposing a fixed authority or resource allow-list"). The package README says that since v7 the Entra ID modes need `Extensions.Azure`, which is not in `src/obj/project.assets.json` (0 matches for Extensions.Azure, Azure.Identity and MSAL). So the rejection is required by AC3.
- E3.2: the request expects service-principal sign-in to "still work" locally, but it never worked in this build. The plan says so openly and tests the guard pass-through with `Open` options, which keeps local behaviour unchanged as AC3 asks. No other Entra mode needs handling: they are already outside the allow-list.
- E1.3 in real Development: `appsettings.json` with `appsettings.Development.json` laid over it gives false/0/0, the same as binding the Development file alone. `IsDevelopment()` ignores case. Staging counts as outside Development, which is correct.
- E1.2 binds the real `src/appsettings.json`, so changing a default would fail the test. `src/DBAnonymizer.sln` exists for the walk-up.
- Existing tests: `IndexPageTests` renders `Index` without the layout, so adding the component to `MainLayout` does not break them. No existing test asserts that service-principal sign-in is allowed under restriction.
- Contrast: #856404 on #fff3cd comes to about 4.96:1. `.alert-warning` sets its own colour and overrides the body's `#fff`. The banner has no links, so the white `a` rule in `site.css:7-10` does not apply. Open-iconic is imported through `site.css:1`.
- Prerendering (`ServerPrerendered`): the banner is static, built from options and the environment, and safe in both render passes.
- Docs: every service-principal reference in `docs/security-model.md` (AC1, TB4, T3, T4, open question 1) is covered by step 5. UX16 is a free ID, and the new pattern is declared with a guideline step.
- Alternative (fail at startup or log a line): ruled out by D1 and CG25. No simpler approach meets AC1.

## Checked and fine
- `Microsoft.Extensions.Options` and `Microsoft.Extensions.Hosting` are global usings (`src/GlobalUsings.cs`), and `DBAnonymizer.Components` is in `_Imports.razor`.
- The bunit 2.15.2 and xunit.v3 4.0.3 setup pattern matches `IndexPageTests.cs:17-30`. No database or containers are needed.
- `src/Data` static helper plus a component follows CG10, A10/A11, A20/A22.
- Classification: M, security-sensitive yes, UI-facing yes, one WP. This is correct.
- CG81 (2 allowed format diffs) and CG80 (0 warnings) are reflected in step 8.
