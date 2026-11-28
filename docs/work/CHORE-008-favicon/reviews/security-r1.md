VERDICT: APPROVED

# Security review: CHORE-008 Favicon from bjorndaniel.se, round 1

**Reviewed:** diff vs base_commit 1d3f4fa + untracked files
**Reviewer:** Bruce (security-reviewer)

## Threat model
- Crosses only TB1 (browser to app) in the outbound direction: five static, same-origin image files and five `<link>` tags in `src/Pages/_Host.cshtml`. No input, data, state, access rule or package changes.
- Actors and permissions: unchanged. AS1/AS2 (credentials, data) are not touched.
- Threats that apply: T11 (XSS, through the SVG if it were scriptable or rendered inline) and CG14 (remote or inline assets that weaken the CSP). Both checked, below.
- `docs/security-model.md` needs no update: no actor, boundary or threat is added or changed.

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|

None.

## Checked and fine
- `src/wwwroot/img/icons/safari-pinned-tab.svg`: a potrace output made only of `svg`, `metadata`, `g` and 29 `path` elements. It has no `script`, event handlers, `href`/`xlink`, `foreignObject` or `ENTITY` declarations. The external DTD in the DOCTYPE is never fetched by browsers. It is linked as a `mask-icon`, not inlined. If it is opened directly, it is still covered by the app's CSP (`script-src 'self'`) and `nosniff`.
- The PNG and ICO files are valid images, as `file` reports: 16x16, 32x32 and 180x180 PNGs, and a 3-image ICO. They contain no embedded markup or URLs.
- The SHA-256 of all five files matches the plan's table, so the bytes are the user's site icons.
- `src/Pages/_Host.cshtml:20-24`: all hrefs are relative and same-origin, with no `http` or `//`. No inline script or style was added, and no manifest.
- `src/Startup.cs:50-53`: the CSP and security headers are unchanged. `img-src 'self'` covers the icons.
- `.gitattributes`: the path-scoped `binary` rules only change line-ending handling for these files and have no security effect.
- `tests/DBAnonymizer.Tests/FaviconTests.cs`: it reads files only. It has no secrets, network calls or writes.
- No dependency, CI or infrastructure changes. No text in the diff tries to instruct an AI agent. The item folder `.work/CHORE-008-favicon/docs/work/CHORE-008-favicon/` contains no secrets.
- No scanners were run: the change adds no packages and no code paths that a scanner would check.
