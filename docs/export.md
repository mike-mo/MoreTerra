# Export and share a map

[Back to MoreTerra](../README.md)

[Compare formats](#choose-a-format) | [Reopen a PNG](#editing-a-moreterra-enhanced-png) | [Use the offline viewer](#exploring-an-offline-map)

## Choose a format

Choose **Export map** from the library or map. Exports cover the whole saved area by default. In Explore, choose **Standard PNG > Current view** to save the visible framing at display resolution, including zoom, terrain, selected layers and marker labels. The image omits controls, private pins and previews of hidden results. This works from a world or a MoreTerra Enhanced PNG.

| Format | What viewers see | What the file stores |
| --- | --- | --- |
| **Standard PNG** | Terrain and selected markers in any image viewer. | Rendered pixels only. No editable layers, chest inventories or sign text. |
| **MoreTerra Enhanced PNG** | The same marked image. Reopen in MoreTerra for full marker and chest filtering. | The marked image, clean terrain, icons, marker locations and selections, including hidden layers, chest contents and sign text. |
| **Interactive HTML** | An offline map with category switches and item search limited to the exported selection. | The viewer, clean terrain, icons, marker locations and selections, including hidden layers, chest contents and sign text. |

**Sharing a map?** Check the world name first. Every PNG includes it below the map with MoreTerra and `github.com/mike-mo/MoreTerra`. Renaming the output file won't change the name in the image. Choose **Standard PNG** to share only the image. Anyone with a MoreTerra Enhanced PNG or Interactive HTML file can read all chest and dresser contents and sign text in the exported area, even if you hide layers or filter out containers. None of the formats includes the world save.

**Labels at export:** Both PNG formats draw labels into the image when enabled. Placement uses the exported dimensions, so fewer labels may fit than in a zoomed view. Reopen a MoreTerra Enhanced PNG to turn labels on or off. If you export HTML with labels on, the viewer also has a **Marker labels** switch.

<img src="export.png" width="440" alt="Export map with MoreTerra Enhanced PNG selected and a warning about hidden chest contents and sign text">

## Destination and border

**Save as** shows the full destination, including the file name. Edit it or choose **Browse** to use the Windows Save As dialog. Switching formats suggests `.png`, `.enhanced.png` or `.html` and remembers paths you edited for each format. MoreTerra asks before replacing an existing export and won't replace the open source. MoreTerra starts with Standard PNG and remembers the last successful map export format across files and restarts. **Create interactive HTML** always opens with HTML selected. The command line defaults to Standard PNG.

**Trim world border** defaults to the full world. To match the hidden edges of Terraria's old lighting, remove 24 tiles from the top and left and 25 from the bottom and right. New lighting removes 41 and 42 respectively. The dialog shows the map dimensions. PNGs add 34 pixels below the map, or more for narrow views. This also applies to Classic tools, command-line renders and the offline viewer. Tile coordinates stay the same.

## Editing a MoreTerra Enhanced PNG
Select **MoreTerra Enhanced PNG** and click **Export PNG**. Reopen the file in MoreTerra without the `.wld`. Edit the layers, labels, dimming, icon size or chest selection and save a copy, or choose **Create interactive HTML** directly.

The saved terrain colors and border are fixed. MoreTerra opens older Enhanced PNGs with or without the credit strip and adds just one strip when you export again. Seed and progression require a world save. Chest lists show stored items in order, not the original empty inventory slots. Trimmed images may retain positions for markers drawn at the border, but not inventories or sign text from outside the crop.

MoreTerra and Classic keep new marker types that use the existing layer format. Look for them by name, even when there's no three-letter code. A gold diamond stands in for a missing icon. **Enhanced PNG copies with new marker types require MoreTerra 3.0.1 or later.** Other Enhanced PNG exports still open in 3.0.0.

If the map includes data this version can't show, a warning names the update you need when known. For example, shared pins require MoreTerra 3.1.0 or later. The editor uses the clean terrain, so skipped data won't appear in the editor or in copies. Keep the original file to see it after updating. An incompatible format still requires an update.

If an older map shows a dresser as **Unknown Chest**, reopen the original `.wld` and export it again. Older images don't contain the tile frames needed to identify the style.

Keep the original file. Image editors and sharing sites may strip the extra data when they re-encode a PNG. MoreTerra can't recover layers from a standard or stripped PNG. MoreTerra Enhanced PNG supports custom icons up to 256 by 256 pixels and up to 16 MiB of marker data.

## Exploring an offline map
Open the saved `.html` file directly in a browser with JavaScript enabled. No web server or internet connection is needed. The viewer displays only its embedded map and doesn't load other files. **Download MoreTerra** and **Buy me a coffee** open external sites only when clicked. For individual markers and advanced chest filters, open the `.wld` or a MoreTerra Enhanced PNG in the desktop app. The app doesn't import HTML.

* **Search chests and dressers** by item name within the visible selection. You can also find dressers by name, style or marker code, and new markers without codes by name or label. Use the previous and next buttons, or press `Enter` and `Shift+Enter` in the search box, to visit matches.
* **Layers** toggles whole categories. **Show all** restores only the markers and chests selected at export. This limits the controls, not the data in the file. **Dim terrain** darkens the world without dimming the markers. Choose **Small**, **Medium** or **Large** icons. Icons grow as you zoom in and stay at least as large as the fixed-size objects they mark. Ore clusters use compact icons.
* Click or tap a marker for its coordinates, chest inventory or sign text. Press `Esc` to close the panel or details, then again to clear a search.
* **Move and zoom** by dragging, scrolling, double-clicking, pinching or using the `+` and `-` buttons. With the map focused, use the arrow keys to pan and `+` or `-` to zoom. The scale shows Terraria feet. Move the pointer over the map to see tile coordinates and distances from the world center and surface.
* **Center on spawn** jumps to the starting point, even if its marker is hidden. It's disabled if the crop excludes spawn. **Fit world** (`Home`) returns to the full exported area. The fullscreen button appears in browsers that support it.
* **Save PNG** downloads a standard image with your current layers, labels, filters, dimming and icon size. **Full map** saves the entire exported area at one pixel per tile, respecting the original crop. **Current view** saves the map at your current zoom and position. Neither includes controls, hidden layers or editable map data.

![Offline HTML viewer with Layers open and labeled chests along the winding passage below the Dungeon entrance](viewer.png)

Both screenshots use the same [Terraria world shown in the README](../README.md). The world and file names are aliases.
