# MoreTerra

## What is this?
This program will allow you to create a full view of your Terraria world. It's possible to highlight elements like Chests, Shadow Orbs, Heart Stones, as well as ores like Gold, Diamond, and many more.
It supports command line arguments, for servers to periodically generate a new map without any user intervention.

It reads worlds from Terraria 1.3 and newer, including current 1.4.x worlds.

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

## Changing the markers
The map markers are 16x16 pixel art in [tools/markers/markers.png](tools/markers/markers.png), one marker per 16x16 cell. [markers.json](tools/markers/markers.json) maps each cell to a file in `WorldView\Resources`. Edit the sheet in any pixel editor (hard pixels, no antialiasing), then run `python tools\markers\slice_markers.py` (needs Pillow) and rebuild.

## Example Map
![Sample Map](http://i.imgur.com/YH6m2.jpg)
(_click for larger version_)

## Symbol Legend
![Symbol Legend](http://i.imgur.com/pWbYUgv.png)

## FAQ

### Where are my world files?
* In your **%USERPROFILE%\My Documents\My Games\Terraria\Worlds** folder.

### How can I change the marker icons?
* Navigate to: **%APPDATA%\MoreTerra\Resources** and replace the graphics with the PNG files of your choice.

### How do I use MoreTerra in the command line with my server?
* Just navigate to the folder where you extracted the ZIP, and you should see the .exe file and a .bat file. There, enter **MoreTerraNoGui.bat --help** for more instructions.
  * When passing a path to the program, remember to put quotation marks around paths that have a space in them!
