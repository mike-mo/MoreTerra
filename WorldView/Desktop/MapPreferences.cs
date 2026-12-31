using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using MoreTerra.Utilities;

namespace MoreTerra;

// Keep local annotations and view settings out of the world and the shareable map schema.
internal sealed record MapPreferences(Dictionary<string, bool> Layers, int Pre, bool Custom, bool Mark,
    int Dim, int Size, int Tint, bool Labels, MapPreferences.Viewport View, MapPreferences.Pin[] Pins)
{
    internal record Pin(int X, int Y, string Name);
    internal record PinResult(Pin[] Pins, int Index, bool Conflict = false);
    internal record Viewport(double X, double Y, double? R, double? Anchor, double? Span, bool Whole, double? Target);

    internal static string Key(MapDocument document)
    {
        // Keep copies, backups and replaced files separate. Ordinary Terraria saves keep their identity.
        string identity;
        if (document.Header is { } header)
        {
            string world = header.WorldGuid == Guid.Empty ? header.Name : header.WorldGuid.ToString("N");
            identity = FormattableString.Invariant($"{world}:{header.Id}:{document.Map.width}:{document.Map.height}");
        }
        else
        {
            using var file = File.OpenRead(document.FilePath);
            identity = Convert.ToHexString(SHA256.HashData(file));
        }
        var path = Path.GetFullPath(document.FilePath).ToUpperInvariant();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path + "\0" + identity)));
    }

    internal void Validate(InteractiveMap.Map map)
    {
        var bounds = InteractiveMap.Bounds(map.width, map.height, map.crop);
        if (Layers == null || Pins == null || Pre is < 0 or > 3 || Dim is < 0 or > 100 ||
            Size is < 0 or > 2 || Tint is < 0 or > 3 ||
            Pins.Any(p => p == null || !bounds.Contains(p.X, p.Y) ||
                string.IsNullOrWhiteSpace(p.Name) || p.Name.Length > 80) ||
            View != null && (!View.Whole && View.Span == null && View.R == null ||
                View.R is <= 0 or > 256 || View.Span is <= 0 || View.Anchor is < 0 or > 1 ||
                Math.Abs(View.X) > 1e9 || Math.Abs(View.Y) > 1e9))
            throw new InvalidDataException("Invalid map preferences or pin location.");
    }

    private static string FileName(string key) => Path.Combine(Global.ApplicationRootDirectory, "Maps", key + ".json");

    internal static MapPreferences Read(string key, InteractiveMap.Map map)
    {
        var path = FileName(key);
        try
        {
            // A writer may atomically replace the file while this snapshot is being read.
            using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            var state = JsonSerializer.Deserialize<MapPreferences>(file, JsonSerializerOptions.Web)
                ?? throw new InvalidDataException("Missing map preferences.");
            state.Validate(map);
            return state;
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    private static void Update(string key, InteractiveMap.Map map, Func<MapPreferences, MapPreferences> change)
    {
        using var mutex = new Mutex(false, @"Global\MoreTerra.Map." + key);
        try
        {
            if (!mutex.WaitOne(TimeSpan.FromSeconds(3)))
                throw new IOException("Another window is saving this map. Try again.");
        }
        catch (AbandonedMutexException)
        {
            // We own the mutex now. Atomic replacement left either the old or the new snapshot.
        }
        try
        {
            var next = change(Read(key, map));
            if (next == null) return;
            next.Validate(map);
            var path = FileName(key);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            MapDocument.Save(path, true, temp => File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(next, JsonSerializerOptions.Web)));
        }
        finally { mutex.ReleaseMutex(); }
    }

    internal void SaveView(string key, InteractiveMap.Map map) =>
        Update(key, map, latest => this with { Pins = latest?.Pins ?? [] });

    internal static PinResult EditPin(string key, InteractiveMap.Map map, int index, Pin original, Pin replacement)
    {
        if (replacement != null && InteractiveMap.InvalidPinName(replacement.Name))
            throw new InvalidDataException("Use 1 to 80 characters without tabs, line breaks or control characters for pin names.");
        PinResult result = null;
        Update(key, map, latest =>
        {
            if (latest == null) throw new IOException("Map preferences are missing. Refresh the map and try again.");
            var pins = latest.Pins.ToList();
            if (index == -1 && original == null && replacement != null)
            {
                index = pins.Count;
                pins.Add(replacement);
            }
            else if (index < 0 || index >= pins.Count || pins[index] != original)
            {
                result = new(latest.Pins, -1, Conflict: true);
                return null;
            }
            else if (replacement == null)
            {
                pins.RemoveAt(index);
                index = -1;
            }
            else pins[index] = replacement;
            result = new(pins.ToArray(), index);
            return latest with { Pins = result.Pins };
        });
        return result;
    }
}
