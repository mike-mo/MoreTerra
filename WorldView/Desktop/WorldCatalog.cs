using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using MoreTerra.Structures;
using MoreTerra.Utilities;

namespace MoreTerra;

internal sealed class WorldCatalog
{
    internal sealed record Entry(string Path, string Name, string Source, bool Backup, string Modified,
        string Opened, int Width, int Height, string Difficulty, string Evil, string Stage, bool Favorite);

    private readonly SettingsManager settings = SettingsManager.Instance;

    internal bool Dark
    {
        get => settings.DarkTheme;
        set
        {
            settings.DarkTheme = value;
            settings.SaveSettings();
        }
    }

    internal static string ValidatePath(string path)
    {
        path = path?.Trim();
        if (path is { Length: >= 2 } && path[0] == '"' && path[^1] == '"')
            path = path[1..^1];
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path) ||
            path.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || path.AsSpan(2).Contains(':') ||
            path.StartsWith(@"\\.\", StringComparison.Ordinal) || path.StartsWith(@"\\?\", StringComparison.Ordinal))
            throw new ArgumentException("Enter a full Windows file path.");

        path = Path.GetFullPath(path);
        if (!WorldDiscovery.IsWorldFile(path, out _) && !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Choose a .wld world, a .wld.bak or numbered backup, or a MoreTerra Enhanced PNG.");
        if (!File.Exists(path))
            throw new FileNotFoundException("The selected file was not found or is unavailable.", path);
        return path;
    }

    internal void Remember(string path, InteractiveMap.Map map, WorldHeader? header)
    {
        path = ValidatePath(path);
        var file = new SettingsManager.SavedFile(path, Recent: true, Opened: DateTime.UtcNow);
        if (header == null)
        {
            // The embedded map uses world coordinates, but the PNG omits the cropped edges.
            var bounds = InteractiveMap.Bounds(map.width, map.height, map.crop);
            string name;
            try { name = XmlConvert.VerifyXmlChars(map.name); }
            catch (XmlException) { name = Path.GetFileNameWithoutExtension(path); }
            file = file with
            {
                ImageName = name, Width = bounds.Width, Height = bounds.Height,
                ImageModified = File.GetLastWriteTimeUtc(path)
            };
        }
        settings.RememberFile(file);
        settings.SaveSettings();
    }

    internal void Favorite(string path, bool value)
    {
        path = ValidatePath(path);
        var files = settings.CatalogFiles;
        var file = settings.FindFile(path);
        if (file == null)
        {
            if (!value || !WorldDiscovery.IsWorldFile(path, out _))
                return;
            files.Add(new SettingsManager.SavedFile(path, Recent: false, Favorite: true));
        }
        else if (!value && !file.Recent)
            files.Remove(file);
        else
            files[files.IndexOf(file)] = file with { Favorite = value };
        settings.SaveSettings();
    }

    internal IReadOnlyList<Entry> List()
    {
        var files = settings.CatalogFiles;
        var entries = new List<Entry>();
        var worlds = WorldDiscovery.Find(settings.InputWorldDirectory,
            files.Where(f => f.ImageName == null).Select(f => f.Path).ToArray());
        foreach (var world in worlds)
        {
            var saved = settings.FindFile(world.FilePath);
            entries.Add(new Entry(world.FilePath, world.Name, world.Source, world.IsBackup, Timestamp(world.Modified),
                Timestamp(saved?.Opened), world.Width, world.Height, world.Difficulty, world.Evil, world.Stage,
                saved?.Favorite == true));
        }
        foreach (var image in files.Where(f => f.ImageName != null))
        {
            var file = new FileInfo(image.Path);
            if (!file.Exists || file.LastWriteTimeUtc != image.ImageModified)
                continue;
            entries.Add(new Entry(image.Path, image.ImageName, "MoreTerra Enhanced PNG", false, Timestamp(file.LastWriteTimeUtc),
                Timestamp(image.Opened), image.Width, image.Height, null, null, null, image.Favorite));
        }

        var recent = files.Where(f => f.Recent).Select(f => f.Path).ToList();
        return entries.OrderBy(entry =>
        {
            int index = recent.FindIndex(path => string.Equals(path, entry.Path, StringComparison.OrdinalIgnoreCase));
            return index < 0 ? int.MaxValue : index;
        }).ToArray();
    }

    private static string Timestamp(DateTime? date) => date?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
}
