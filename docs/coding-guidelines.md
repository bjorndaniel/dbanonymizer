# Coding guidelines: DBAnonymizer

**Last updated:** 2026-11-27, by CHORE-002

## Tools
| Language | Tool | Config | Check command (read-only) |
|----------|------|--------|---------------------------|
| C#, Razor | .NET 10 SDK compiler, nullable reference types, default SDK analyzers | `src/DBAnonymizer.csproj`, `tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj` (`<Nullable>enable</Nullable>`), `global.json` | `dotnet build src/DBAnonymizer.sln` (solution includes the tests) |
| C#, Razor | `dotnet format` (whitespace and style from `.editorconfig`) | `.editorconfig` at the repository root (`root = true`, `[*]` 4-space indent and final newline, file-scoped namespaces) | `dotnet format src/DBAnonymizer.sln --verify-no-changes` |
| C#, Razor | Code style enforced in the build (`EnforceCodeStyleInBuild`): naming rules, with `IDE1006` at `error`, so the `Async` suffix and `_camelCase` private instance fields fail the build; file-scoped namespaces (`IDE0161`) are a build warning, counted by CG80. IDE only, `suggestion` level: expression-bodied methods and properties, GlobalUsingsAnalyzer (usings into `GlobalUsings.cs`). A naming rule added at `suggestion` also fails the build | `.editorconfig`, `src/DBAnonymizer.csproj`, `tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj` | `dotnet build` |
| C# | xUnit v3 on Microsoft.Testing.Platform, bUnit | `tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj`, `global.json` | `dotnet test --project tests/DBAnonymizer.Tests` |
| all | CI: Release build and all tests against a SQL Server 2022 container | `.github/workflows/main_anonymizer.yml` | none (CI) |

There is no linter for JS or CSS.

| ID | Rule | Level | Source |
|----|------|-------|--------|
| CG80 | New code builds with no new compiler or analyzer warnings (0 today). | must | the code (0 warnings on `dotnet build`) |
| CG81 | New code adds no diffs to `dotnet format src/DBAnonymizer.sln --verify-no-changes` (0 diffs today). | must | user (D1) |
| CG82 | A warning or analyzer rule is switched off in code only with `#pragma warning disable <ID> // <reason>` and a matching `#pragma warning restore <ID>` around the smallest span. | must | the code (`src/Data/AnonymizerService.cs:244-246`) |

## Naming
| ID | Rule | Level | Source |
|----|------|-------|--------|
| CG1 | Replace types are referred to only through the `ReplaceTypes` constants, never their string values: a literal drifts silently from the persisted value (see CG73). | must | the code (`src/Data/ReplaceTypes.cs`); fixes `src/Pages/Index.razor:662-693` |
| CG2 | Boolean names start with `Is`, `Has`, `Needs` or `Can`. | should | the code (`IsText`, `HasRowLevelSecurity`, `NeedsPersonalNumbers`, `IsExecuteDisabled`) |
| CG3 | Use the existing domain words, not new synonyms: replace list, entry (`ReplaceObject`), replace type, values to keep, skipped entry, plan (`TablePlan`), fake/generated values, run, restricted/hosted. | should | the code (`src/Data/ReplacePlan.cs`, `src/Data/ReplaceObject.cs`) |
| CG4 | `_` is used only for a discarded lambda parameter; a parameter that is used gets a descriptive name. | should | the code (newer code; departs at `src/Pages/Index.razor:380,385,423`) |
| CG5 | Methods that return `Task`/`ValueTask` end in `Async`, in `src` and in tests. Razor event handlers (`Connect`, `Save`) are exempt. The five `AnonymizerService` methods and its six private helpers are renamed, and the rule is enforced in `.editorconfig` at `error` for every method with the `async` modifier in `src/**/*.cs`. `.razor` code and `tests/` are not checked by the tool, and a non-async method that returns a `Task` is not checked either, but the rule still applies to them. | should | user (D3); the code (`ConnectionGuard.PrepareAsync`, `ConfigStore.LoadAsync`) |

## Structure
| ID | Rule | Level | Source |
|----|------|-------|--------|
| CG10 | New non-UI logic goes in `src/Data`. Pure logic with no I/O goes in a static class, separate from I/O, so it can be unit-tested. `.razor` files hold only UI state and event handling; `Index.razor` does not grow with logic. | should | the code (`ReplacePlanner`, `ReplaceSqlBuilder`, `SqlHelper` vs `AnonymizerService`, `ConfigStore`) |
| CG11 | Reuse the existing helpers instead of copying them: `SqlHelper` (quoting, splitting names), `ReplaceTypes.All/IsKnown/GetValue`, `ReplacePlanner.RecommendedLength`, `FakePersonGenerator` (the only random source), `ConfigStore` (the only user of `ILocalStorageService`), `MessageService.SendMessage` (status to the user). | should | the code (`src/Data`) |
| CG12 | A new setting goes in `AnonymizerOptions` (section `Anonymizer`), with a value that is safe for the hosted version in `src/appsettings.json`, and is documented in the README Settings section. | should | the code (`src/Data/AnonymizerOptions.cs`), README |
| CG13 | Usings go in `src/GlobalUsings.cs` or `src/_Imports.razor`, not per file. | should | the code; GlobalUsingsAnalyzer |
| CG14 | No inline `<script>`, inline event-handler JS or CDN assets; JS goes in files under `src/wwwroot/js`. The CSP blocks anything else. | must | the code (CSP in `src/Startup.cs:47`), README |
| CG15 | Small records and exceptions may sit in the file of the type that owns them. A new class with its own behaviour (a service or static helper) gets its own file named after it. | should | user (D4); the code (`src/Data/ReplacePlan.cs`, `src/Data/ConnectionGuard.cs`) |
| CG16 | New files use file-scoped namespaces (`namespace DBAnonymizer;`). | should | user (D4); the code (all files except `Program.cs`, `AnonymizerService.cs`) |

## Errors and logging
| ID | Rule | Level | Source |
|----|------|-------|--------|
| CG20 | No empty catch. A catch reports the error (a `MessageService` message or a result value) or rethrows. The only swallowed error is a documented secondary failure, such as a failed rollback after the original error. | must | the code (`src/Data/AnonymizerService.cs:238-266`) |
| CG21 | Catch-alls exclude cancellation: `catch (Exception e) when (e is not OperationCanceledException)`. Use a narrower `when` filter where one fits. | must | the code (`src/Data/ConnectionGuard.cs:37`) |
| CG22 | When data may have changed, the message says whether it was saved, rolled back, or the result is unknown (the "commit result unknown" case). | must | the code (`src/Data/AnonymizerService.cs:238-266`) |
| CG23 | On a restricted server, errors shown to the user never reveal host or network detail; they use the generic connection error. | must | the code (`ConnectionError` in `src/Data/AnonymizerService.cs`) |
| CG24 | Connection strings, passwords and database values never appear in messages, logs or saved configs. The only exception is the values the user explicitly asks to see in the "before" preview. | must | user (D2) |
| CG25 | No server-side logging: no `ILogger`, `Console` or `Debug` output and no telemetry. Diagnostics go to the user through result values and `MessageService`. A change that needs server logging declares it in its plan and updates this document. | must | user (D2) |
| CG26 | Service methods the UI calls return expected failures as result values (`ConnectResult.Failed`, `ReplacePreview.Failed(error)`, `string? Error`) and do not throw. UI handlers still guard with a catch and report. | should | the code (`src/Data/ReplacePlan.cs`, `src/Data/AnonymizerService.cs`) |
| CG27 | Messages to the user are full plain-English sentences that say what happened and end with what the user can do. | should | the code (`src/Data/AnonymizerService.cs`) |

## Data, types and state
| ID | Rule | Level | Source |
|----|------|-------|--------|
| CG30 | Every comparison of table, column or schema names uses an explicit comparer: `StringComparer.Ordinal` for identity, `OrdinalIgnoreCase` only for user filters and host suffixes. A culture or ignore-case default merges distinct tables in case-sensitive databases. | must | the code (`src/Data/ReplacePlan.cs:76,93`, `src/Data/AnonymizerService.cs:422`) |
| CG31 | Every disposable (`SqlConnection`, command, reader, `SqlBulkCopy`, `DataTable`, `CancellationTokenSource`) is in `using` or `await using`. | must | the code (`src/Data/AnonymizerService.cs`) |
| CG32 | Per-user state never goes in a singleton or a static; it lives in scoped services (one per circuit). A singleton is thread-safe. | must | the code (`src/Startup.cs:25`, `RunLimiter` in `src/Data/AnonymizerOptions.cs`) |
| CG33 | Components change state from non-UI callbacks only through `InvokeAsync`, subscribe to events in `OnInitialized` and unsubscribe every one in `Dispose`. | must | the code (`src/Pages/Index.razor`) |
| CG34 | `ConfigureAwait(false)` on every await in `src/Data`, never in `.razor` files. | should | the code (`src/Data`) |
| CG35 | Async database methods take `CancellationToken cancellationToken = default` as the last parameter and pass it to every call they make. | should | the code (newer methods in `src/Data/AnonymizerService.cs`) |
| CG36 | `null!` only on `[Inject]`, `[Parameter]` and `[CascadingParameter]` properties and after a deserialize that is known to return non-null; a value that can really be null is declared `T?`. | should | the code (`src/Data/SaveConfig.cs:57`; departs at `src/Pages/Index.razor:308,443,503`) |
| CG37 | Data that crosses layers is a `sealed record` with `IReadOnlyList` collections; mutable `{ get; set; }` classes only for JSON configs and options binding. New classes are `sealed`. | should | the code (`src/Data/ReplacePlan.cs`) |
| CG38 | New code uses collection expressions (`[]`, `[a, b]`) for empty and literal collections, instead of `new List<T>()`, `new[] { }` or `Array.Empty<T>()`. Unchanged code is not rewritten just for this. | should | user (D5) |
| CG39 | Commands that can run long set `CommandTimeout` explicitly, with a comment saying why. | should | the code (`src/Data/AnonymizerService.cs:474`) |

## SQL and stored data
| ID | Rule | Level | Source |
|----|------|-------|--------|
| CG70 | SQL text is built only in `ReplaceSqlBuilder` or as `const` queries in `AnonymizerService`, never in components. | must | the code (`src/Data/ReplacePlan.cs`, `src/Data/AnonymizerService.cs`) |
| CG71 | Values go into SQL only as `SqlParameter`s; identifiers only through `SqlHelper.QuoteName`/`QuoteTableName` or `TableSchema.SqlName`; literals in generated SQL only through `SqlHelper.QuoteString`. | must | the code (`src/Data/ReplaceObject.cs`, `src/Data/ReplacePlan.cs`) |
| CG72 | Every connection opens through `AnonymizerService.OpenAsync` (which runs `ConnectionGuard.PrepareAsync`), never `new SqlConnection(userInput)` in `src`. | must | the code (`src/Data/AnonymizerService.cs`, `src/Data/ConnectionGuard.cs`) |
| CG73 | Saved configs live in the user's browser localStorage. The property names of `DBAnonymizerConfigs`, `DBAnonymizerConfig`, `ReplaceObject` and `ItemToKeep`, the `ReplaceTypes` constant values and `ConfigStore.Key` are not renamed without a migration that still reads old configs, plus a test that does so. | must | the code (`src/Data/SaveConfig.cs`, `src/Data/ReplaceTypes.cs`) |

## Dependencies
| ID | Rule | Level | Source |
|----|------|-------|--------|
| CG40 | A new NuGet package or vendored asset is declared in the plan, and is pinned to an exact version in the `.csproj` (no wildcards), or vendored into `src/wwwroot` and listed in the README tech stack. | must | the code (both `.csproj` files), README |
| CG41 | The BCL first; a package only for what the BCL does not do. | should | language conventions |
| CG42 | A new third-party API is used through one class in `src/Data`, as Bogus is through `FakePersonGenerator` and Blazored.LocalStorage through `ConfigStore`. | should | the code (`src/Data/FakePersonGenerator.cs`, `src/Data/SaveConfig.cs`) |

## Tests
| ID | Rule | Level | Source |
|----|------|-------|--------|
| CG50 | A change to SQL that runs, or to what happens to data, is tested by an integration test against a real SQL Server through `SqlServerFixture`, not with mocks. | must | the code (`tests/DBAnonymizer.Tests/AnonymizerServiceIntegrationTests.cs`) |
| CG51 | Integration tests call `_db.SkipIfUnavailable()` first, create uniquely named objects (`UniqueTable`/Guid) and pass `TestContext.Current.CancellationToken`. | must | the code (`tests/DBAnonymizer.Tests/SqlServerFixture.cs`) |
| CG52 | Pure logic gets unit tests at the static-class level; page behaviour is tested with bUnit in `IndexPageTests`, faking only the browser (`JSInterop`). | should | the code (`ReplacePlannerTests.cs`, `IndexPageTests.cs`) |
| CG53 | A bug fix comes with a test that fails without it. | should | language conventions |
| CG54 | Tests live in `tests/DBAnonymizer.Tests`, one `<Subject>Tests.cs` per subject, and are named as behaviour sentences with underscores, optionally led by the member name (`Rolls_back_every_table_when_one_fails`, `ParseDataSource_splits_host_and_suffix`). `[Theory]`/`[InlineData]` for tables of cases. | should | the code (`tests/DBAnonymizer.Tests`) |
| CG55 | Random data in tests is seeded (`new FakePersonGenerator(seed: 123)`). | should | the code (`tests/DBAnonymizer.Tests/AnonymizerServiceIntegrationTests.cs`) |
| CG56 | No mocking library is added; plain xUnit `Assert`, with `Assert.True(ok, Messages)` to surface status messages. | should | the code (`tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj`) |

## Comments and documentation
| ID | Rule | Level | Source |
|----|------|-------|--------|
| CG60 | A public type or member in `src/Data` has a `<summary>` when its meaning, units or constraints are not obvious from its name; `<param>`/`<returns>` where they are not obvious. | should | the code (`src/Data`) |
| CG61 | Comments explain why, not what. No commented-out code. | should | the code (`src/Data/ConnectionGuard.cs:91-95`) |
| CG62 | The README is updated in the same change when user-visible behaviour, replace types, settings, hosted limits or the project structure change. | should | the code (README) |

## Open questions
- D1 and D3 are done (CHORE-006): root `.editorconfig`, the format diffs fixed, the `Async` suffix enforced and the methods renamed.
- `docs/architecture.md` does not exist. Blazor Server, one transaction per run, scoped per-circuit services and a CSP without CDN are architecture choices that rules here (CG14, CG32, CG22) rely on; they belong there once it is written.

## Revisions
- 2026-11-27 CHORE-002: first version, from the proposal and the user's decisions D1-D6.
