using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using MoreTerra.Structures;
using MoreTerra.Utilities;
using MapData = MoreTerra.Utilities.InteractiveMap.Map;

namespace MoreTerra;

// All views and exports use the same snapshot, even if Terraria saves again.
internal sealed record MapDocument(string FilePath, MapData Map, WorldHeader? Header, IReadOnlyList<Chest> Chests)
{
    private byte[] OriginalTerrain { get; } = Map.terrain;

    internal MapDocument WithTerrain(int tint)
    {
        if (Header == null) throw new InvalidOperationException("Saved terrain colors are fixed.");
        var original = Map with { terrain = OriginalTerrain };
        if (tint == 0) return this with { Map = original };

        // Apply once to unmarked Terraria pixels, never to the previously selected treatment.
        ColorMatrix matrix = tint switch
        {
            1 => new([ // Warm parchment: 36% saturation, 42% sepia.
                [0.424638f, 0.200711f, 0.173839f, 0, 0],
                [0.641332f, 0.809138f, 0.526233f, 0, 0],
                [0.081450f, 0.075410f, 0.273468f, 0, 0],
                [0, 0, 0, 1, 0], [0, 0, 0, 0, 1]]),
            2 => new([ // High contrast: 128% contrast, 120% saturation.
                [1.481472f, -0.054528f, -0.054528f, 0, 0],
                [-0.183040f, 1.352960f, -0.183040f, 0, 0],
                [-0.018432f, -0.018432f, 1.517568f, 0, 0],
                [0, 0, 0, 1, 0], [-0.14f, -0.14f, -0.14f, 0, 1]]),
            3 => new([
                [0.2126f, 0.2126f, 0.2126f, 0, 0],
                [0.7152f, 0.7152f, 0.7152f, 0, 0],
                [0.0722f, 0.0722f, 0.0722f, 0, 0],
                [0, 0, 0, 1, 0], [0, 0, 0, 0, 1]]),
            _ => throw new InvalidDataException("Unknown terrain colors.")
        };

        using var stream = new MemoryStream(OriginalTerrain, writable: false);
        using var source = new Bitmap(stream);
        using var result = new Bitmap(source.Width, source.Height, PixelFormat.Format24bppRgb);
        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(matrix);
        using (var graphics = Graphics.FromImage(result))
            graphics.DrawImage(source, new Rectangle(Point.Empty, source.Size), 0, 0,
                source.Width, source.Height, GraphicsUnit.Pixel, attributes);
        return this with { Map = Map with { terrain = InteractiveMap.Png(result) } };
    }

    internal static MapDocument Open(string path)
    {
        if (Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase))
        {
            var saved = EnhancedPng.Load(path);
            return new(path, saved, null, ReadInventory(saved));
        }

        var modified = File.GetLastWriteTimeUtc(path);
        var mapper = new WorldMapper();
        ResourceManager.Instance.Custom = SettingsManager.Instance.CustomMarkers;
        mapper.Initialize();
        mapper.OpenWorld();
        try
        {
            mapper.ProcessWorld(path, null);
            if (mapper.World.Footer?.Active != true || modified != File.GetLastWriteTimeUtc(path))
                throw new InvalidDataException("Incomplete or changing save. Wait for Terraria to finish saving and reopen it.");
            var map = mapper.CreateMapSnapshot();
            // Match InteractiveMap.Create's layer order while retaining the original item slot IDs.
            var bounds = InteractiveMap.Bounds(map.width, map.height, map.crop);
            var chests = mapper.Chests.Where(c => bounds.Contains(c.Coordinates)).OrderBy(c => c.Marker).ToArray();
            return new(path, map, mapper.World.Header, chests);
        }
        finally
        {
            mapper.Cleanup();
        }
    }

    private static List<Chest> ReadInventory(MapData map)
    {
        var chests = new List<Chest>();
        foreach (var layer in map.layers.Where(l => l.group == "Containers"))
        {
            var marker = Global.Instance.Info.GetMarkerByName(layer.name);
            if (!Enum.TryParse(marker?.markerImage, out ChestType type)) type = ChestType.Unknown;
            foreach (var m in layer.markers.Where(m => m.items != null))
                chests.Add(new Chest(chests.Count, new Point(m.x, m.y))
                {
                    Name = m.label,
                    Type = type,
                    Items = m.items.Select((item, index) => new Item(item.name, item.count, 0) { Id = index }).ToList()
                });
        }
        return chests;
    }

    internal object Summary()
    {
        if (Header is not WorldHeader header) return null;
        var progress = header.Progress;
        return new
        {
            header.Seed, header.RockLayer, header.ReleaseNumber, header.TerrariaSeries,
            Created = header.Created?.ToLocalTime().ToString("g"),
            LastPlayed = header.LastPlayed?.ToLocalTime().ToString("g"),
            progress.Incomplete, progress.Modifiers, progress.Bosses, progress.Rescued, progress.Pets, progress.TownSlimes,
            Basic = progress.BasicOres?.Select(FormWorldView.OreName),
            Hard = header.OreTiers?.Select(FormWorldView.OreName)
        };
    }

    internal string SuggestedBase(string folder)
    {
        if (!Path.IsPathFullyQualified(folder ?? "") || !Directory.Exists(folder))
            folder = Path.GetDirectoryName(FilePath);
        var name = Path.GetFileNameWithoutExtension(FilePath);
        if (Header == null && name.EndsWith(".enhanced", StringComparison.OrdinalIgnoreCase))
            name = name[..^".enhanced".Length];
        return Path.Combine(folder, string.IsNullOrWhiteSpace(name) ? "Map" : name);
    }

    internal string Destination(string destination, int format)
    {
        string suffix = format switch
        {
            0 => ".png",
            1 => ".enhanced.png",
            2 => ".html",
            _ => throw new InvalidDataException("Unknown map format.")
        };
        if (string.IsNullOrWhiteSpace(destination) || !Path.IsPathFullyQualified(destination) ||
            destination.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || destination.AsSpan(2).Contains(':') ||
            destination.StartsWith(@"\\.\", StringComparison.Ordinal) || destination.StartsWith(@"\\?\", StringComparison.Ordinal))
            throw new IOException("Enter a full path including a file name, or choose Browse.");

        string name = Path.GetFileName(destination);
        if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            name != name.Trim() || name.EndsWith('.') || string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(name)))
            throw new IOException("Enter a valid file name after the folder path.");
        if (!Path.HasExtension(name)) destination += suffix;
        string path = Path.GetFullPath(destination);
        if (string.Equals(path, FilePath, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose a different path. The source file cannot be replaced.");
        string extension = format == 2 ? ".html" : ".png";
        if (!path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            throw new IOException($"Choose a file name ending in {extension} for this format.");
        if (!Directory.Exists(Path.GetDirectoryName(path)) || Directory.Exists(path))
            throw new IOException("Choose an existing output folder and include the file name.");
        return path;
    }

    internal void Export(string destination, bool overwrite, MapOutput.Options options)
    {
        // Deny replacement through a directory alias as well as the original path.
        using var source = overwrite && Header == null && File.Exists(FilePath)
            ? File.OpenHandle(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
            : null;
        Save(destination, overwrite, temp => MapOutput.Write(temp, Map, Header == null, options));
    }

    internal static void Save(string destination, bool overwrite, Action<string> write)
    {
        // Never truncate a previous export on cancellation, failed encoding or a full disk.
        string temporary = Path.Combine(Path.GetDirectoryName(destination), Path.GetRandomFileName());
        try
        {
            write(temporary);
            File.Move(temporary, destination, overwrite);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    internal void ExportList(string path, string format, int[] inventories)
    {
        if (inventories == null || inventories.Any(i => i < 0 || i >= Chests.Count))
            throw new InvalidDataException("Invalid chest list selection.");
        var matches = inventories.Select(i => Chests[i]).ToList();
        ChestExport.WriteFile(path, format, Map.name, matches);
    }
}
