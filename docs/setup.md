# Run MoreTerra on Windows

[Back to MoreTerra](../README.md)

## Install the desktop app

Under **Assets** on the [latest release](https://github.com/mike-mo/MoreTerra/releases/latest), download `MoreTerra_Binaries.zip`. Right-click the ZIP, choose **Extract All** and open `MoreTerra.exe` in the extracted folder.

To build the app yourself, see the [build instructions](development.md#building).

## Windows requirements

MoreTerra needs the [.NET 11 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/11.0) for Windows x64. If it's missing, Windows prompts you to download it. To install it ahead of time:

```powershell
winget install Microsoft.DotNet.DesktopRuntime.11
```

The map interface uses the Microsoft Edge WebView2 Runtime, included on most Windows PCs. It works offline. If WebView2 is missing, MoreTerra opens Classic instead. Command-line rendering doesn't need WebView2.

[Open your first world](explore.md#open-a-world) or [check PC save compatibility](compatibility.md).

The optional coffee link appears in the desktop app and Classic starting the third time you launch MoreTerra. The counter stays in your local profile and stops at three. Opening Classic, switching worlds and running command-line exports don't count as launches.

## Render a PNG from the command line

If you play on a shared server, you can update a map for friends after each session without opening MoreTerra. Save your preferred settings once, then rerun the same command whenever the world changes.

1. In MoreTerra, open **Settings > Classic tools...**.
2. In the **Settings** box, click **Add New...**, enter `Server map` and click **Ok**. This copies the current settings.
3. Select `Server map` from the **Settings** list before making changes. For example, uncheck **Draw Wires** on the **Draw World** tab.
4. Close Classic, then exit MoreTerra to save the preset.

Open PowerShell in the extracted folder. Replace the paths below with your world file and the PNG you want to create. Keep the quotes around names with spaces.

```powershell
.\MoreTerraNoGui.bat --help
.\MoreTerraNoGui.bat --world "C:\Worlds\My World.wld" --output "C:\Maps\My Map.png" --config "Server map"
```

`--config` takes the exact [Classic preset](explore.md#saved-preferences-and-classic-tools) name, including capitalization. Omit `--config "Server map"` to use the last selected preset.

The PNG includes the world name and a MoreTerra credit below the map. If a script reads tile colors, use the [map dimensions](export.md#destination-and-border) rather than the full image height.

For scheduled renders, check the exit code. Help and successful renders return zero. Invalid arguments, missing files or presets, initialization failures and failed renders return nonzero.

To isolate a run, set `MORETERRA_DATA_DIRECTORY` to a separate writable folder for settings, logs and marker resources. This skips migration of old profile folders and automatic Documents and Steam discovery. A new isolated profile starts with blank world and output directory preferences.
