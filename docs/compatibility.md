# MoreTerra PC world checks

[Back to MoreTerra](../README.md)

## Manual dresser check (3.0.0)

During the 3.0 work, we opened one 8400 x 2400 PC save (file version 329) read-only. An independent scan matched all 513 containers, including three dressers, and 3,207 occupied slots. This was a separate check, not a 3.1 test.

## Historical read and render checks

All 50 version-labelled desktop worlds below loaded and produced readable, uncropped 4200 x 1200 PNGs with all markers enabled. Each label has one sample. The columns list corresponding Terraria releases and **actual save versions** in the same order. The chest total is summed across each row.

| Terraria PC | File versions | Read + render | Chests |
|---|---|---:|---:|
| 1.3.0.1 through 1.3.0.8 | 146, 147, 149, 151, 153, 154, 155, 156 | 8/8 | 1,345 |
| 1.3.1, 1.3.1.1 | 168, 169 | 2/2 | 329 |
| 1.3.2, 1.3.2.1 | 172, 173 | 2/2 | 342 |
| 1.3.3 through 1.3.3.3 | 175, 176, 176, 177 | 4/4 | 660 |
| 1.3.4 through 1.3.4.4 | 184, 185, 186, 187, 188 | 5/5 | 819 |
| 1.3.5 through 1.3.5.3 | 191, 192, 193, 194 | 4/4 | 667 |
| 1.4.0.1 through 1.4.0.5 | 225, 226, 227, 228, 230 | 5/5 | 838 |
| 1.4.1 through 1.4.1.2 | 232, 233, 234 | 3/3 | 529 |
| 1.4.2 through 1.4.2.3 | 235, 236, 237, 238 | 4/4 | 695 |
| 1.4.3 through 1.4.3.6 | 242, 243, 244, 245, 246, 247, 248 | 7/7 | 1,240 |
| 1.4.4.1 through 1.4.4.4 | 270, 271, 272, 273 | 4/4 | 704 |
| 1.4.5.0, 1.4.5.5 | 315, 318 | 2/2 | 361 |

An additional `test-chest-145.wld.zip` sample (v318, 6400 x 1800) passed the same checks with 341 chests and 33,320 occupied slots. It is not counted in the table. A save version alone does not always identify an exact game patch.

The desktop reader and renderer used in 3.0.0 reproduced the 2.0.0 sample counts and PNG dimensions. For all 51 saves, the picker lookup and full read agreed on size, seed and difficulty. The reader reported no incomplete progression sections. This doesn't independently verify each progression flag.

## What was checked

These historical checks of external saves predate the updated item catalog and terrain colors. They don't establish pixel or item-name accuracy. Neither the [world in the screenshots](development.md#documentation-screenshots) nor the [Lantern Vale demo](development.md#lantern-vale) is part of this sample set.

The source was TEdit's [WorldFiles](https://github.com/TEdit/Terraria-Map-Editor/tree/6bb94b44d6073ea717e940ee5ac718daa57296e6/src/TEdit.Tests/WorldFiles) and [versions.json](https://github.com/TEdit/Terraria-Map-Editor/blob/6bb94b44d6073ea717e940ee5ac718daa57296e6/src/TEdit.Terraria/Data/versions.json). To repeat the sample selection, use Git LFS at that revision, select `v1.3.*.wld.zip` and `v1.4.*.wld.zip` plus the extra chest archive, verify each ZIP against its LFS SHA-256, and extract read-only copies outside the checkout. No third-party worlds are distributed or needed by the automated suite.

For this local check, a separate binary scan read the version, title, dimensions and spawn, walked the tile runs using the file's frame flags, and decoded the chest section through the start of the signs. We compared these values with `World.ReadAndProcessWorld`, checked the title with `GetWorldName` and the chest count with `GetChests`, then ran `WorldMapper` and reopened each PNG. Across the 50 labelled files:

* The embedded versions matched the source mapping. Chest coordinates, names and occupied slots (index, stack size and prefix) matched for 8,529 chests and 50,657 stacks after fixing a prefix assignment that overwrote the slot index. Item names were not independently verified for this corpus.
* The scan found 4,682 water-covered Life Crystal tiles. Each retained the water tile and the underlying marker type. These are individual tiles, not counts of complete crystals or visible markers.
* [1.4.0.5 compatibility (#20)](https://github.com/mike-mo/MoreTerra/issues/20): the v230 sample had 163 chests, 962 stacks and 76 water-covered Life Crystal tiles.

### Intermittent drawing and submerged hearts

For [#13](https://github.com/mike-mo/MoreTerra/issues/13), three all-marker renders each of 1.3.4.4 (v188) and 1.3.5 (v191) completed. With just the Heart marker enabled, the decoded PNG matched the expected opaque marker pixels at all 21 and 23 fully water-covered 2 x 2 Life Crystals respectively. Two markers on the v188 map partially overlapped other hearts; the pixel comparison accounted for drawing order. Other enabled marker types can also cover one another.

The original changing save was not available. This did not reproduce the intermittent draw error or establish its cause. The checks do not cover every tile, item name, NPC, GUI interaction, multiplayer save in progress, modded world, console or mobile format. No historical samples for unlisted patches, including later 1.4.5 releases, were present in this source.

## Generated regression cases

The [local tests](development.md#local-tests) write only the sections consumed by MoreTerra. They exercise selected layouts from v146 to v329, including seed and NPC encoding changes, v293/294 chest sizing, frame flags, short and byte runs, high tile and wall IDs, coatings, shimmer, and truncated input. They compare decoded terrain and marker pixels with markers disabled and enabled, including both crop modes, and check embedded art against the marker sheet. Synthetic versions test format branches, not compatibility with additional game releases.
