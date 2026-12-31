# Build and test MoreTerra

[Back to MoreTerra](../README.md)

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

Run the viewport and marker label tests separately with Node.js 20 or later: `node --test MoreTerra.Tests\Viewport.test.js`. No npm packages are needed.

Restore needs NuGet packages once. The tests themselves run offline, without Terraria, personal saves or GitHub Actions. They generate small `.wld` files, use temporary settings and exercise the real reader, PNG renderer, executable and batch file. They check marker pixels for gems, caches, Enchanted Swords and chest styles, including frames that should not produce markers. They also cover cropping, CSV and XML chest exports, settings recovery, quoted arguments and failure exit codes.

The WinForms tests run real controls and background workers on a dedicated STA thread without showing desktop windows. They switch between worlds and backups, check the summary, edit chest filters, switch and delete presets, toggle a marker, export PNG and HTML maps, reopen and edit a MoreTerra Enhanced PNG without the world and retry after read or write failures. They don't drive native file pickers, display error dialogs or launch an image viewer or browser.

## Changing the markers
The map markers are 16x16 pixel art in [tools/markers/markers.png](../tools/markers/markers.png), one marker per 16x16 cell. [markers.json](../tools/markers/markers.json) maps each cell to a file in `WorldView\Resources`. Edit the sheet in any pixel editor (hard pixels, no antialiasing), then run `python tools\markers\slice_markers.py` (needs Pillow) and rebuild. Give each new marker a unique three-letter code in [MarkerKeys.json](../WorldView/Desktop/MarkerKeys.json). Run `python tools\markers\make_legend.py` to refresh the [symbol legend](explore.md#symbol-legend).

Tile 88 has 65 dresser styles (0 through 64). Its 3 by 2 tile frame starts at `style * 54, 0`. Inventory coordinates refer to that top-left tile, not the center of the icon. Keep the Containers list in `Items.xml` in `ChestType` order for Classic. Dresser markers start at 216 to leave the existing chest and NPC IDs unchanged. Unknown styles use **Unknown Dresser** (`UDR`).

## Enhanced PNG compatibility

`mtTR` holds clean terrain. The first byte of `mtMP` selects the format of the following JSON. MoreTerra reads v1 (no credit strip), v2 (credit strip) and v3 (v2 plus a nonempty `pins` array). Write v3 only when shared pins survive the export. The 3.0.1 reader warns and skips pins but keeps compatible layers. The 3.0.0 reader accepts ordinary v2 exports but rejects unfamiliar fields, layers and v3.

For additive changes, keep the format version and the existing layer and marker structure. Give new marker types unique, stable layer names. Add only optional fields that older readers can safely drop. Keep existing names, groups, coordinates and defaults intact. A container still uses `Containers` and the existing inventory layout. Don't bake overlays into `mtTR`.

Validate all layers against the same limits, including unfamiliar kinds. Preserve their names, groups, icons, marker records and selections. Use a placeholder only for a new kind without artwork. Never replace invalid artwork. Markers without a local three-letter code still render and can be found by name. Show unfamiliar groups under Objects without renaming the stored group. A layer or group named `Pins` is independent of shared pins.

The optional top-level `minimumAppVersion` string names the earliest MoreTerra release that understands **all** embedded features, not the writer's version or the format byte. Use canonical `X.Y.Z` decimal components (0 to 65535, positive major, no leading zeros). Recompute it after cropping and filtering. Omit it for ordinary v2 files. Write `3.0.1` for v2 copies retaining new marker types and `3.1.0` for v3 copies, even with new marker types. Accept earlier v3 files without the hint.

Warn once on open if data has to be skipped. For unsupported fields, use a valid newer minimum if supplied, otherwise suggest the latest release. Omit skipped data and its requirement from copies. Test mixed and new-only maps, round trips and ordinary exports in the previous reader.

Use a new format version for incompatible changes, such as different coordinate units, required fields or terrain encoding. Reject unrecognized versions rather than guessing how to render them.

## Documentation screenshots

The README and Explore guide show a player's Terraria PC world under the name **The Evergreen Highlands**. The captures use a read-only copy named `Highlands.wld` and a separate MoreTerra profile. The export guide uses [Lantern Vale](#lantern-vale), including an Interactive HTML export opened offline.

When updating screenshots, keep personal paths, seeds, pins, chest names and sign text out of view. Commit only flat screenshots. Keep the save, profile and map exports out of the repository.

## Lantern Vale

To try MoreTerra without a personal save, generate the Lantern Vale demo. The [generator](../tools/make_demo.py) draws the terrain and writes six sections in the same format as our [reader fixtures](../MoreTerra.Tests/WorldFixture.cs). It doesn't read an existing save. The result is for MoreTerra only, not a playable Terraria world or a compatibility sample.

With Python and Pillow installed, create a new file outside your Terraria saves:

```powershell
python tools\make_demo.py "$env:TEMP\Lantern Vale.wld"
```

Open it with **Browse**, choose **Explore map** and use the **Explorer** preset with **Marker labels** on. Search for `Hermes Boots` to find the Lower gallery chest.

## Updating the compatibility catalog

The app, tests and packager use the checked-in [Items.xml](../WorldView/Resources/Items.xml). Only maintainers refreshing its generated sections need a local Windows installation of Terraria. From PowerShell 7.4 or later, pass the path to your copy:

```powershell
.\tools\Update-Catalog.ps1 -TerrariaExe 'C:\Program Files (x86)\Steam\steamapps\common\Terraria\Terraria.exe'
```

The [generator](../tools/Update-Catalog.ps1) reads public numeric IDs and checks English item names for chest search. It doesn't launch the game. The current catalog uses the PC 1.4.6.2 ID ranges. MoreTerra supplies its own material colors, marker assignments and chest filter choices. Edit those in the generator, not the generated sections. Leave the earlier MoreTerra entries in place for legacy IDs. Review the diff and run both test configurations after regenerating.

For packaging and versioning, see [Make a release](release.md).
