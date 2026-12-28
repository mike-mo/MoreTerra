using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using Microsoft.Win32;
using MoreTerra.Structures;

namespace MoreTerra;

internal sealed record WorldChoice(string FilePath, string Name, string Source, bool IsBackup,
    string Details, DateTime Modified, int RecentIndex, int Width, int Height, string Difficulty,
    string Evil, string Stage)
{
    internal string Title => (RecentIndex >= 0 ? "Recent | " : "") +
        (IsBackup ? "Backup | " : "") + Source + " | " + Name;

    internal string Summary => Details == null ? $"Modified {Modified:g}" : $"{Details} | Modified {Modified:g}";
}

internal static class WorldDiscovery
{
    internal static string LocalDirectory
    {
        get
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return string.IsNullOrEmpty(documents) ? "" : Path.Combine(documents, @"My Games\Terraria\Worlds");
        }
    }

    internal static List<WorldChoice> Find(string inputDirectory, IReadOnlyList<string> recent, string selectedFile = null)
    {
        if (Global.HasDataDirectoryOverride)
            return Find(inputDirectory, recent, selectedFile, "", []);

        return Find(inputDirectory, recent, selectedFile, LocalDirectory, SteamRoots());
    }

    private static IEnumerable<string> SteamRoots()
    {
        foreach (var (key, value) in new[]
        {
            (@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath"),
            (@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam", "InstallPath"),
            (@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath")
        })
        {
            string root;
            try
            {
                root = Registry.GetValue(key, value, null) as string;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                Trace.TraceWarning("Cannot read a Steam install location: {0}", ex.GetType().Name);
                continue;
            }
            if (!string.IsNullOrEmpty(root) && Path.IsPathFullyQualified(root))
                yield return root;
        }

        foreach (var folder in new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles })
        {
            string path = Environment.GetFolderPath(folder);
            if (!string.IsNullOrEmpty(path))
                yield return Path.Combine(path, "Steam");
        }
    }

    internal static List<WorldChoice> Find(string inputDirectory, IReadOnlyList<string> recent, string selectedFile,
        string localDirectory, IEnumerable<string> steamRoots)
    {
        var files = new Dictionary<string, WorldChoice>(StringComparer.OrdinalIgnoreCase);
        var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddFile(string path, string source)
        {
            if (string.IsNullOrEmpty(path) || !IsWorldFile(path, out bool backup))
                return;

            var file = new FileInfo(path);
            if (files.ContainsKey(file.FullName) || !file.Exists)
                return;

            var world = new World();
            string name = world.GetWorldName(file.FullName);
            WorldHeader? header = world.Footer?.Active == true && name == world.Header.Name ? world.Header : null;
            int index = 0;
            while (index < recent.Count && !string.Equals(recent[index], file.FullName, StringComparison.OrdinalIgnoreCase))
                index++;
            files.Add(file.FullName, new WorldChoice(file.FullName, name, source, backup,
                header.HasValue ? Describe(header.Value) : null, file.LastWriteTime, index == recent.Count ? -1 : index,
                header?.MaxTiles.X ?? 0, header?.MaxTiles.Y ?? 0,
                header?.GameMode is >= 0 and <= 3 ? header.Value.DifficultyName : null,
                header?.Crimson switch { true => "Crimson", false => "Corruption", null => null },
                header?.HardMode switch { true => "Hardmode", false => "Pre-Hardmode", null => null }));
        }

        void AddDirectory(string path, string source)
        {
            if (!Directory.Exists(path) || !folders.Add(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path))))
                return;
            foreach (string file in GetEntries(path, directories: false))
                AddFile(file, source);
        }

        AddDirectory(localDirectory, "Local");
        if (!string.IsNullOrEmpty(localDirectory) && !Directory.Exists(localDirectory) && !Directory.Exists(inputDirectory))
            AddDirectory(Path.GetDirectoryName(localDirectory), "Local");
        foreach (string root in steamRoots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            string userdata = Path.Combine(root, "userdata");
            if (!Directory.Exists(userdata))
                continue;
            foreach (string account in GetEntries(userdata, directories: true))
                AddDirectory(Path.Combine(account, @"105600\remote\worlds"), "Steam Cloud (" + Path.GetFileName(account) + ")");
        }

        AddDirectory(inputDirectory, "Folder");
        AddFile(selectedFile, "Folder");
        foreach (string path in recent)
            AddFile(path, "File");

        return files.Values.OrderBy(item => item.Details == null)
            .ThenBy(item => item.RecentIndex < 0 ? int.MaxValue : item.RecentIndex)
            .ThenBy(item => item.IsBackup)
            .ThenByDescending(item => item.Modified)
            .ThenBy(item => item.FilePath, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static string[] GetEntries(string path, bool directories)
    {
        try
        {
            return directories ? Directory.GetDirectories(path) : Directory.GetFiles(path, "*.wld*");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            Trace.TraceWarning("Cannot list a world save location: {0}", ex.GetType().Name);
            return [];
        }
    }

    internal static bool IsWorldFile(string path, out bool backup)
    {
        string extension = Path.GetExtension(path);
        backup = extension.StartsWith(".bak", StringComparison.OrdinalIgnoreCase) &&
            extension.AsSpan(4).IndexOfAnyExceptInRange('0', '9') < 0 &&
            Path.GetFileNameWithoutExtension(path).EndsWith(".wld", StringComparison.OrdinalIgnoreCase);
        return backup || extension.Equals(".wld", StringComparison.OrdinalIgnoreCase);
    }

    private static string Describe(WorldHeader header)
    {
        var tiles = header.MaxTiles;
        string size = (tiles.X, tiles.Y) switch
        {
            (4200, 1200) => "Small",
            (6400, 1800) => "Medium",
            (8400, 2400) => "Large",
            _ => "Custom"
        };
        return $"{size} ({tiles.X} x {tiles.Y}) | {header.DifficultyName}";
    }
}
