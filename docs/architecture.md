# Architecture

Last updated: 2026-11-27 by CHORE-001 Architecture document

## The project
DBAnonymizer is a small Blazor Server tool that rewrites a user-supplied SQL Server database with fake data. It runs as a public instance on an Azure Web App, without sign-in, and is not expected to grow beyond a single-purpose tool.

## Stack
| ID | Area | Choice | Version | Why |
|----|------|--------|---------|-----|
| A1 | Language and runtime | C# on .NET, nullable enabled | net10.0, SDK 10.0.100 (`global.json`, rollForward latestFeature) | Pinned in `src/DBAnonymizer.csproj` and `global.json` |
| A2 | Web framework | ASP.NET Core with `Startup` class and generic host (`Program.cs`); Razor Pages host `_Host.cshtml`, `MapStaticAssets`; HTTPS redirect, HSTS, CSP and security headers in `Startup.Configure` | net10.0 | As the code is; minimal hosting is a possible later migration |
| A3 | UI framework | Blazor Server (hub message limit 1 MB), Bootstrap 4, Open Iconic, jQuery slim, Blazored.Modal, Blazored.LocalStorage (saved configs in the browser), BlazorPro.BlazorSize | Modal 7.3.1, LocalStorage 4.5.0, BlazorSize 9.0.0 | DB access must stay server-side, so WebAssembly is not viable |
| A4 | Data storage and access | No own database. User's SQL Server via Microsoft.Data.SqlClient with hand-built set-based SQL (ADO.NET, no ORM); fake data from Bogus and an embedded personal-number list; no migrations | SqlClient 8.0.0, Bogus 35.6.5 | The tool rewrites a target database |
| A5 | Testing | xunit.v3 on Microsoft.Testing.Platform (`dotnet test --project tests/DBAnonymizer.Tests`); bunit for components; integration tests on a real SQL Server via `SqlServerFixture` (LocalDB or `DBANONYMIZER_TEST_SQL`); no Testcontainers | xunit.v3 4.0.3, bunit 2.15.2 | As the test project |
| A6 | Linting and formatting | `.editorconfig` at the repository root, code style enforced in the build (`EnforceCodeStyleInBuild`), nullable warnings, GlobalUsingsAnalyzer with `GlobalUsings.cs`; no separate linter | GlobalUsingsAnalyzer 1.4.0 | As the csproj |
| A7 | Build, CI, deployment | GitHub Actions `main_anonymizer.yml` on push to main: Release build, tests against a SQL Server 2022 service container, publish, deploy to Azure Web App `anonymizer` (Production) with a publish profile | - | As the workflow |

## Patterns
| ID | Pattern | Where it applies | Why |
|----|---------|------------------|-----|
| A10 | Single-project monolith: UI calls scoped services in `Data/` | `src/` | Small tool; no layering needed |
| A11 | One web project `src/` and one test project `tests/DBAnonymizer.Tests`; `AnonymizerService`, `ConfigStore`, `MessageService` scoped per Blazor circuit, `RunLimiter` singleton; pure helpers static (`ConnectionGuard`, planners, SQL builder) | `Startup.ConfigureServices` | Matches the existing registrations |

## Conventions
| ID | Convention |
|----|------------|
| A20 | Validation is server-side in code: `ConnectionGuard` (connection string, auth methods, DNS-resolved and pinned IP checks) and `AnonymizerOptions` limits (RestrictConnections, MaxConcurrentRuns, MaxRowsPerRun), because the public instance takes untrusted connection strings |
| A21 | No authentication; protection is `ConnectionGuard` plus run limits |
| A22 | Configuration via `appsettings.json` / `appsettings.Development.json` and the options pattern (`AnonymizerOptions`); no secrets in the repo; user connection strings stay in the circuit or browser; deploy secret `AZUREAPPSERVICE_PUBLISHPROFILE` lives in GitHub |
| A23 | Logging is default ASP.NET Core host logging; `UseExceptionHandler("/Error")` in production; user-facing status through `MessageService`; rejected connections raise `ConnectionRejectedException` |

## Decisions
- 2026-11-27 A1-A7, A10-A11, A20-A23: documented as the code is; alternatives considered (Dapper, Testcontainers, `dotnet format` in CI, minimal hosting, OIDC deploy login, Application Insights) not adopted. Decided by the user, CHORE-001.
- 2026-11-27 A6: `.editorconfig` moved to the repository root; naming rules (`Async` suffix) fail the build via `IDE1006` at `error`. Decided by the user, CHORE-006.
