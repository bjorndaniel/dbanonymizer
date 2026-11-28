# Request: CHORE-008 Favicon from bjorndaniel.se

**ID:** CHORE-008  **Type:** CHORE
**Requested by:** user, 2026-11-28

## What the user asked for
"i want the same faviocon here as my bjorndaniel.se site"

Intake: the user chose the full icon set (D1), not only `favicon.ico`.

## Problem / motivation
The app serves a default `src/wwwroot/favicon.ico` and declares no icon `<link>` tags. The user wants the app to carry the same icon as their site https://bjorndaniel.se.

bjorndaniel.se declares (checked live on 2026-11-28, all return 200):
- `/favicon.ico` (image/vnd.microsoft.icon, 15086 bytes)
- `/img/icons/favicon-32x32.png` (image/png, sizes 32x32)
- `/img/icons/favicon-16x16.png` (image/png, sizes 16x16)
- `/img/icons/apple-touch-icon.png` (apple-touch-icon)
- `/img/icons/safari-pinned-tab.svg` (mask-icon, color `#191919`)
- `/site.webmanifest`

The site's source is also checked out locally at `C:\Projects\bjorndaniel\bjorndanielse` (outside this repo).

## Acceptance criteria
- [ ] AC1: The app's favicon is the bjorndaniel.se favicon.
  - E1.1: GET `/favicon.ico` on the app → bytes identical to https://bjorndaniel.se/favicon.ico (user)
  - E1.2: the old default `favicon.ico` is no longer served anywhere in the app (user)
- [ ] AC2: The page head declares the bjorndaniel.se icon set, each pointing to a file vendored under `src/wwwroot`. (D1)
  - E2.1: `<link rel="icon" type="image/png" sizes="32x32">` → its href returns 200 `image/png`, bytes identical to bjorndaniel.se's 32x32 PNG (D1)
  - E2.2: `<link rel="icon" type="image/png" sizes="16x16">` → 200 `image/png`, identical to bjorndaniel.se's 16x16 PNG (D1)
  - E2.3: `<link rel="apple-touch-icon">` → 200 `image/png`, identical to bjorndaniel.se's (D1)
  - E2.4: `<link rel="mask-icon" color="#191919">` → 200 `image/svg+xml`, identical to bjorndaniel.se's safari-pinned-tab.svg (D1)
  - E2.5: `<link rel="icon" href=".../favicon.ico">` → 200, the file of E1.1 (D1)
- [ ] AC3: No web manifest is added. (assumed)
  - E3.1: the app serves no `site.webmanifest` and the head has no `rel="manifest"` link: bjorndaniel.se's manifest carries that site's name and branding (assumed)
- [ ] AC4: The icons load with the app's existing Content Security Policy unchanged and no console errors. (`docs/coding-guidelines.md` CG14)
  - E4.1: app started in Development, main page loaded → every icon request 200, no CSP violation in the console (CG14)

## Questions
- Q1: Full icon set or only `favicon.ico`? → D1 (full set), see AC2.
none open

## Project context
- `docs/coding-guidelines.md`: CG14, no CDN assets; the CSP (`src/Startup.cs`) blocks anything not served locally. CG40, a vendored asset is declared in the plan and listed in the README tech stack.
- `docs/ux-guidelines.md`: UX13 limits in-page icons to open-iconic; the favicon is not an in-page icon.
- `docs/architecture.md`: A3, Blazor Server UI; static files under `src/wwwroot`.

## Constraints and non-goals
- Icons are copied into the repo (no hot-linking to bjorndaniel.se).
- No web manifest (AC3). No change to in-page icons.
