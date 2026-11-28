# Implementation: CHORE-008 Favicon from bjorndaniel.se — WP1

## Round 1
**Plan steps covered:** WP1 steps 1, 2, 3, 4, 5
**Addresses findings:** n/a
**Disputes findings:** none

### Files changed
| File | Change |
|------|--------|
| `src/wwwroot/favicon.ico` | modified — replaced the default with the site favicon (15086 bytes) |
| `src/wwwroot/img/icons/favicon-16x16.png` | added — site 16x16 PNG |
| `src/wwwroot/img/icons/favicon-32x32.png` | added — site 32x32 PNG |
| `src/wwwroot/img/icons/apple-touch-icon.png` | added — site apple-touch-icon |
| `src/wwwroot/img/icons/safari-pinned-tab.svg` | added — site mask icon (5413 bytes, LF) |
| `src/Pages/_Host.cshtml` | modified — five icon `<link>` tags after the stylesheets; no manifest |
| `tests/DBAnonymizer.Tests/FaviconTests.cs` | added — hash and head-link checks (11 tests) |
| `README.md` | modified — site icons added to the tech stack line (CG40) |
| `.gitattributes` | modified — `binary` rules for `favicon.ico` and `img/icons/**` |

### Deviations from plan
None. Assets were taken from the site repo's committed blobs (`git show HEAD:public/...`); all five SHA-256 values match the plan.

### Findings with no change, and disputed findings
n/a

### Minor findings not fixed
n/a

### Commands run
- `sha256sum` on the five copied files: all match the plan's table.
- `cd tests/DBAnonymizer.Tests && dotnet test --filter "FullyQualifiedName~FaviconTests"`: 11 passed, 0 failed.
- `dotnet format whitespace tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj --verify-no-changes --include tests/DBAnonymizer.Tests/FaviconTests.cs`: no changes.
- Not run: the Development-mode browser check (E4.1: 200s and no CSP console errors), left to the Tester.
