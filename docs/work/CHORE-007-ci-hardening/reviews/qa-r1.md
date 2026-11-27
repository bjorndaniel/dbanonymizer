VERDICT: APPROVED

# QA review: CHORE-007 CI hardening, round 1

**Reviewed:** diff vs base_commit 5cd9337 + untracked files
**Reviewer:** Agnes (qa-reviewer)

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| Q1 | nit | docs/work/CHORE-007-ci-hardening/test-report-WP1.md | The plan's Tests section says the Tester "records the output in the test report". The report lists only pass/fail per check, with no commands or output. I re-ran every check myself (see QA evidence), so nothing is unproven. | Optional: add the commands and their short output to the report. |

## QA evidence
Assurance: standard. The change is a workflow file and a document, so there is no unit test code. The "tests" are the plan's static checks. I re-ran them myself as one Python/PyYAML/git command and used it as the test command for the breaks.

### Traceability
| Plan step / test | Implemented at | Status |
|---|---|---|
| Step 1 Resolve SHAs | `git ls-remote` run by me today: checkout v4 = v4.4.0 = 11d5960a…; setup-dotnet v4 = v4.3.1 = 67a3573c…; upload-artifact v4 = v4.6.2 = ea165f8d…; download-artifact v4 = v4.3.0 = d3f86a10…; webapps-deploy v3^{} = v3.0.8 = 02a81bea… (the tag object b686016b… was correctly not used) | done |
| Step 2 Pin | .github/workflows/main_anonymizer.yml:34, 37, 53, 67, 73 | done |
| Step 3 Permissions | .github/workflows/main_anonymizer.yml:12-13. No job-level `permissions:`; nothing else in the file changed | done |
| Step 4 Security model | docs/security-model.md:3 (Last updated), :43 (TB6), :68 (T19: two gaps removed, Dependabot gap added, other gaps kept, status `partly`), :89 (Revisions). Open question 5 (:85) unchanged | done |
| Tests AC1/E1.1 regex, 5 pins | test-report-WP1.md row 1; re-run by me: 5 `uses:` lines, all match, none on a tag | done, checks the row |
| Tests AC1/E1.2 ls-remote | test-report row 2; re-run by me: each SHA equals both the dereferenced major tag and the commented version | done, checks the row |
| Tests AC2 PyYAML | test-report row 3; re-run: `{'contents': 'read'}`, `[False, False]` for job-level keys | done, checks the row |
| Tests AC3/E3.1 parse, triggers, diff | test-report row 4; re-run: parses; triggers `{'push': {'branches': ['main']}, 'workflow_dispatch': None}`; after the pins and the block are normalized away, the file matches the base blob exactly | done, checks the row |
| Tests AC3 first run on main | manual, after merge (user) | pending by design |
| Tests AC4 review | reviewed in this round: TB6 and T19 match step 4 | done |
| Work packages | Both changed files are owned by WP1. docs/work/TRACKER.md is the PM's tracker, not a WP file | fine |

No unplanned hunks.

### Coverage and CRAP
`quality` is not set up in .devagents/config.json, and there is no coverage tool that applies to a YAML workflow. Not applicable.

### Mutation testing
Not run: `quality.mutation` is not set up, and there is no framework for YAML workflows.

### Breaks
Command: `node .devagents/devagents.mjs breaks CHORE-007-ci-hardening .work/CHORE-007-ci-hardening/docs/work/CHORE-007-ci-hardening/reviews/qa-r1-breaks.json`. The test is the static-check one-liner stored in that file: regex, PyYAML permissions and triggers, diff against the base blob, and `git ls-remote` SHA/tag match. It passed unbroken first.

| # | Break | File:line | Tests run | Result |
|---|---|---|---|---|
| B1 | AC1/E1.2: webapps-deploy pinned to the v3 tag object, not the commit | .github/workflows/main_anonymizer.yml:73 | static checks | caught: AssertionError: sha |
| B2 | AC1/E1.2: version comment v4.6.2 -> v4.6.1 | .github/workflows/main_anonymizer.yml:53 | static checks | caught: AssertionError: sha |
| B3 | AC2: deploy job gets job-level `contents: write` | .github/workflows/main_anonymizer.yml:60 | static checks | caught: AssertionError: jobperm |
| B4 | AC2: top-level `contents: read` -> `write` | .github/workflows/main_anonymizer.yml:13 | static checks | caught: AssertionError: perm |
| B5 | AC3/E3.1: unplanned change (slot-name Production -> staging) | .github/workflows/main_anonymizer.yml:76 | static checks | caught: AssertionError: diff |

5 caught, 0 survived, 0 not tried.

## Checked and fine
- All five SHAs, checked against live `git ls-remote`. None of the tags has moved since planning.
- No `uses:` line is left on a tag. There are exactly five pins, each with an exact `# vX.Y.Z` comment.
- Triggers, service container, env, step commands, the environment and the secret are byte-identical to the base.
- The security model's TB6 and T19 wording matches plan step 4. The OIDC gap and open question 5 are kept.

## Notes for the PM
- The breaks file is at C:\Projects\bjorndaniel\dbanonymizer\.work\CHORE-007-ci-hardening\docs\work\CHORE-007-ci-hardening\reviews\qa-r1-breaks.json.
- Save this review as reviews/qa-r1.md.

Restored: yes
