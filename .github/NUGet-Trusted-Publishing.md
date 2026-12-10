# NuGet trusted publishing setup

This guide is for maintainers configuring the `ids-lib` and
`ids-tool.CommandLine` packages on NuGet.org. The workflow at
`.github/workflows/build.yaml` builds and tests the solution, then uses GitHub
Actions OpenID Connect (OIDC) to obtain a short-lived NuGet API key and publish
packages. No long-lived NuGet API key is needed by the updated workflow.

## Choose the publishing repository

The checked-in workflow currently permits publishing only from the `main` branch
of **`CBenghi/IDS-Audit-tool`**. Both the package-upload step and the publish job
check this repository name. Merely configuring the `buildingSMART` repository on
NuGet.org will not make that repository publish: both checks must first be changed
to `buildingSMART/IDS-Audit-tool` in its copy of `.github/workflows/build.yaml`.

| Setting | Current fork setup | buildingSMART repository setup |
| --- | --- | --- |
| GitHub repository | `CBenghi/IDS-Audit-tool` | `buildingSMART/IDS-Audit-tool` |
| Both workflow repository checks | `CBenghi/IDS-Audit-tool` | `buildingSMART/IDS-Audit-tool` |
| NuGet policy repository owner | `CBenghi` | `buildingSMART` |
| NuGet policy repository name | `IDS-Audit-tool` | `IDS-Audit-tool` |
| NuGet policy workflow file | `build.yaml` | `build.yaml` |
| GitHub environment and NuGet policy environment | `nuget` | `nuget` |
| NuGet policy owner and workflow login user | `buildingSMART` | `buildingSMART` |

Create a separate NuGet policy for each repository that should be trusted. A
policy for the fork grants that repository permission to publish the scoped
packages, so only enable it if that trust is intended. Remove or disable it when
it is no longer needed. Protect the workflow and `main` branch in every trusted
repository.

## Configure GitHub

In the chosen repository:

1. Ensure `.github/workflows/build.yaml` contains the workflow changes and that
   **both** repository checks match the chosen repository as described above.
   The publish job uses `environment: nuget`, `id-token: write`, and
   `NuGet/login@v1` with `user: buildingSMART`.
2. Under **Settings > Environments**, create an environment named `nuget`.
   Configure its deployment branch policy to permit only `main`. If available,
   add required reviewers to approve publishing jobs. Check that the selected
   protection rules are supported by the repository's GitHub plan and visibility.
3. Protect `main` and changes to `.github/workflows/build.yaml`, for example with
   required pull request reviews and an appropriate branch protection rule or
   ruleset. Environment protection complements but does not replace workflow and
   branch protection.
4. Ensure GitHub Actions is enabled and permitted to use the actions referenced
   by the workflow, including `NuGet/login`. No environment secret is required
   for the NuGet API key: the publish job exchanges its OIDC token for a
   temporary key.

## Configure NuGet.org

1. Sign in to NuGet.org as an active member who can create a trusted publishing
   policy for the `buildingSMART` NuGet organization. Confirm the organization
   owns both `ids-lib` and `ids-tool.CommandLine`.
2. Open the account menu and select **Trusted Publishing**, then add a policy.
   Choose `buildingSMART` as the **policy owner**. This is the NuGet organization,
   not necessarily the GitHub repository owner.
3. Enter the GitHub repository owner and repository name from the appropriate
   table column above. Enter `build.yaml` as the workflow file **name only**,
   without `.github/workflows/`, and `nuget` as the environment.
4. Under policy scopes, allow pushing **new versions of existing packages** for
   `ids-lib` and `ids-tool.CommandLine`, using exact package ID patterns or
   separately scoped entries as supported by the NuGet interface. Avoid a broad
   wildcard, and do not grant new-package or unlist permissions unless needed.
5. Save the policy and verify that it is active. If NuGet reports a pending
   seven-day activation, follow the UI instructions and complete a successful
   publish in that window; the policy may otherwise become inactive. A policy
   owned by an organization can also become inactive if its creator is no
   longer an active member.

The workflow's `NuGet/login` user must match the policy owner. If a different
NuGet owner is intentionally chosen, update the workflow login user and ensure
that owner has the appropriate rights to both packages.

## Verify

1. Merge the configured workflow into `main`. A push to `main` runs it; you may
   also run **build** manually from the Actions tab with `main` selected. Pull
   requests and runs on other branches do not publish. Approve the `nuget`
   environment deployment if approval is required.
2. Check that build and tests pass, the package artifact is uploaded, the
   `publish` job runs, and the NuGet login and push steps succeed. Check the
   package pages and version numbers on NuGet.org. The workflow uses
   `--skip-duplicate`: a successful run can skip existing versions rather than
   publishing a new one. Use an appropriately reviewed, previously unpublished
   package version to verify an actual publish; a published version cannot be
   overwritten.

If the publish job is skipped, check the repository and branch conditions. If
login fails, check policy ownership, repository, workflow filename, environment,
policy status, and the job's `id-token: write` permission. If the push is
rejected, check the policy scopes, package ownership, and package version.

References: [NuGet trusted publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing),
[NuGet/login](https://github.com/NuGet/login), and
[GitHub deployment environments](https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments).
