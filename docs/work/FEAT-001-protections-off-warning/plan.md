# Plan: FEAT-001 Warning when hosted protections are off

| | |
|---|---|
| **ID** | FEAT-001 |
| **Type** | FEAT |
| **Status** | implemented 2026-11-27 |
| **Size** | M — one area (connection protections), 2 new small files, 2 changed, 3 test files, 3 documents; existing patterns, no dependency |
| **Security-sensitive** | yes — changes the allowed authentication methods (access model AC1, TB4) and the check on TB7 |
| **UI-facing** | yes — adds a warning banner to the page layout |
| **Opened** | 2026-11-27 |
| **Plan round** | 1 |

## Summary
A new component in the layout shows a yellow warning banner above the page, outside Development only, listing each protection that is off (`RestrictConnections` false, `MaxConcurrentRuns` 0, `MaxRowsPerRun` 0). A pure helper works out the list. Nothing is blocked and startup does not change (D1).

STS URL check (D2): SqlClient 8.0.0 passes the server's STS URL to the sign-in provider with no allow-list (its own docs, `SqlFedAuthInfo` in the package XML). So the guard now rejects `ActiveDirectoryServicePrincipal` while `RestrictConnections` is on, with the existing "not allowed, use a SQL login" message, before any DNS lookup or connection.
- **Finding to know:** service-principal sign-in does not work in this build, hosted or local. Since SqlClient 7 the provider lives in the `Microsoft.Data.SqlClient.Extensions.Azure` package, which the project does not reference (`GetProvider(ActiveDirectoryServicePrincipal)` returns null). E3.2 is therefore tested at the guard: locally it lets the setting through, as before. Making it work is a separate item (a new dependency).
- New UI pattern: a page-level `alert alert-warning` banner (new guideline UX16).
- WP1 builds it all (no parallel packages).
- Security: tightens AC1 and T3. The banner tells visitors which protections are off, as D1 chose.
- UX: one static banner, contrast about 5:1, text plus icon, no interaction.

## Context found
- `src/Data/AnonymizerOptions.cs`: the three settings (0 = no limit). They are bound with `IOptions<AnonymizerOptions>` (`src/Startup.cs:22`), as in `RunLimiter` and `AnonymizerService`.
- `src/appsettings.json`: hosted defaults (true / 2 / 1000000). `src/appsettings.Development.json`: false / 0 / 0. `launchSettings.json` sets Development locally.
- `src/Data/ConnectionGuard.cs:15-20`: `AllowedAuthentication`. At lines 52-55 the authentication check runs before `ParseDataSource` and DNS (line 78), so a rejection there makes no network call.
- STS URL evidence: `~/.nuget/packages/microsoft.data.sqlclient/8.0.0/lib/net10.0/Microsoft.Data.SqlClient.xml`, `T:...Parser.Tokens.SqlFedAuthInfo` remarks ("passes them to the authentication provider ... without imposing a fixed authority or resource allow-list"), and the package README ("Connecting to Azure": Entra ID modes need `Microsoft.Data.SqlClient.Extensions.Azure`). A probe (scratch console app on SqlClient 8.0.0) showed that `SqlAuthenticationProvider.GetProvider(ActiveDirectoryServicePrincipal)` is null, and that `OpenAsync` still opens TCP to the server before it fails. `src/obj/project.assets.json` has neither the extension nor MSAL.
- `tests/DBAnonymizer.Tests/ConnectionGuardTests.cs`: `Rejects_what_the_hosted_version_must_not_do` and `Allows_everything_when_not_restricted` theories to extend. `IndexPageTests.cs`: the bUnit setup pattern (`BunitContext`, `JSInterop.Mode = Loose`, `Options.Create`).
- `src/Shared/MainLayout.razor`: layout around `@Body`. Bootstrap 4.3.1 `.alert-warning` (#856404 on #fff3cd) and `oi-warning` are in the vendored CSS.
- Architecture: A3 (Blazor Server, Bootstrap 4), A20/A22 (options pattern), A10/A11 (static pure helpers in `Data/`), A5 (xunit.v3, bunit). No new choice.
- Coding guidelines: CG10 (pure logic in a static class in `src/Data`), CG15/CG16 (own file, file-scoped namespace), CG12/CG62 (README Settings), CG13 (usings in `GlobalUsings.cs`/`_Imports.razor`), CG23/CG27 (generic, full-sentence messages), CG25 (no logging, so no startup log line), CG37/CG38 (sealed record, collection expressions), CG52/CG54/CG56 (tests), CG80/CG81 (no warnings, format gate). Also `src/.editorconfig`.
- UX: UX4, UX10, UX11, UX13, UX30, UX32, UX33, UX34, UX40-UX43, UX51.
- Security model: AC1, TB4, TB7, T3, T4, T18, open questions 1 and 4.

## Work packages
| WP | Scope | Size | Files (exclusive) | Depends on |
|----|-------|------|-------------------|------------|
| WP1 | Warning, guard change, tests, docs | M | `src/Data/ProtectionCheck.cs` (new), `src/Components/ProtectionsWarning.razor` (new), `src/Shared/MainLayout.razor`, `src/Data/ConnectionGuard.cs`, `tests/DBAnonymizer.Tests/ProtectionCheckTests.cs` (new), `tests/DBAnonymizer.Tests/ProtectionsWarningTests.cs` (new), `tests/DBAnonymizer.Tests/ConnectionGuardTests.cs`, `docs/security-model.md`, `docs/ux-guidelines.md`, `README.md` | — |

## Steps
### WP1
1. **Helper** — `src/Data/ProtectionCheck.cs`: `public static class ProtectionCheck` with `IReadOnlyList<DisabledProtection> GetDisabledProtections(AnonymizerOptions options, bool isDevelopment)`, plus `public sealed record DisabledProtection(string Setting, string Effect)` in the same file.
   - Development: returns `[]`.
   - Otherwise, in this order, one entry per protection that is off: `RestrictConnections` ("connections to any address, including private networks, with any sign-in method"), `MaxConcurrentRuns` ("no limit on runs at the same time"), `MaxRowsPerRun` ("no limit on rows per run").
   - A limit counts as off only when it is exactly `0`, as the request says (`<= 0` behaves the same in the code, but negative values are not a documented setting).
   - Give the method a `<summary>` (CG60).
2. **Component** — `src/Components/ProtectionsWarning.razor`: injects `IOptions<AnonymizerOptions>` and `IHostEnvironment`, and calls the helper in `OnInitialized` with `Environment.IsDevelopment()`. If the list is empty, it renders nothing.
   - Otherwise it renders `<div class="alert alert-warning protections-warning mb-2">` holding `<span class="oi oi-warning" aria-hidden="true"></span> <strong>Protections are off on this server.</strong>`, then a `<ul class="mb-1">` with one `<li><strong>@Setting</strong>: @Effect.</li>` per entry, then: "That is fine on a server only you can reach. On a public server, turn them on in the Anonymizer settings (see Settings in the README)."
   - No `role="alert"`: the banner is in the first render, so it needs no live region. No `<code>`: Bootstrap's pink code colour fails contrast on the yellow background.
   - `Microsoft.Extensions.Options` and `Microsoft.Extensions.Hosting` are already in `src/GlobalUsings.cs`, so no per-file `@using` is needed (CG13).
3. **Layout** — `src/Shared/MainLayout.razor`: render `<ProtectionsWarning />` inside `.cover-container`, directly before `@Body`, so it is above everything on the page. The layout has no other change.
4. **Guard** — `src/Data/ConnectionGuard.cs`: remove `SqlAuthenticationMethod.ActiveDirectoryServicePrincipal` from `AllowedAuthentication`, with a why-comment: SqlClient hands the server-supplied STS URL to the provider unchecked, so a malicious server could pick where the app sends HTTP requests (T3). The existing message at line 54 is the generic rejection; leave it unchanged.
5. **Security model** — `docs/security-model.md`:
   - AC1: move `ActiveDirectoryServicePrincipal` from "May" to "May not".
   - TB4: not crossed on the hosted instance. Locally, there is no provider in this build.
   - TB7: the warning outside Development.
   - T3: the STS URL case is mitigated by the rejection. The status stays `partly` (TDS routing).
   - T4: the allowed list becomes `NotSpecified` and `SqlPassword`.
   - T18: the warning (`ProtectionsWarning`), and no startup failure (D1). Residual: with `ASPNETCORE_ENVIRONMENT=Development`, the warning is not shown. The status stays `partly`.
   - Open question 1: answered, with the evidence above.
   - Open question 4: answered for the warning. Leave open whether the Azure settings (no VNet, no managed identity) still hold; IaC is out of scope.
   - Add a Revisions line, and update the "Last updated" date.
6. **UX guidelines** — `docs/ux-guidelines.md`: add **UX16**. A warning about server state that affects everyone (not one action) is a Bootstrap `alert alert-warning` at the top of the layout, with an `oi-warning` icon (`aria-hidden`), a bold first sentence, and what to do. It is not dismissible, and it is used only for configuration problems. Add a Revisions line.
7. **README** — `README.md`:
   - Settings: a paragraph saying that outside Development the page shows a warning naming each protection that is off, that nothing is blocked, and that self-hosters on a private network can ignore it.
   - Settings: the `RestrictConnections` row says no service-principal sign-in.
   - Project structure: add `ProtectionCheck.cs` and `ProtectionsWarning.razor`.
   - Note under Settings that Entra ID sign-in modes need the `Microsoft.Data.SqlClient.Extensions.Azure` package, which this build does not include.
8. **Verify** — `dotnet build src/DBAnonymizer.sln` (0 warnings), `dotnet format src/DBAnonymizer.sln --verify-no-changes` (only the 2 allowed diffs), `dotnet test --project tests/DBAnonymizer.Tests`.

## Tests
No real database is needed: every new test is a pure unit test or a bUnit render with faked options and environment, so `SqlServerFixture` and containers do not apply. For the environment, use `Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = ... }` or a small sealed stub; no mocking library (CG56).

| AC | Test | Type | WP |
|----|------|------|----|
| AC1 E1.1 | `ProtectionCheckTests.Lists_restrict_connections_when_it_is_off_in_production`: Production, `RestrictConnections=false`, 2, 1000000 → exactly `[RestrictConnections]` | unit | WP1 |
| AC1 E1.2 | `ProtectionCheckTests.Hosted_defaults_have_no_disabled_protections`: bind `src/appsettings.json` (found by walking up from `AppContext.BaseDirectory` to `src/DBAnonymizer.sln`), Production → empty | unit | WP1 |
| AC1 E1.3 | `ProtectionCheckTests.Development_settings_show_no_warning`: bind `src/appsettings.Development.json` (false/0/0), Development → empty | unit | WP1 |
| AC1 E1.4 | `ProtectionCheckTests.Lists_only_the_row_limit_when_only_it_is_off`: Production, true, 2, `MaxRowsPerRun=0` → exactly `[MaxRowsPerRun]` | unit | WP1 |
| AC1 extra | `ProtectionCheckTests.Lists_every_protection_in_order_when_all_are_off`: Production, false/0/0 → `RestrictConnections, MaxConcurrentRuns, MaxRowsPerRun`; also `[Theory]` over the environment names "Staging" and "Production" | unit | WP1 |
| AC1 E1.1, E1.2 | `ProtectionsWarningTests`: Production, `RestrictConnections=false` → a `.alert-warning` whose text contains "RestrictConnections" and not "MaxRowsPerRun"; Production with defaults → no `.alert-warning` in the markup; Development with false/0/0 → no `.alert-warning` | bUnit | WP1 |
| AC2 | `ProtectionsWarningTests.Layout_still_renders_the_page_when_every_protection_is_off`: render `MainLayout` with a `Body` fragment, Production, false/0/0 → the warning and the body content are both rendered, nothing throws (services: `MessageService`, `AddMediaQueryService`, Loose JS interop) | bUnit | WP1 |
| AC3 E3.1 | `ConnectionGuardTests.Rejects_what_the_hosted_version_must_not_do`: add `Server=sql.example.invalid;Authentication=ActiveDirectoryServicePrincipal;User ID=app-id;Password=secret` → "not allowed". The `.invalid` host proves that it is rejected before DNS: a lookup would fail with "Could not find". Also add the spaced form `Active Directory Service Principal` | unit | WP1 |
| AC3 E3.2 | `ConnectionGuardTests.Allows_everything_when_not_restricted`: add `Server=10.0.0.5;Authentication=ActiveDirectoryServicePrincipal;User ID=app-id;Password=secret` → no exception | unit | WP1 |
| AC4 | Document review: security model, README and UX guidelines updated (steps 5-7); checked by plan review and code review | review | WP1 |

## Security considerations
- **Boundaries:** TB4 is no longer crossed on the hosted instance, which closes the STS URL part of T3. TB7 now has a visible check (T18), not an enforced one, by D1. TB2 checks are unchanged apart from the authentication list.
- **Access model:** AC1 loses service-principal sign-in, which did not work anyway (no provider). AC2 is unchanged.
- **Inputs:** the only input is server configuration, read through `IOptions`. No visitor input reaches the new code.
- **Data exposure:** the banner tells anonymous visitors which protections are off. That is information an attacker could use, but it shows only when the instance is already exposed, and D1 chose a visible warning. It shows setting names only, no values, hosts or paths.
- **Secrets, auth, logging:** none are touched. No `ILogger` (CG25).
- **Dependencies:** no new dependency. Adding `Extensions.Azure` would add Azure.Identity/MSAL and the managed-identity providers, which T4 relies on being absent. That is deliberately not done.
- **Residual:** `ASPNETCORE_ENVIRONMENT=Development` on the host hides the warning and turns on detailed errors (T18, recorded in the model).

## UX considerations
- **Screens:** the one page, through `MainLayout`. There is one new state: protections off, outside Development, which shows the banner above the title. Otherwise the page is unchanged. There are no loading, empty or error states: the banner is static, is in the first render, and has no controls.
- **Guidelines:**
  - UX11: a Bootstrap 4 `alert` is used.
  - UX13: the icon is `oi-warning`, with `aria-hidden` (UX32).
  - UX33: contrast is about 5:1 (#856404 on #fff3cd).
  - UX34: text plus icon, not colour alone.
  - UX42/UX43: sentence case and full sentences.
  - UX51: the banner sits inside `.cover-container` and does not widen the page.
  - UX16 is new (step 6). Keyboard: nothing to focus.
- **Text:** as in step 2. The setting names are kept exactly as written in the README, so the operator can search for them.

## Risks and rollback
- **Banner on a self-hosted private server:** a self-hoster who turns protections off on purpose sees the banner permanently, by D1. The README says it can be ignored.
- **Development on the host:** a host running in Development shows no banner. This is documented in the T18 residual.
- **Test files:** the appsettings walk-up in the tests depends on the repository layout. If `src/DBAnonymizer.sln` is not found, fail with a clear message.
- **Rollback:** revert the item's commit. There is no data, configuration or schema change.

## Out of scope
- Startup failure (D1).
- IaC or Azure changes.
- Making service-principal sign-in work locally: that is the `Extensions.Azure` package, a separate item.
- The UX known issues K1-K8.
- The CG5 renames.

## Revisions
- Round 1: first plan.
