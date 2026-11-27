VERDICT: APPROVED

# Plan review: CHORE-006 Root editorconfig and Async method names, round 2

**Reviewed:** plan
**Reviewer:** Elizebeth (plan-reviewer)

## Earlier findings
| ID | Severity | Status | Note |
|----|----------|--------|------|
| P1 | major | resolved | Step 5 now adds `dotnet_diagnostic.IDE1006.severity = error` and the two PascalCase rules (`private` + `const`, `private` + `static`) at `suggestion`. This is the configuration I verified in round 1: the build gave exactly the 11 "Missing suffix" errors, none in `tests/` and none in `.razor` files. The Summary no longer claims that `EnforceCodeStyleInBuild` alone is enough, and it declares the side effect (a private instance field without `_` now fails the build). Step 8 checks that no other IDE1006 errors appear, and Risks names the "later `suggestion` rule becomes an error" trap. |
| P2 | major | resolved | WP1 now includes `docs/architecture.md`. Step 7 updates A6 (`docs/architecture.md:16`) and adds a Decisions line. The `## Decisions` section exists at `docs/architecture.md:33`. Step 7 also updates the Tools rows at `docs/coding-guidelines.md:9-10` and the note at line 102. No other doc or workflow file names `src/.editorconfig` (checked with grep). |
| P3 | minor | resolved | `src/Data/MessageEventArgs.cs` is in WP1, and step 1 lists all 3 final-newline fixes and uses the sln path. |
| P4 | minor | resolved | The Razor fallback is gone. The CG5 wording in step 7 says `.razor` code and `tests/` are not checked. |

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| P5 | minor | Step 7 (Tools rows wording) | Step 7 lists "IDE0161 file-scoped at `warning`" under "what stays IDE-only". With `EnforceCodeStyleInBuild`, IDE0161 shows up in `dotnet build` as a warning: in round 1 the base build reported it twice. CG80 (`docs/coding-guidelines.md:18`, must, 0 warnings) therefore applies to it. | In the Tools rows, describe IDE0161 as a build warning (counted by CG80), not as IDE-only. The implementer can settle this wording in step 7. |

## Attacks the plan survived
- The `[tests/**.cs]` override sets only the Async rule to `none`, so the `_` rule still runs in tests at `error`. In my round-1 run of this configuration, tests had no IDE1006 hits, so the tests project still builds.
- The PascalCase static rule also covers `private static readonly` fields, which include all 15 flagged fields. A more specific rule (one with modifiers) beats the general `_` rule whatever their order in the file (verified in round 1).
- The new rules add no setting that would make existing `.razor` members fail the build. Razor output is generated code and is not analysed.
- CG5's text ("in `src` and in tests") versus the tool exempting tests: step 7 says the tool does not check `tests/`, and the guideline still applies by hand. This matches E4.2 and CG54.
- Step 7's scope covers every place in docs that names the old setup (grep on `docs/*.md` and `README.md`: A6, CG lines 9, 10, 29 and 102).
- Classification: M, not security-sensitive, not UI-facing is still right. The revision adds config and doc lines and no new dependency. The CI workflow file is unchanged, and step 8 runs its build command.
- Plan size is 10.6 KB, at the M budget and not far over it.

## Checked and fine
- No repository files were changed by this review.
