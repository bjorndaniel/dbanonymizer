VERDICT: APPROVED

# Security review: FEAT-001 Warning when hosted protections are off, round 1

## Threat model
- Crosses TB2, TB4 (now closed while restricted) and TB7 (configuration to behaviour). AC1 loses `ActiveDirectoryServicePrincipal`. AC2 is unchanged because the guard returns early when `RestrictConnections` is false.
- Threats addressed: T3 (an STS URL chosen by the server under service-principal sign-in) and T18 (protections switched off by configuration). T4 is affected because the allow-list gets smaller.
- The new code reads only server configuration through `IOptions<AnonymizerOptions>` and `IHostEnvironment`. No visitor input reaches `ProtectionCheck` or `ProtectionsWarning`.
- Data exposure: the banner shows anonymous visitors the names of the settings that are off. It shows no values, hosts or paths. D1 chose this.
- `docs/security-model.md` is updated in the same diff for AC1, TB4, TB7, T3, T4, T18, open questions 1 and 4, and Revisions. There is no undocumented change to the model.

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| S1 | nit | src/Components/ProtectionsWarning.razor:4 | [info] The banner tells anonymous visitors which protections are off on a public instance. That helps an attacker find a misconfigured host. D1 chose a visible warning, it only shows when the instance is already exposed, and it shows setting names only. | None. Noted for the record. |
| S2 | nit | docs/security-model.md (T18) | [info] With `ASPNETCORE_ENVIRONMENT=Development` on the host, there is no banner and detailed errors are on. This residual is recorded in T18. | None. A startup check for this was ruled out by D1. |

## Checked and fine
- **Guard order (E3.1):** in `src/Data/ConnectionGuard.cs:56-59`, `ActiveDirectoryServicePrincipal` is rejected before `ParseDataSource` and before DNS (line 87), so no network call is made. The spaced keyword form is parsed by `SqlConnectionStringBuilder` into the same enum value and is tested. The allow-list (lines 18-22) is now only `NotSpecified` and `SqlPassword`. Every other Entra ID mode that uses FedAuth or an STS is rejected at line 60.
- **No other connection path:** the only `new SqlConnection` is at `src/Data/AnonymizerService.cs:394`, and it uses the guard's output. `AccessToken` and `SqlCredential` are not used anywhere, so a FedAuth handshake cannot be started some other way.
- **Unrestricted mode (E3.2):** the early return at line 47 still lets the setting through, as before.
- **Rejection message:** the message is generic and only repeats the visitor's own `Authentication` value. It reveals nothing about the server or the network.
- **Rendering:** the component uses Razor output encoding only, with no `MarkupString`. The strings are static constants from `ProtectionCheck`. The environment and options are read at startup. With `ServerPrerendered` (`src/Pages/_Host.cshtml:23`) the banner is in the static HTML too, and that is the intended effect.
- **Limits:** `<= 0` counts as off, which matches how the code applies the limits. Negative values cannot hide the warning.
- **Development check:** `IsDevelopment()` compares names without regard to case, so a value like `development` cannot slip past the banner.
- **Dependencies, CI and infrastructure:** no package, csproj, lockfile, workflow or infrastructure changes. Leaving out `Microsoft.Data.SqlClient.Extensions.Azure` keeps the providers that T4 relies on being absent.
- **Secrets:** the test connection strings use the dummy credentials `app-id` and `secret` against `.invalid` and private hosts. The item folder (plan, status, implementation notes, test report, usage) contains no secrets.
- **Logging:** no logging was added.
- **Prompt injection:** I found no text meant to instruct an AI agent in the code, comments, docs or tests.
- **Scanners:** no approved helpers and no read-only scanners were needed. No dependency changed, so `dotnet list package --vulnerable` would add nothing for this diff.

## Notes for the PM
- The brief held only the standard fields and the task. Nothing in it or in the files suggested a verdict.
- I did not run the tests myself. The test report says 159 passed.

Save as: C:\Projects\bjorndaniel\dbanonymizer\.work\FEAT-001-protections-off-warning\docs\work\FEAT-001-protections-off-warning\reviews\security-r1.md
