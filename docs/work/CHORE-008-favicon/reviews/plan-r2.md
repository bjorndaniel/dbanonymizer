VERDICT: APPROVED

# Plan review: CHORE-008 Favicon from bjorndaniel.se, round 2

**Reviewed:** plan
**Reviewer:** Elizebeth (plan-reviewer)

## Earlier findings
| ID | Status | Note |
|----|--------|------|
| P1 | resolved | Step 1 now takes the files from the live site or from the site repo's committed blobs, never its working copy. Step 3 is unconditional and uses the path-scoped rules `src/wwwroot/favicon.ico binary` and `src/wwwroot/img/icons/** binary`. `.gitattributes` is in WP1 without "only if needed". I checked the committed blobs: `git -C C:\Projects\bjorndaniel\bjorndanielse show HEAD:public/img/icons/safari-pinned-tab.svg` hashes to `ba4dc1ee…` and `HEAD:public/favicon.ico` to `4db866d8…`, both matching the hashes in the plan. |
| P2 | resolved | All six SHA-256 constants are under Tests and match the values I verified in round 1. |
| P3 | n/a | Nit, no change needed. |

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| P4 | nit | Whole plan | The plan is now 6.3 KB, against a budget of about 4 KB for an S item. | No change needed. |

## Attacks the plan survived
- **Trailing `/**` in `.gitattributes`:** git applies gitignore pattern rules to attribute paths, so `src/wwwroot/img/icons/**` matches every file in that directory. The directory does not exist yet, and nothing else matches the rule today. The tracked `open-iconic.svg` is not affected.
- **Copying a committed blob in PowerShell 5.1:** `git show … > file` re-encodes the output and would corrupt the files. Step 1's mandatory SHA-256 check with "stop and report" catches that, so no plan change is needed.
- **E1.2 after the step 1 change:** overwriting `src/wwwroot/favicon.ico` is still the only change needed. It is the only `.ico` in the repo.
- **Fresh Windows checkout or merge into `main`:** with the `binary` rule the SVG is not converted, so it stays 5413 bytes with LF line endings, and the hash test holds on any clone.
- **Unchanged parts (CSP, static serving, `<base href>`, AC3, classification):** re-checked against the revision. Nothing new is at blocker level.

## Notes for the PM
- This round I only ran read-only commands: `.gitattributes`, `git check-attr`, the `src/wwwroot` listing in `C:\Projects\bjorndaniel\dbanonymizer\.work\CHORE-008-favicon`, and `git show` hashes from `C:\Projects\bjorndaniel\bjorndanielse`. I changed no files.
