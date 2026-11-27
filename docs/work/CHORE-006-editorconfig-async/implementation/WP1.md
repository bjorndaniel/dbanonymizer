# Implementation: CHORE-006 Root editorconfig and Async method names — WP1

## Round 1
**Plan steps covered:** WP1 steps 1-8
**Addresses findings:** P5 (IDE0161 described as a build warning counted by CG80, in the Tools row)
**Disputes findings:** none

### Files changed
| File | Change |
|------|--------|
| `.editorconfig` | added (moved from `src/.editorconfig`): root, `[*]`, file-scoped, PascalCase const/static rules, Async rule at error, IDE1006 error, tests override |
| `src/.editorconfig` | deleted |
| `src/DBAnonymizer.csproj` | modified: `EnforceCodeStyleInBuild` |
| `tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj` | modified: `EnforceCodeStyleInBuild` |
| `src/Program.cs` | modified: file-scoped namespace, format fix |
| `src/Data/AnonymizerService.cs` | modified: file-scoped namespace, 11 renames, crefs |
| `src/Data/MessageService.cs`, `src/Data/MessageEventArgs.cs`, `src/Startup.cs` | modified: format fixes, final newline |
| `src/Pages/Index.razor` | modified: service calls renamed (handlers untouched) |
| `tests/DBAnonymizer.Tests/AnonymizerServiceIntegrationTests.cs` | modified: calls renamed |
| `docs/coding-guidelines.md`, `docs/architecture.md` | modified: Tools rows, CG5, CG81, note, A6, Decisions |

### Deviations from plan
None. `README.md` has no old names.

### Commands run
- `dotnet format src/DBAnonymizer.sln --verify-no-changes` → exit 0
- `dotnet build` (sln) → 0 warnings, 0 errors; Release build of the csproj → 0/0
- scratch `public async Task Foo()` and `private async Task Bar()` in `src/Data` → each IDE1006 error (removed)
- `dotnet test --project tests/DBAnonymizer.Tests` → 186 passed, 1 skipped, 0 failed
