# Make a release

[Back to MoreTerra](../README.md)

Releases are built by the **MoreTerra: Build and release** GitHub Actions workflow ([.github/workflows/release.yml](../.github/workflows/release.yml)). It only runs when started by hand. GitHub shows its **Run workflow** button once the workflow file is on the default branch (`master`).

1. Before a new release, raise `<Version>` in `WorldView\MoreTerra.csproj` (a plain `X.Y.Z`, like `3.0.0`) and add a matching heading to `WorldView\Text Files\Changelog.txt`. The release tag is `v` plus that version.
2. Go to **Actions > MoreTerra: Build and release > Run workflow**, pick the branch and a mode:
   - **Build only** (default): builds the selected branch for Windows x64 and attaches `MoreTerra_Binaries.zip` and `SHA256SUMS` to the run as a downloadable artifact. No tag and no release.
   - **Prepare draft release**: only from `master`. After the build is verified, it creates the annotated tag `vX.Y.Z` on the built commit (tags are visible right away) and an **unpublished draft** release `MoreTerra vX.Y.Z` with generated notes, the .NET 11 Desktop Runtime requirement and the same two files.
3. Open the draft under **Releases**, check the notes and downloads, then select **Publish release**. Nothing is ever published automatically.

The ZIP is framework-dependent and needs the .NET 11 Desktop Runtime. To check a download, compare `Get-FileHash MoreTerra_Binaries.zip` (PowerShell) or `sha256sum -c SHA256SUMS` with the hash in `SHA256SUMS`.

After creating a draft, the workflow checks up to five times for it to appear in GitHub's release list (waits of 1, 2, 3 and 4 seconds). It retries only an empty result for that tag, never the creation request. A conflict, a different draft URL or an API error stops the run immediately.

**If a draft run fails or a version already exists:** the workflow never moves a tag, replaces an uploaded file or changes a published release, and it leaves anything it created in place. After fixing the cause, use **Re-run failed jobs** on the same run: it reuses that run's verified build, keeps an annotated tag that already points to the same commit and only uploads files that are missing. It stops if the tag points to a different commit or is a lightweight (not annotated) tag, the release is already published, the draft has a file with different bytes or an unexpected file, or GitHub returns an error. To start over, delete the draft (and, if needed, the unpublished tag) by hand, or raise the version.

Before each upload the workflow compares the files already on the draft with the build, then re-reads the tag and the draft as the last steps before the upload: still a draft, same annotated tag on the same commit, same files attached. GitHub can't make that check and the upload one step, so if someone publishes, retags or edits the draft in the few seconds between those last reads and the upload, one file can still be attached; the final check then fails the run so you can review it.

To build and check the package locally: `pwsh tools\release\package.ps1 -OutputDirectory out\release`. The output folder must be new or empty, and the script never deletes anything in it, so for another run pick a new folder or empty the old one yourself (without `-OutputDirectory`, each run uses a new temp folder). `pwsh tools\release\Test-Release.ps1` runs offline checks of the draft logic against a simulated GitHub; add `-Build` to also build and check a real package.
