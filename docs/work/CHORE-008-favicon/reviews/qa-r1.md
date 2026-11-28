VERDICT: APPROVED

# QA review: CHORE-008 Favicon from bjorndaniel.se, round 1

**Reviewed:** diff vs base_commit 1d3f4fa + untracked files
**Reviewer:** Agnes (QA Reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| Q1 | minor | `docs/work/CHORE-008-favicon/test-report.md` (AC4) | The manual part of the AC4/E4.1 row in the plan's Tests table ("no CSP console errors") was not done. The Tester checked only with curl and no browser console was inspected. I did not rate it major because the risk is covered another way. The CSP at `src/Startup.cs:51` (`default-src 'self'; ... img-src 'self' data:`) is unchanged. `Every_icon_href_resolves_to_a_local_file` checks that all five icon hrefs are relative and local, and B3 showed that test catches a hot-link. So a CSP violation cannot happen with this markup. | Load the main page in Development in a real browser, check the console (for example during the UX review), and record the result in the test report. |

## QA evidence
Assurance: standard.

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| Step 1: copy and verify assets | `src/wwwroot/favicon.ico`, `src/wwwroot/img/icons/{favicon-16x16.png,favicon-32x32.png,apple-touch-icon.png,safari-pinned-tab.svg}` | done. I ran `sha256sum` on all five: they match the plan's table, and they match the live https://bjorndaniel.se files, which I fetched myself. The SVG is 5413 bytes. |
| Step 2: head links | `src/Pages/_Host.cshtml:20-24` | done, no manifest link |
| Step 3: binary safety | `.gitattributes:3-4` | done. `git check-attr` shows `binary: set` on favicon.ico and the SVG. |
| Step 4: README | `README.md:380` | done (CG40) |
| Step 5: test | `tests/DBAnonymizer.Tests/FaviconTests.cs` | done |
| AC1/E1.1 | `FaviconTests.Root_favicon_is_the_site_favicon` | done, checks the row |
| AC1/E1.2 | `FaviconTests.Old_default_favicon_is_gone` | done. It asserts a single favicon.ico under `src/` outside bin/obj, and that its hash is not the default's. The base commit's favicon hash equals the plan's "old default" constant. |
| AC2/E2.1-E2.4 | `FaviconTests.Icon_file_is_the_site_icon` (4 cases) and `FaviconTests.Head_links_the_site_icon_set` | done. It checks hashes, `type`, `sizes`, `color` and each href. |
| AC2/E2.5 | `FaviconTests.Head_links_the_root_favicon` | done, checks the href and that the file exists |
| AC3/E3.1 | `FaviconTests.No_web_manifest_is_declared_or_served` | done |
| AC4/E4.1 | `FaviconTests.Every_icon_href_resolves_to_a_local_file`, `FaviconTests.Every_script_is_external`, plus a manual run | unit tests done. The manual run is partial: curl got 200s with the right content types, but no browser console was checked (Q1). |

Ownership: every changed file belongs to WP1 except `docs/work/TRACKER.md`, which is the PM's tracker row. No hunks are unplanned.

### Coverage and CRAP
`crap CHORE-008-favicon` found 0 changed functions (0 major, 0 minor). The change has no C# production code. The changed files it reports as not in the coverage report are `.gitattributes`, `README.md`, `TRACKER.md` and `safari-pinned-tab.svg`; none of them are code.

### Mutation testing
Stryker (`quality.mutation`): `mutate CHORE-008-favicon` printed "no changed production code to mutate". The changed production files are markup and static assets only, so I used the hand-break limit for a review without a framework.

### Breaks
Tests run for every break: `dotnet test tests/DBAnonymizer.Tests/DBAnonymizer.Tests.csproj --filter "FullyQualifiedName~FaviconTests"`

| # | Break | File:line | Result |
|---|---|---|---|
| B1 | AC2/E2.4: mask-icon color changed | src/Pages/_Host.cshtml:24 | caught: Head_links_the_site_icon_set |
| B2 | AC2/E2.2: 16x16 link points at the 32x32 file | src/Pages/_Host.cshtml:22 | caught: Head_links_the_site_icon_set |
| B3 | AC4/CG14: root favicon hot-linked from bjorndaniel.se | src/Pages/_Host.cshtml:20 | caught: Head_links_the_root_favicon |
| B4 | AC3/E3.1: manifest link added | src/Pages/_Host.cshtml:24 | caught: No_web_manifest_is_declared_or_served |
| B5 | AC2/E2.4: one byte of the vendored SVG changed | src/wwwroot/img/icons/safari-pinned-tab.svg:8 | caught: Icon_file_is_the_site_icon (safari-pinned-tab) |

5 breaks: 5 caught, 0 survived. The breaks list is in `C:\Projects\bjorndaniel\dbanonymizer\.work\CHORE-008-favicon\docs\work\CHORE-008-favicon\reviews\qa-r1-breaks.json`.

## Checked and fine
- The tests read the real files under `src/` and the real `_Host.cshtml`. There are no mocks, no skipped or focused tests, and no swallowed exceptions.
- The expected hashes are constants taken from the live site, not computed from the vendored files, so the tests are not tautologies.
- No other `favicon.ico` and no `*webmanifest*` exist in the worktree outside bin/obj.
- The CSP in `src/Startup.cs` is unchanged.

## Notes for the PM
- I did not write `reviews/qa-r1.md`: my role writes only the breaks list, so this response is the review to save under that name.
- The test report says the Tester's dev server (DBAnonymizer.exe on :5199) is still running. Stop it before merging or removing the worktree.

Restored: yes
