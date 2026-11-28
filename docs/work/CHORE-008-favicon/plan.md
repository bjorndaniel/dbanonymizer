# Plan: CHORE-008 Favicon from bjorndaniel.se

| | |
|---|---|
| **ID** | CHORE-008 |
| **Type** | CHORE |
| **Status** | implemented 2026-11-28 |
| **Size** | S — 5 binary/SVG files copied, 1 head edit, 1 test, README line |
| **Security-sensitive** | no — static, same-origin images; CSP unchanged |
| **UI-facing** | yes — browser tab, bookmark and home-screen icons |
| **Opened** | 2026-11-28 |
| **Plan round** | 2 |

## Summary
Vendor the five icon files of bjorndaniel.se into `src/wwwroot` (replacing the default `favicon.ico`), add the matching `<link>` tags to `src/Pages/_Host.cshtml`, and guard it with a file-based test. No manifest.
- Source of the files: the live site (or the site repo's committed blobs, not its CRLF working copy), verified by SHA-256; `.gitattributes` marks them binary so line endings never change.
- Icons go to `wwwroot/img/icons/` (same layout as the site); `favicon.ico` stays at `wwwroot/favicon.ico`.
- Vendored assets are listed in the README tech stack (CG40).
- Security: none new; the existing CSP (`default-src 'self'`, `img-src 'self' data:`) already allows same-origin icons.
- UX: browser chrome only; no in-page change (UX13 not affected).

## Context found
- `src/Pages/_Host.cshtml` head has no icon links; `<base href="~/" />` makes relative hrefs work.
- `src/Startup.cs:50` CSP, unchanged. Static files already served from `src/wwwroot`.
- Source files exist: `bjorndanielse/public/favicon.ico`, `public/img/icons/{favicon-16x16.png,favicon-32x32.png,apple-touch-icon.png,safari-pinned-tab.svg}`.
- `tests/DBAnonymizer.Tests/StylesheetTests.cs` walks up from `AppContext.BaseDirectory` to find `src/wwwroot/...`: pattern to copy.
- Guidelines: CG14 (no CDN, no inline), CG40 (vendored asset declared and in README). Architecture A3.
- `.gitattributes` has only the TRACKER rule; `core.autocrlf=true` would rewrite the LF SVG to CRLF on Windows checkouts, so icon paths get explicit `binary` rules (step 3). No global `*.svg -text` (it would change the tracked `open-iconic.svg`).

## Work packages
| WP | Scope | Size | Files (exclusive) | Depends on |
|----|-------|------|-------------------|------------|
| WP1 | Vendor icons, head links, test, README | S | `src/wwwroot/favicon.ico`, `src/wwwroot/img/icons/*` (4 new), `src/Pages/_Host.cshtml`, `tests/DBAnonymizer.Tests/FaviconTests.cs`, `README.md`, `.gitattributes` | — |

## Steps
### WP1
1. **Copy and verify assets** — files above. Take the five files from the live downloads (`https://bjorndaniel.se/favicon.ico`, `/img/icons/...`) or from the site repo's committed blobs (`git -C C:\Projects\bjorndaniel\bjorndanielse show HEAD:public/...`), never from its working copy (CRLF SVG). Verify SHA-256 against the table under Tests; stop and report if they differ. Overwrites the old `favicon.ico` (E1.2: no other copy exists in the repo).
2. **Head links** — `src/Pages/_Host.cshtml`: after the stylesheet links add `rel="icon" href="favicon.ico"`, `rel="icon" type="image/png" sizes="32x32" href="img/icons/favicon-32x32.png"`, same for 16x16, `rel="apple-touch-icon" href="img/icons/apple-touch-icon.png"`, `rel="mask-icon" href="img/icons/safari-pinned-tab.svg" color="#191919"`. No manifest link.
3. **Binary safety** — `.gitattributes`: add `src/wwwroot/favicon.ico binary` and `src/wwwroot/img/icons/** binary`, so the SVG stays LF (5413 bytes) under `core.autocrlf`.
4. **README** — add "site icons from bjorndaniel.se (vendored in `src/wwwroot`)" to the tech stack line (CG40).
5. **Test** — `tests/DBAnonymizer.Tests/FaviconTests.cs` (see Tests).

## Tests
Tests read the source files (no server), like `StylesheetTests`. Expected SHA-256 constants (live files):
- favicon.ico `4db866d850305efd08555eb7f2968142306c4f0b86fe661657e942a037bf5b3c`
- favicon-16x16.png `946918751ddae992fff174981500fd6d766ff0b7a1330b02ca7160edcd4809a0`
- favicon-32x32.png `d370afa3d71ce62d7327bbda3185e0b026c35c748d360ba74040455a6f842c21`
- apple-touch-icon.png `18b48dcea33ec65c729541ed56beae8c347641b3d9fa2d1cea1bcac822bc42f3`
- safari-pinned-tab.svg `ba4dc1ee2194afb7f2d252174502c2202a1fac56704382ddeb9c4f6ee86c5257`
- old default favicon.ico (E1.2, must not match) `26dc5ff4bfb9213291735808465e156d4a4691135f3815e3613761243e1f69c3`

| AC | Test | Type | WP |
|----|------|------|----|
| AC1/E1.1 | `wwwroot/favicon.ico` SHA-256 equals the site's | unit | WP1 |
| AC1/E1.2 | exactly one `favicon.ico` under `src/` (outside `bin`/`obj`) and its hash is not the default's | unit | WP1 |
| AC2/E2.1-E2.4 | each of the four `img/icons` files exists with the expected hash; `_Host.cshtml` has the matching link with `type`/`sizes`/`color` and its href resolves to that file | unit | WP1 |
| AC2/E2.5 | `_Host.cshtml` has `rel="icon"` with href `favicon.ico`, file exists | unit | WP1 |
| AC3/E3.1 | `_Host.cshtml` has no `rel="manifest"`; no `site.webmanifest` under `src/wwwroot` | unit | WP1 |
| AC4/E4.1 | every `<link>` icon href in `_Host.cshtml` is relative (no `http`, no `//`), no inline script added; the Development run is checked manually (200s, no CSP console errors) and recorded by the Tester | unit + manual | WP1 |

Content types (`image/png`, `image/svg+xml`, `.ico`) come from ASP.NET's default static-file mapping, checked in the manual run.

## Security considerations
No trust boundary crossed (security model TB/T unaffected, no update needed). Inputs: none. Files are static, same-origin, vendored from the user's own site; no secrets, no new package, no remote loading (CG14). SVG is served as an image (`mask-icon`), not inlined, so its content does not execute in the page.

## UX considerations
Browser tab/bookmark/iOS/Safari pinned-tab icons only; no loading, empty or error states in the page. UX13 (in-page icons) is not affected. The mask-icon colour `#191919` matches the site.

## Risks and rollback
- Line-ending or encoding conversion corrupting the files: mitigated by hash test and step 3.
- Browsers cache favicons; the change may show late.
- Rollback: revert the commit.

## Out of scope
Web manifest, theme-color, in-page icons, changing the site itself.

## Revisions
Round 1: first plan.
Round 2: P1 accepted (source from live/committed blobs, unconditional path-scoped `.gitattributes`); P2 accepted (hashes in Tests); P3 nit, no change.
