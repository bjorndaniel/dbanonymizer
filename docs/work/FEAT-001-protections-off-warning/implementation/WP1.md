# Implementation: FEAT-001 Warning when hosted protections are off — WP1

## Round 1

### Files changed
- `src/Data/ProtectionCheck.cs` (new)
- `src/Components/ProtectionsWarning.razor` (new)
- `src/Shared/MainLayout.razor`
- `src/Data/ConnectionGuard.cs`
- `tests/DBAnonymizer.Tests/ProtectionCheckTests.cs` (new)
- `tests/DBAnonymizer.Tests/ProtectionsWarningTests.cs` (new)
- `tests/DBAnonymizer.Tests/ConnectionGuardTests.cs`
- `docs/security-model.md`
- `docs/ux-guidelines.md`
- `README.md`

### Findings addressed
- P1: both limits count as off when `<= 0`; tests for -1 added.
- P2: `ActiveDirectoryServicePrincipal` has its own message, "not allowed. Use a SQL login.", without "Run the application locally".
- P4: `.protections-warning` is the test selector.

### Deviations from plan
- P1/P2 changes above (step 1 and 4 of the plan), as the plan review asked.
- `ProtectionsWarningTests` implements `IAsyncDisposable`: `MediaQueryService` only supports async disposal.
- The "Staging/Production" theory was dropped: the helper takes a bool, so the environment is not its concern.

### Checks
- `dotnet build src/DBAnonymizer.sln`: 0 warnings.
- `dotnet format --verify-no-changes`: only the 2 allowed diffs (MessageService.cs, Startup.cs).
- Tests: Protection* 11 passed, ConnectionGuardTests 53 passed.

## Round 2

### Files changed
- `src/Data/ProtectionCheck.cs`
- `docs/security-model.md`

### Findings addressed
- C1: `disabled` now uses a collection expression (`List<DisabledProtection> disabled = [];`), CG38.
- C2 / Q4: T4 line references updated to `ConnectionGuard.cs:18-22, 52-66` (allow-list and authentication and User ID checks, as now in the file).
- U1: RestrictConnections effect now reads "allows connections to any address, including private networks, with any sign-in method". No other text quotes it (grep).

### Findings disputed
none

### Deviations from plan
none

### Checks
- `dotnet format --verify-no-changes` on `src/Data/ProtectionCheck.cs`: no changes.
- `npx prettier --check docs/security-model.md`: warns, but the base commit's file warns the same way; not reformatted, to keep the diff to the T4 line.
- Tests: ProtectionCheckTests, ProtectionsWarningTests, ConnectionGuardTests: 65 passed.
