# Explore a world in MoreTerra

[Back to MoreTerra](../README.md)

[Open a world](#open-a-world) | [Find places and save pins](#find-places-and-save-pins) | [Layers](#layers-and-appearance) | [Symbol legend](#symbol-legend) | [Export](export.md)

## Open a world

MoreTerra starts with **Worlds & recent files**, with recently opened files first. Search by name, folder or difficulty and press `Enter` to open the first match. Use the world name at the top of the library or map to switch files. If a file isn't listed, choose **Browse** or **Paste path** below the list. `Ctrl+O` jumps straight to the path field.

MoreTerra checks your Terraria Worlds folder, the configured world folder and Steam Cloud worlds already synced to this PC. **Steam discovery is local only.** MoreTerra doesn't sign in to Steam, download saves or sync changes.

Local saves are usually in `Documents\My Games\Terraria\Worlds`. Steam's locally synced copies are under `Steam\userdata\<account>\105600\remote\worlds`. The picker shows each file's full path.

Check the source, path, last opened and modified times to tell same-name saves apart. Readable worlds also show size, difficulty, world evil and progression. You can open `.wld.bak` and numbered backups such as `.wld.bak2` directly without restoring them. The picker remembers ten recent files and keeps starred favorites. It skips missing files.

Choose **Refresh** or press `F5` after playing. MoreTerra keeps the view, layers, filters and pins for the same world. If the file can't be read, the previous map stays open.

## Inspect a world

The library previews the map at 400% near spawn. If spawn is missing or outside the saved area, the preview starts near the center of the surface instead. Copy the seed or open **Progression** for bosses, rescued NPCs, modifiers and ores. Older saves may omit the seed, dates or some flags. The file version doesn't always identify an exact Terraria patch.

**Chests** includes dressers, even empty ones. Search by item, name, type, marker code or location. Expand a row for contents, use its pin to locate it or export the matching list as CSV, XML or text.

Click **Explore map** or choose a depth band. **Surface** includes room above the treetops. The bracket on the depth scale shows the visible range. Drag past any map edge or scroll to zoom below 100%. Press `Home` to fit the whole map or click the zoom percentage to fill the pane at 100% without stretching. Press `[` and `]` to cycle visible markers and `Enter` to expand or collapse details. Nearby markers share space when zoomed out. Zoom in to separate them.

## Find places and save pins

Press `/` to search the map for names, NPCs, markers, codes, chest items, signs or pins. Try `Life Crystal`, `AMY` or `Gold Ore`. Use `Enter` and `Shift+Enter` or the arrows beside the match count to move between results. Hidden matches appear temporarily. Map search doesn't change layers or export selections.

Use the separate **Chests** filter to narrow the map and exported chest list. Try `dresser` to find all styles, `DOB` for Obsidian or `DPD` for Pink Dungeon. If the selected type disappears after a refresh, it stays selected with zero matches until it returns or you change the filter.

Enter a tile pair like `200,300` (X,Y from the world's top left) or `120 E 40 below` (feet east or west of center, above or below the surface). Two feet equal one tile. MoreTerra rounds to the nearest tile. Trimmed maps use original world coordinates and reject locations outside the saved area.

Right-click a tile to copy its coordinates or add a named pin. With the map focused, press `Shift+F10` or click the pin tool for the center tile. Open **Pins** to find, rename or remove your pins. Pins shared in an Enhanced PNG appear separately under **Shared with me**. You can search for them and jump to them, but you can't edit them.

**Layers > Map references > Pins** controls both personal and received pins. [Exporting visible markers](export.md#choose-a-format) shares visible pins, including pins you saved before 3.1. Hide Pins first to leave them out. Pins never go into your world save or chest lists.

If you open the same map in two windows, press `F5` to see pins saved in the other window. If someone changed a pin while you were editing it, cancel to review the updated list or choose **Save as new pin** to keep both names.

## Layers and appearance

Expand **Map references** (Spawn and Pins), **Containers**, **Objects**, **NPCs & pets** or **Resources** (ores and gems) to change one marker type. The switch beside each category controls the whole group. Only types present on the map appear.

**Layer presets** change several settings at once. Explorer shows chests, people, objects and gems. Treasure hunt shows chests, gems and ores with larger icons and darker terrain. Clean terrain hides markers and removes dimming. Everything enables every layer. Adjust individual markers, dimming or icon size in **Layers**.

For world saves, **Layers > Appearance > Terrain colors** offers World colors (Terraria), Warm parchment, High contrast and Grayscale. These affect terrain in the preview and all map exports, leaving marker colors intact. MoreTerra Enhanced PNGs keep the saved terrain colors. Classic and command-line rendering still use their configured palette.

**Marker labels** are off by default. Turn them on under **Layers > Appearance** to match icons on the map to three-letter codes in the layer list. For gems, look for `AMY` (Amethyst), `AMB` (Amber), `DIA` (Diamond), `EMR` (Emerald), `RUB` (Ruby), `SAP` (Sapphire) and `TOP` (Topaz). The [symbol legend](#symbol-legend) lists every code.

`AMY ×2` marks two nearby Amethyst locations, not the number of tiles or items. MoreTerra leaves out labels that won't fit without covering icons or other labels. Zoom in or hide other layers to make room.

![Grayscale caverns with colored gem markers, an AMY ×2 cluster and all seven gem codes in Layers](grayscale.png)

To use custom icons, open `%APPDATA%\MoreTerra\Resources` and replace the graphics with the PNG files of your choice.

## Saved preferences and Classic tools

MoreTerra remembers the theme and favorites. It also saves layers, appearance, pins and the Explore view locally per file across restarts. A different world at the same path starts separately. Moving a file, opening a backup or replacing a MoreTerra Enhanced PNG with different content gives it a separate set of preferences. Search and chest filters last for the session; reopening a MoreTerra Enhanced PNG starts with its embedded chest selection.

**Settings > Classic tools** opens the previous interface for named configurations, custom markers, advanced rendering options and the original World Information property grid. Its **Load Information** command reads a save without rendering.

## Symbol legend

![MoreTerra icons and three-letter codes for chests, dressers, ores, gems, objects, people and pets](symbol-legend.png)
