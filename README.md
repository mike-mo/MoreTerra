# MoreTerra

## What is this?
This program will allow you to create a full view of your Terraria world. It's possible to highlight elements like Chests, Shadow Orbs, Heart Stones, as well as ores like Gold, Diamond, and many more.
It supports command line arguments, for servers to periodically generate a new map without any user intervention.

It's updated for Terraria 1.4: it reads current 1.4.x worlds (tested with 1.4.5) as well as 1.3 worlds, and it has markers for the 1.4 chests, town NPCs and town pets. It now runs on .NET 11 (see Requirements).

## Requirements
MoreTerra needs the **.NET 11 Desktop Runtime** (Windows x64). If it's missing, Windows shows a prompt with a download link when you start MoreTerra. You can also install it ahead of time:

```
winget install Microsoft.DotNet.DesktopRuntime.11
```

Or download it from https://dotnet.microsoft.com/download/dotnet/11.0 (pick ".NET Desktop Runtime").

## Building
Install the .NET 11 SDK (`winget install Microsoft.DotNet.SDK.11`), then:

```
dotnet build WorldView\MoreTerra.sln -c Release
```

## Local tests
On Windows x64 with the .NET 11 SDK, run from the repository root:

```powershell
dotnet restore WorldView\MoreTerra.sln
dotnet test WorldView\MoreTerra.sln -c Debug --no-restore
dotnet test WorldView\MoreTerra.sln -c Release --no-restore
```

Restore needs NuGet packages once. The tests themselves run offline, without Terraria, personal saves or GitHub Actions. They generate small `.wld` files, use temporary settings and exercise the real reader, PNG renderer, executable and batch file. They check marker pixels for gems, caches, Enchanted Swords and chest styles, including frames that should not produce markers. They also cover cropping, CSV and XML chest exports, settings recovery, quoted arguments and failure exit codes.

The WinForms tests run real controls and background workers on a dedicated STA thread without showing desktop windows. They select and load worlds, edit chest filters, switch and delete presets, toggle a marker, render cropped PNGs and retry after a bad save. They don't drive native file pickers, display error dialogs or launch an image viewer. See the [PC compatibility matrix](docs/compatibility.md) for the separate historical-world checks and their limits.

## Changing the markers
The map markers are 16x16 pixel art in [tools/markers/markers.png](tools/markers/markers.png), one marker per 16x16 cell. [markers.json](tools/markers/markers.json) maps each cell to a file in `WorldView\Resources`. Edit the sheet in any pixel editor (hard pixels, no antialiasing), then run `python tools\markers\slice_markers.py` (needs Pillow) and rebuild. `python tools\markers\make_legend.py` refreshes the symbol legend below.

## Making a release (maintainers)
Releases are built by the **MoreTerra: Build and release** GitHub Actions workflow ([.github/workflows/release.yml](.github/workflows/release.yml)). It only runs when started by hand. GitHub shows its **Run workflow** button once the workflow file is on the default branch (`master`).

1. Before a new release, raise `<Version>` in `WorldView\MoreTerra.csproj` (a plain `X.Y.Z`, like `2.0.0`) and add a matching heading to `WorldView\Text Files\Changelog.txt`. The release tag is `v` plus that version.
2. Go to **Actions > MoreTerra: Build and release > Run workflow**, pick the branch and a mode:
   - **Build only** (default): builds the selected branch for Windows x64 and attaches `MoreTerra_Binaries.zip` and `SHA256SUMS` to the run as a downloadable artifact. No tag and no release.
   - **Prepare draft release**: only from `master`. After the build is verified, it creates the annotated tag `vX.Y.Z` on the built commit (tags are visible right away) and an **unpublished draft** release `MoreTerra vX.Y.Z` with generated notes, the .NET 11 Desktop Runtime requirement and the same two files.
3. Open the draft under **Releases**, check the notes and downloads, then select **Publish release**. Nothing is ever published automatically.

The ZIP is framework-dependent and needs the .NET 11 Desktop Runtime. To check a download, compare `Get-FileHash MoreTerra_Binaries.zip` (PowerShell) or `sha256sum -c SHA256SUMS` with the hash in `SHA256SUMS`.

After creating a draft, the workflow checks up to five times for it to appear in GitHub's release list (waits of 1, 2, 3 and 4 seconds). It retries only an empty result for that tag, never the creation request. A conflict, a different draft URL or an API error stops the run immediately.

**If a draft run fails or a version already exists:** the workflow never moves a tag, replaces an uploaded file or changes a published release, and it leaves anything it created in place. After fixing the cause, use **Re-run failed jobs** on the same run: it reuses that run's verified build, keeps an annotated tag that already points to the same commit and only uploads files that are missing. It stops if the tag points to a different commit or is a lightweight (not annotated) tag, the release is already published, the draft has a file with different bytes or an unexpected file, or GitHub returns an error. To start over, delete the draft (and, if needed, the unpublished tag) by hand, or raise the version.

Before each upload the workflow compares the files already on the draft with the build, then re-reads the tag and the draft as the last steps before the upload: still a draft, same annotated tag on the same commit, same files attached. GitHub can't make that check and the upload one step, so if someone publishes, retags or edits the draft in the few seconds between those last reads and the upload, one file can still be attached; the final check then fails the run so you can review it.

To build and check the package locally: `pwsh tools\release\package.ps1 -OutputDirectory out\release`. The output folder must be new or empty, and the script never deletes anything in it, so for another run pick a new folder or empty the old one yourself (without `-OutputDirectory`, each run uses a new temp folder). `pwsh tools\release\Test-Release.ps1` runs offline checks of the draft logic against a simulated GitHub; add `-Build` to also build and check a real package.

## Example Map
![Sample Map](http://i.imgur.com/YH6m2.jpg)
(_click for larger version_)

## Symbol Legend
![Symbol Legend](docs/symbol-legend.png)

## FAQ

### Where are my world files?
* In your **%USERPROFILE%\My Documents\My Games\Terraria\Worlds** folder.

### How can I change the marker icons?
* Navigate to: **%APPDATA%\MoreTerra\Resources** and replace the graphics with the PNG files of your choice.

### How do I use MoreTerra in the command line with my server?
* Just navigate to the folder where you extracted the ZIP, and you should see the .exe file and a .bat file. There, enter **MoreTerraNoGui.bat --help** for more instructions.
  * When passing a path to the program, remember to put quotation marks around paths that have a space in them!
* Example: `MoreTerraNoGui.bat --world "C:\Worlds\My World.wld" --output "C:\Maps\My Map.png" --config "Server map"`. The preset is optional. If supplied, its name must match an existing preset exactly. Help and successful renders return zero. Invalid arguments, missing files or presets, initialization failures and failed renders return nonzero.
* To isolate a run, set `MORETERRA_DATA_DIRECTORY` to a separate writable folder for settings, logs and marker resources. This skips migration of old profile folders and starts with blank world and output directory preferences.
