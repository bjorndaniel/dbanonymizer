VERDICT: CHANGES_REQUESTED

# Plan review: CHORE-008 Favicon from bjorndaniel.se, round 1

**Reviewed:** plan
**Reviewer:** Elizebeth (plan-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| P1 | major | Steps 1 and 3; Context found (`.gitattributes` bullet); WP1 files ("only if needed") | Line endings break E2.4, and step 1 cannot be carried out as written. (a) The local site checkout uses `core.autocrlf=true`, so its working copy `public/img/icons/safari-pinned-tab.svg` has CRLF line endings: 5505 bytes, SHA-256 `b820aa67…`. The live file has LF line endings: 5413 bytes, `ba4dc1ee…`. So step 1's "compare with live, stop if they differ" always stops on the SVG. An implementer who copies from the working copy gets a file that does not match E2.4. (b) This repo also has `core.autocrlf=true`, and its `.gitattributes` has only the TRACKER rule. The plan adds the attribute only "if `.gitattributes` would convert it". But it is `core.autocrlf` that converts, so read literally the step does nothing. The LF SVG then stays LF in the implementer's worktree, and the test passes there. Any fresh checkout or merge into `main` on Windows rewrites it to CRLF, so the hash test fails and the app serves bytes that differ from the site's (E2.4). The 4 binary files are safe: git detects them as binary. | Step 1: take each file from the live download, or from the site repo's committed blob (`git -C <site> show HEAD:public/...`; its SVG blob matches live, `ba4dc1ee…`), never from the working copy. Step 3 becomes unconditional, and `.gitattributes` moves into WP1 without "only if needed": add path-scoped rules, e.g. `src/wwwroot/favicon.ico binary` and `src/wwwroot/img/icons/** binary`. Do not add a global `*.svg -text`: that would change the checkout of the existing tracked `src/wwwroot/css/open-iconic/font/fonts/open-iconic.svg`. |
| P2 | minor | Tests | The expected hashes are "taken from the verified live file in step 1". Verified today: favicon.ico `4db866d850305efd08555eb7f2968142306c4f0b86fe661657e942a037bf5b3c`, 16x16 `946918751ddae992fff174981500fd6d766ff0b7a1330b02ca7160edcd4809a0`, 32x32 `d370afa3d71ce62d7327bbda3185e0b026c35c748d360ba74040455a6f842c21`, apple-touch `18b48dcea33ec65c729541ed56beae8c347641b3d9fa2d1cea1bcac822bc42f3`, SVG `ba4dc1ee2194afb7f2d252174502c2202a1fac56704382ddeb9c4f6ee86c5257`. The old default favicon.ico, for E1.2, is `26dc5ff4bfb9213291735808465e156d4a4691135f3815e3613761243e1f69c3`. | Optionally put these hashes in the plan, so the implementer and tester check against one fixed reference. |
| P3 | nit | Whole plan | At 5.4 KB the plan is somewhat over the ~4 KB budget for an S item. | No change needed. |

## Attacks the plan survived
- CSP: `img-src 'self' data:` and `default-src 'self'` (`src/Startup.cs:50-52`) allow same-origin icon and mask-icon loads. No change is needed (AC4).
- Static serving: `MapStaticAssets()` (`Startup.cs:62`) picks up new files under `src/wwwroot` at build time. Compressed variants decode to identical bytes.
- Relative hrefs: `<base href="~/" />` in `_Host.cshtml` makes `favicon.ico` and `img/icons/...` resolve from the app root.
- E1.2: `git ls-files` shows `src/wwwroot/favicon.ico` as the only `.ico` in the repo, and there is no `src/published` folder. Overwriting it removes the old icon everywhere. The test excludes `bin` and `obj`.
- The binary files (`.ico`, `.png`) contain NUL bytes in their headers, so `autocrlf` does not touch them.
- Live check: all 5 files return 200 with the expected content types, and the 4 binaries are byte-identical to the local checkout.
- AC3: the plan adds no manifest. The site's `site.webmanifest`, `browserconfig.xml`, mstile and android-chrome icons are correctly left out.
- Security: the change crosses no TB, and the SVG is used only as `mask-icon` (not inlined). Security-sensitive `no`, size S and UI-facing `yes` fit the change.
- The test approach follows the pattern of `StylesheetTests.SourceFile` (walking up from `AppContext.BaseDirectory`), and A5 uses no Testcontainers.

## Checked and fine
- CG14 and CG40: the README tech-stack line (README.md:380) is the right place for the vendored-asset entry.
- UX13 is not affected, because the favicon is not an in-page icon.
- `.editorconfig` `insert_final_newline` causes no conflict: the live SVG already ends with `\n`.

## Notes for the PM
- To get the hashes and byte counts, I downloaded the live icons into my session scratchpad (outside the repo). The site files are at `C:\Projects\bjorndaniel\bjorndanielse\public\img\icons\` (local checkout, CRLF SVG), and the repo files are `C:\Projects\bjorndaniel\dbanonymizer\.work\CHORE-008-favicon\.gitattributes` and `C:\Projects\bjorndaniel\dbanonymizer\.work\CHORE-008-favicon\src\Pages\_Host.cshtml`. I changed no files in the repo.
