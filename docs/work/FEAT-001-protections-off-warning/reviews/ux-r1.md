VERDICT: APPROVED

# UX review: FEAT-001 Warning when hosted protections are off, round 1

**Reviewed:** diff vs base_commit + untracked files. Sources: `docs/ux-guidelines.md` (UX10-UX53, the new UX16), README Settings, the existing UI (`MainLayout.razor`, `site.css`, Bootstrap 4.3.1), `.devagents/ux-defaults.md` and WCAG 2.2 AA. I did not see the running app (see Notes).
**Reviewer:** Mavis (ux-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| U1 | minor | src/Data/ProtectionCheck.cs:22 | The banner list item reads "**RestrictConnections**: connections to any address, including private networks, with any sign-in method." It does not say whether this is allowed or blocked. An operator skimming the banner may read it as what the setting restricts rather than what is now allowed (default rules: specific copy; UX43 full sentences). The two limit items ("no limit on ...") are clear. | Say it outright. Either change the Effect to "allows connections to any address, including private networks, with any sign-in method", or have the component render "`<Setting>` is off: `<Effect>`." |
| U2 | nit | src/Components/ProtectionsWarning.razor:13 | "(see Settings in the README)" points to a document the reader has to go and find. | Optionally make "Settings in the README" a link to the README's Settings section on GitHub, with `target="_blank"` (UX53, as the footer link does). |

## Checked and fine
- UX16 is added in the same item. The banner follows it: `alert alert-warning`, `oi-warning` with `aria-hidden`, a bold first sentence, what to do, no dismiss button.
- Contrast (from the code): Bootstrap 4.3.1 `.alert-warning` is `#856404` on `#fff3cd`, about 4.96:1, so it meets UX33 / WCAG 1.4.3. `site.css` sets no colour on `strong`/`li`/`div` that would override it.
- The warning is not carried by colour alone: it has text, an icon and a bold heading sentence (UX34).
- Semantics: the protections are a real `<ul>`. The banner has no controls, so there is nothing for the keyboard to reach. It has no live-region role, which is right for static content that is in the first render.
- Placement: the banner is inside `.cover-container`, above `@Body`, and adds no width (UX51). It has no inline styles or new colours (UX10). `.protections-warning` is only a test hook and has no CSS.
- Copy: sentence case, full sentences, the README's setting names kept exactly, no blame (UX41-UX43). The README documents the banner (AC4).
- The rejection message for service-principal sign-in ("Authentication=ActiveDirectoryServicePrincipal is not allowed. Use a SQL login.") names what failed and the fix (UX26).
- States: Development and all-on show nothing, and any protection off shows the banner. Nothing is blocked (AC2).

## Notes for the PM
- I could not look at the banner in a browser:
  - No Playwright tools were available in this session, although `preview` started the app (and I stopped it again).
  - The `uxPreview` command in `.devagents/config.json` forces `--environment Development`, and the banner never shows in Development. So even with Playwright the preview could not show it.
  - Two things would help a later UX review: a second preview profile that runs Production with `Anonymizer__RestrictConnections=false`, and working Playwright tools.
- The look at 1280x800 and 1920x1080 is unchecked, in particular how much the banner pushes the page down with all three items listed.
- The preview stop listed no changed files.
