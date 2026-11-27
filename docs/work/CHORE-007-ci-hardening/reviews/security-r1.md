VERDICT: APPROVED

# Security review: CHORE-007 CI hardening, round 1

**Reviewed:** diff vs base_commit 5cd9337 + untracked files (`.github/workflows/main_anonymizer.yml`, `docs/security-model.md`, `docs/work/TRACKER.md`, item folder)
**Reviewer:** Bruce (security-reviewer)

## Threat model
- Boundary: TB6 (GitHub repo and Actions to Azure Web App). Asset: AS6, and through T19 every visitor's AS1 credentials.
- Threat: T19 (supply chain or CI compromise deploys code that collects credentials). The change narrows it in two ways: action refs can no longer be moved, and `GITHUB_TOKEN` is read-only.
- Entry points are unchanged: `push` to `main` and `workflow_dispatch`. There is no `pull_request` or `pull_request_target`, so fork code never runs with secrets.
- Secret handling is unchanged: `AZUREAPPSERVICE_PUBLISHPROFILE` is used only in the deploy step, in the `Production` environment. No actor or access rule is added. TB6 and T19 are updated in the same diff, as the security model requires.

## Findings
| ID | Severity | Location | Problem | Required change |
|----|----------|----------|---------|-----------------|
| S1 | nit | .github/workflows/main_anonymizer.yml:34 | [info] `actions/checkout` keeps its default `persist-credentials: true`, so the token stays in `.git/config` while the later build, test and publish steps run. The token is now `contents: read` only, so a malicious NuGet package or test could at most read this repo, which is public anyway. The plan puts this out of scope. | Optional, in a later item: add `with: persist-credentials: false` to the checkout step. |
| S2 | nit | .github/workflows/main_anonymizer.yml:22 | [info] Parts of the build still have no fixed version: the `mssql/server:2022-latest` image, `dotnet-version: '10.0.x'`, and the install script that setup-dotnet downloads. The plan puts these out of scope. Only the image runs in the build job, and only as a test service, so the risk to the deployed artifact is low. Pins are also updated by hand; T19 already lists this gap. | None now. If T19 is worked on again, consider a digest pin for the image and Dependabot for `github-actions`. |

## Checked and fine
- I ran `git ls-remote` on all five SHAs myself. Each one equals both the major tag in use and the version in its comment. For `azure/webapps-deploy`, the pin is the dereferenced `v3^{}` commit `02a81bea…`, not the tag object `b686016…`.
- No `uses:` line is left on a tag. There are no other workflow files under `.github/`.
- `permissions: contents: read` is at the top level, and no job asks for more. setup-dotnet's default `token` input only needs read access. upload-artifact and download-artifact v4 use `ACTIONS_RUNTIME_TOKEN`. webapps-deploy authenticates with the publish profile. GitHub creates the `Production` deployment record itself. So nothing should fail with a 403.
- Triggers, the service container, env values, step commands, the environment and the secret reference are byte-for-byte unchanged. No new expression interpolation was added, so there is no new path for script injection.
- The `Test_password123!` SA password was already there before this change, and the security model's assumptions describe it as a throwaway CI test password. It is not new exposure.
- The TB6, T19 and Revisions edits in `docs/security-model.md` match the code. OIDC (open question 5) stays open, as D1 requires.
- The item folder and the TRACKER diff contain no secrets, only names of secrets.
- No new dependency, and no Dockerfile or infrastructure change.
