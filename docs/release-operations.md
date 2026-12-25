---
title: Release operations
description: Publish, verify, correct, and recover Forma releases on NuGet.org.
---

# Release operations

NuGet.org versions are immutable. Keep the existing `Forma.*` IDs under the Zigrok owner.
Organization ownership does not establish a reserved prefix. Renaming packages would require a
separate migration. The release manifest lists 20 libraries, two tools and six exclusions.
Review new IDs for availability, ownership, dependency compatibility and licensing before enabling
either publishing path.

Routine publishing paths require every package ID to be in `REGISTERED_IDS` in `scripts/release.py`.
The eight first registrations remain on hold. These are both runtime variants of HTML Build,
HTML Hot Reload and Stories, plus both command-line tools. The whole batch stays blocked until
a separate first registration process is approved, ownership is verified and the list is reviewed.
A public version index confirms registration only. Verify the Zigrok owner separately.

The publisher checks the manifest and bundle against an independent list of 22 packages and
16 symbol packages. Registration approval cannot change that list. Before uploading anything,
including symbols on a retry, the publisher checks every package against its NuGet version index.
A new version must be absent from both the index and archive storage. A retry requires an indexed
version with identical package contents. Missing or invalid indexes and conflicting results stop
the entire batch. Wait for indexing before retrying.

## One-time alpha.3 registration review

1. Run Release manually on protected `main` with the validation run ID blank. Freeze the
   successful run’s `packages-<attempt>` artifact for `0.1.0-alpha.3`. Independent QA checks
   the 22 packages, 16 symbols, clean installs, runtime selection and native libraries.
2. Verify the Zigrok owner, creator permissions, naming rights and version indexes. Obtain
   approval for the commit, SHA256SUMS digest, exact remaining new IDs and possible partial
   visibility. Configure the main-only `nuget-preview` environment with a required reviewer.
   Set its `APPROVED_COMMIT`, `APPROVED_CHECKSUM_SHA256` and space-separated
   `APPROVED_ABSENT_IDS` from the review. Keep routine preview publication disabled.
3. Temporarily allow new packages and versions on the existing Zigrok preview policy for
   these exact 22 names. Never use a wildcard. Only the eight names in `FIRST` may be new.
   Run Release on the same main commit with the reviewed validation run ID. Review the
   deployment before granting access. The job downloads the frozen files, obtains a
   short-lived NuGet credential and checks the manifest, identities and hashes before writing.
4. The publisher waits for both cores before uploading dependents and checks all indexed
   payloads before sending symbols. On failure, reconcile indexes, ownership and payloads.
   Retry only the same artifact after reviewing remaining absent IDs. Run
   `python3 -B scripts/test-first-registration.py` to exercise offline safeguards.
5. Restore versions-only scope and clear the approval variables after the attempt. Verify
   public restores and symbols. Review the normal registration list separately before
   enabling ongoing releases.

## Merge previews

1. Protect `main` with required reviews and passing CI. Review changes to release scripts,
   workflows and the package manifest. Restrict the GitHub environment `nuget-preview` to the
   branch `main` only. Keep `nuget-production` restricted to `v*` tags and protect tag creation.
2. Configure separate [NuGet trusted publishing policies](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing)
   owned by Zigrok for `zigrok/Forma`, workflow `release.yml`, each bound to its own environment.
   Set `NUGET_USER` to the NuGet profile name of the authorized policy creator.
   Limit package scope to the approved IDs. Allow new IDs only for a reviewed first publication,
   then limit scope to new versions. Check permission to publish symbols.
3. Leave the repository variable `FORMA_NUGET_PREVIEWS` unset during review. Run Release manually with the validation run ID blank
   for validation only, including on tags. Check artifact transfer between the self-hosted
   native runners and GitHub-hosted publication jobs. Pull requests use CI only.
4. After review set `FORMA_NUGET_PREVIEWS` to `true`. Only a normal push to `main` whose exact
   commit GitHub identifies as a merged pull request into `main` qualifies. Direct pushes,
   branch creation, force pushes and stable base versions skip previews. With the switch off,
   eligible merges still validate. Disable the switch and cancel outstanding runs to pause previews.

A numbered alpha, beta or rc base advances its last number and appends the Release workflow run
number. For example, `0.1.0-alpha.2` on run 12 yields `0.1.0-alpha.3.12`. Rerunning the same run
keeps the version. The workflow updates only the build checkout. Keep the workflow identity
and run counter intact. Select a higher version for the next deliberate tag, for example
`0.1.0-alpha.4` or, after stable release review, `0.1.0`. After a stable release, set a new
numbered prerelease base for the next development cycle.

## Validation and retry

Run `python3 -B scripts/test-release.py` to exercise eligibility and retries without credentials.
After building both native libraries, run `bash scripts/pack-release-packages.sh` and
`bash scripts/verify-published-packages.sh VERSION "$PWD/Artifacts/release-packages"` with the
actual package version. The latter uses a separate empty cache for each library and tool.

The release pack checks the two tools and four build task packages with
`scripts/check-authoring-notices.py`. When dependencies change, review the bundled assemblies,
localized resources, MSBuild hosts and license texts against their upstream sources. Update
`assets/authoring/Sources.md` and the matching package entries before reviewing new fingerprints
in `scripts/authoring-notices.json`. The tool smoke tests use an isolated install and validate a
sample view without SDL or OpenAL.

Publication downloads the validated bundle, checks its hashes and exact manifest file set, and
compares any existing primary packages by archive contents excluding the repository signature.
A mismatch stops the batch. After an interrupted push, wait for indexing, then rerun failed jobs
to reuse the original bundle. Only duplicate symbols tolerate conflicts. If the bundle is lost
or contents differ, investigate and select a fresh version. Never move an existing tag.
If indexing alone fails, rerun verification. Check symbol acceptance separately.

## Tagged release

Before creating a tag:

1. Confirm CI and the non-publishing Release dry run pass on the exact commit.
2. Confirm the version in `Directory.Build.props` matches the intended tag without the leading `v`.
3. Recheck every ID in `scripts/release-packages.json` on NuGet.org.
4. Run `make docs-check`. Review documentation for every changed API, behavior, package, support
   claim, migration, and screenshot; confirm visible maturity/version labels match the release.
5. Review `RELEASE_NOTES.md` against those documentation changes, the API compatibility report,
   package contents, checksums, and the complete runtime-peer manifest.
6. Create and push the tag only after those checks pass. The tag starts protected OIDC publication;
   no long-lived NuGet credential is involved.

The workflow publishes the validated artifact without rebuilding, waits for every primary package
to become available, restores every package from an empty cache, and then creates the matching
GitHub Release. A failed verification must prevent GitHub Release creation.

## Correct or unlist a release

Never overwrite an existing package version. If a published package is incorrect:

1. Stop further release automation and determine whether the defect affects one package or the
   shared peer version.
2. Unlist every affected package through the Zigrok organization on NuGet.org. Unlist the complete
   manifest version when runtime pairing or shared-version integrity is uncertain.
3. Add a prominent notice to the GitHub Release and release notes describing impact, affected
   package IDs, and the replacement version. Use a security advisory instead when disclosure must
   remain private until a fix is ready.
4. Correct the source, increment the version, rerun the complete release matrix, and publish a new
   tag. Do not reuse or move the old tag.
5. Keep the unlisted version and its evidence for diagnosis; deletion is reserved for NuGet.org
   policy or legal requirements.

## Symbol packages

The release manifest controls symbol publication. Both paths publish a `.snupkg` beside every
package except entries that explicitly set `"symbols": false`; the HTML and XAML build packages and both
tools are excluded. Symbol packages must come from the same validated artifact and version as
their `.nupkg`.

After publication, confirm NuGet.org accepts each expected symbol package and that Source Link points
to the released `zigrok/Forma` revision. If a symbol package alone is rejected, retain the workflow log
and correct its metadata. Push the matching validated `.snupkg` only when NuGet.org permits completing
that existing version; otherwise publish the correction under a new package version.

## Ownership and account recovery

The Zigrok NuGet.org organization is intentionally administered by the project owner while Forma is
a single-maintainer project. Keep Microsoft account recovery methods, MFA recovery material, and
NuGet.org recovery information outside the repository.

If account access is lost, recover the Microsoft account first and then contact NuGet.org support
with organization and package ownership evidence. For a future maintainer transfer, add the
successor to Zigrok, transfer package ownership and trusted-publishing administration, verify a
tagged release, and only then remove the original administrator.

## Credential or workflow compromise

Trusted publishing creates a short-lived credential for one bound repository, workflow, and
environment. There is no persistent NuGet API key to rotate. If the maintainer account, workflow,
or OIDC policy may be compromised:

1. Disable the Release workflow and remove or disable the Forma trusted-publishing policy on
   NuGet.org.
2. Revoke active GitHub and Microsoft sessions, rotate affected credentials, replace MFA recovery
   material, and review organization, repository, environment, tag, workflow, and NuGet audit logs.
3. Remove unauthorized tags or releases only after preserving evidence. Unlist unauthorized package
   versions; immutable versions cannot be repaired in place.
4. Review workflow and action changes from a known-good commit, restore the tag-restricted
   `nuget-production` policy, and run a non-publishing Release dry run before re-enabling tags.
5. Publish any correction under a new version and document the incident at the appropriate public
   disclosure level.

## MonoGame companion packages for alpha.3

The manual **Companion packages** workflow has its own allowlist and environment. It leaves the
regular 22-package release unchanged. Publish it after Forma.MonoGame 0.1.0-alpha.3 is indexed.

| Package | Intended use |
| --- | --- |
| Forma.Testing.MonoGame | Locator-based UI tests |
| Forma.Accessibility.MonoGame | Desktop development with the macOS AccessKit bridge, without trimming or NativeAOT |
| Forma.DynamicText.MonoGame.iOS | iOS static font backend in place of Forma.DynamicText.MonoGame |
| Forma.Svg.ThorVG.MonoGame.iOS | iOS static SVG backend in place of Forma.Svg.ThorVG.MonoGame |

Use the same version for all packages. The iOS executable must import the package build targets,
target .NET 10 for iOS 16 or later and select ios-arm64 or iossimulator-arm64. The targets link the
matching static libraries. Retain the bundled notices and third-party licenses in distributed apps.
Keep only one compatible MonoGame framework in the application.

The iOS text package includes FreeType 2.14.3 and HarfBuzz 14.4.0 statically.
This software is based in part on the work of the FreeType Team. The pack script collects
embedded grants and component notices in `licenses/Font-components.txt` from both pinned
source trees. Review the license files and update the notice digest in `scripts/companions.py`
when upgrading either library.

1. Use a clean macOS checkout with both pinned submodules, Xcode, .NET 10 with the iOS workload,
   Meson, CMake and Ninja. Run `bash scripts/pack-companions.sh`. It builds and links both Apple
   targets, validates all eight archives and exercises offline failure and recovery checks.
2. Dispatch from protected main with a blank run ID. Independently inspect the returned packages,
   matching PDBs, Source Link, license files and native architectures. Test clean package consumers.
3. Configure a dedicated Zigrok Trusted Publishing policy for exactly the four IDs above, repository
   zigrok/Forma, workflow companions.yml and main-only reviewed environment nuget-companions-preview.
   Use the same three approval variables as the main first registration. Record the full main SHA,
   SHA-256 of SHA256SUMS and space-separated IDs verified absent. Allow new IDs only during registration.
4. Dispatch again with the successful validation run ID. Review the deployment. On interruption,
   wait for indexing and verify existing payloads before updating the absent list. Reuse the same
   artifact and commit. Verify public installs and symbol downloads, clear the approval variables
   and restore versions-only permission. This workflow is limited to 0.1.0-alpha.3. Update its fixed
   version and repeat review before any subsequent release.
