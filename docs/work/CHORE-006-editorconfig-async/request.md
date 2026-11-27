# Request: CHORE-006 Root editorconfig and Async method names

**ID:** CHORE-006  **Type:** CHORE
**Requested by:** user, 2026-11-27

## What the user asked for
Follow-up of CHORE-002 (its D1 and D3): move `.editorconfig` to the repository root, make `dotnet format` pass, rename the async methods without the suffix and enforce the suffix.

## Problem / motivation
See the referenced project documents.

## Acceptance criteria
- [ ] AC1: `.editorconfig` is at the repository root with `root = true`, a `[*]` section (4-space indent, final newline) and `csharp_style_namespace_declarations = file_scoped`, and covers `src/` and `tests/` (CHORE-002 D1)
  - E1.1: `src/.editorconfig` no longer exists; its existing settings are kept in the root file (assumed)
  - E1.2: `Program.cs` and `AnonymizerService.cs` use file-scoped namespaces (assumed)
- [ ] AC2: `dotnet format src/DBAnonymizer.sln --verify-no-changes` exits 0 (CHORE-002 D1)
  - E2.1: the 2 diffs at `src/Data/MessageService.cs:7` and `src/Startup.cs:2` are fixed (docs/coding-guidelines.md CG81)
- [ ] AC3: `ConnectToDatabase`, `PreviewReplace`, `ExecuteReplace`, `GetColumns` and `ShowExample` in `AnonymizerService` are renamed with the `Async` suffix; every caller and test is updated; behaviour is unchanged (CHORE-002 D3)
  - E3.1: the full test suite passes before and after with the same results (assumed)
  - E3.2: Razor event handlers (`Connect`, `Save`) keep their names (docs/coding-guidelines.md CG5)
- [ ] AC4: a naming rule in `.editorconfig` requires the `Async` suffix on methods returning `Task`/`ValueTask`, at severity `error` (D1)
  - E4.1: a new `public Task Foo()` in `src/Data` → build fails (D1)
  - E4.2: Razor event handlers and test methods excluded as CG5 says, or the plan states how they are handled (assumed)
  - E4.3: the 6 private Task helpers in AnonymizerService are renamed with the Async suffix and the rule covers private methods (D2)
- [ ] AC5: `docs/coding-guidelines.md` CG5 and CG81 are updated to say the rename and the format fixes are done

## Questions
- Q1 → D1

## Project context
- `docs/architecture.md`: A1-A23, the stack and patterns as the code is (Blazor Server monolith, SqlClient set-based SQL, xunit.v3 on MTP, GitHub Actions deploy).
- `docs/coding-guidelines.md`: CG1-CG82; CG5 (Async suffix, renames by a separate chore), CG81 (format gate), CG50/CG51 (integration tests on real SQL Server).
- `docs/security-model.md`: AC1-AC5, TB1-TB8, T1-T20.
- `README.md`: Settings (`Anonymizer` section, self-hosters may switch protections off by environment variable), Running the tests (LocalDB or `DBANONYMIZER_TEST_SQL`).

## Constraints and non-goals
No behaviour change. No renames beyond the 5 public methods and the 6 private helpers (D2).
