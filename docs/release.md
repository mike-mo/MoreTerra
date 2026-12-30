# Make a release

[Back to MoreTerra](../README.md)

## Build and tag

Set `<Version>` in `WorldView\MoreTerra.csproj` to a new `X.Y.Z` and add `Release X.Y.Z` to `WorldView\Text Files\Changelog.txt`.

Run [MoreTerra: Build and release](../.github/workflows/release.yml) manually:

- **Build only** (default) packages the selected branch for Windows x64 as `MoreTerra_Binaries.zip` and `SHA256SUMS`. It creates no tag or release.
- **Prepare draft release** (`master` only) runs the [Debug and Release .NET tests and Node viewport tests](development.md#local-tests) and [PowerShell release checks](#local-release-scripts) before packaging. It creates the annotated tag `vX.Y.Z` on the built commit. The tag is public before the workflow uploads both files to the draft. Don't edit the draft, move the tag or publish during upload.

## Before publishing

1. Check that the tag points to the reviewed `master` commit and matches the app, changelog and draft versions.
2. Match the draft ZIP's SHA-256 against `SHA256SUMS` from the workflow artifact. Run the freshly extracted copy with the .NET 11 Desktop Runtime. Open a test world, search for an item and try each affected export format.
3. If the Enhanced PNG format changed, reopen an Enhanced PNG from the previous release. Document any limits on which versions can reopen new files.

Publish the draft manually after these checks pass.

## After publishing

Verify the [latest release](https://github.com/mike-mo/MoreTerra/releases/latest) points to the intended version and the public ZIP matches the reviewed artifact.

**Never reuse a published version, even after withdrawal.** Leave its tag and binaries unchanged. Ship fixes under a new version. For a withdrawal, identify the affected build, who needs to update and whether their files will still open.

## Draft recovery

If the draft job fails, fix the cause and use **Re-run failed jobs** on the same run. It reuses the verified artifact and uploads only missing files. It stops if the tag is lightweight or points to another commit, the release is already public, or the draft files differ from the build.

To start over, bump the version. If the version was never published, you can instead delete the draft and, if necessary, its tag.

## Local release scripts

Both scripts require PowerShell 7.4 or later.

- `pwsh tools\release\Test-Release.ps1` checks draft handling offline. Add `-Build` to build and verify a real package.
- `pwsh tools\release\package.ps1 -OutputDirectory out\release` requires a new or empty output folder. Omit `-OutputDirectory` for a fresh temporary folder.
