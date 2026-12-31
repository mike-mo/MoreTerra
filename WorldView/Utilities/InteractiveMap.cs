using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoreTerra.Structures;

namespace MoreTerra.Utilities;

internal static class InteractiveMap
{
    internal const string UnknownChest = "Unknown Chest";
    internal record Contents(string name, int count);
    internal record Footprint(int w, int h, bool topLeft = false);
    internal static readonly Footprint DresserSize = new(3, 2, true);
    internal record Marker(int x, int y, int count = 1, string label = null, Contents[] items = null,
        bool? clipped = null, Footprint footprint = null);
    internal record Layer(string name, string group, bool visible, Marker[] markers, byte[] icon = null)
    {
        public string code => MarkerLabels.Code(name);
    }
    internal record SharedPin(int x, int y, string name);
    internal record Map(string name, int width, int height, double surface, int crop, Layer[] layers,
        string[] chestFilter = null, byte[] terrain = null, int dim = 0, int size = 1, int[][] selectedChests = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool labels = false)
    {
        [JsonInclude] internal string minimumAppVersion { get; init; }
        [JsonInclude] internal SharedPin[] pins { get; init; }
        internal string CompatibilityWarning { get; init; }
    }

    internal static void ValidatePins(SharedPin[] pins, Rectangle bounds)
    {
        if (pins is { Length: 0 or > 10000 })
            throw new InvalidDataException("A shared map can contain up to 10,000 pins. Trim the map or hide Pins and export visible markers.");
        if (pins?.Any(p => p == null || !bounds.Contains(p.x, p.y)) == true)
            throw new InvalidDataException("A shared pin is outside the map.");
        if (pins?.Any(p => InvalidPinName(p.name)) == true)
            throw new InvalidDataException("Rename pins before sharing. Use 1 to 80 characters without tabs, line breaks or control characters.");
    }

    internal static bool InvalidPinName(string name) =>
        string.IsNullOrWhiteSpace(name) || name.Length > 80 || name.Any(char.IsControl);

    internal static Rectangle Bounds(int width, int height, int crop)
    {
        int removed = crop == 0 ? 0 : crop * 2 + 1;
        return new Rectangle(crop, crop, width - removed, height - removed);
    }

    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        MaxDepth = 10
    };

    internal static Map Create(Bitmap terrain, int crop, World world,
        Dictionary<MarkerType, List<MarkerLoc>> tiles, bool enhanced)
    {
        var layers = new Dictionary<MarkerType, List<Marker>>();
        var bounds = new Rectangle(crop, crop, terrain.Width, terrain.Height);
        var settings = SettingsManager.Instance;
        var filter = settings.FilterChests ? settings.FilterItemStates.ToHashSet() : null;

        void Add(MarkerType type, Point point, int count = 1, string label = null, Contents[] items = null,
            Footprint footprint = null)
        {
            if (!bounds.Contains(point)) return;
            var marker = new Marker(point.X, point.Y, count, label, items, footprint: footprint);
            if (!layers.TryGetValue(type, out var markers))
                layers.Add(type, markers = new List<Marker>());
            markers.Add(marker);
        }

        foreach (var (type, locations) in tiles)
            foreach (var location in locations)
            {
                // Preserve only the geometry that cannot be recovered from the marker type.
                var size = location.TileBounds;
                Footprint footprint = world.SmallPileAnchors.Contains(location.pv) ? new(2, 1, true)
                    : type == MarkerType.Picture ? new(size.Width, size.Height) : null;
                Add(type, location.pv, location.count, footprint: footprint);
            }

        foreach (var sign in world.Signs.Where(s => s.Active))
            Add(MarkerType.Sign, sign.Position, label: sign.Text);
        foreach (var chest in world.Chests)
        {
            Add(chest.Marker, chest.Coordinates, label: chest.Name,
                items: chest.Items.Select(i => new Contents(i.Name, i.Count)).ToArray(),
                footprint: chest.IsDresser ? DresserSize : null);
        }
        foreach (var npc in world.Npcs)
        {
            if (npc.Type != NPCType.Unknown && Enum.TryParse(npc.Type.ToString(), out MarkerType type))
                Add(type, new Point((int)(npc.Position.X / 16), (int)(npc.Position.Y / 16)), label: npc.Name);
        }
        Add(MarkerType.Spawn, world.Header.SpawnPoint);

        var header = world.Header;
        return new Map(header.Name, header.MaxTiles.X, header.MaxTiles.Y, header.SurfaceLevel, crop,
            layers.OrderBy(pair => pair.Key).Select(pair =>
            {
                if (pair.Key == MarkerType.Unknown)
                    return new Layer(UnknownChest, "Containers", false, pair.Value.ToArray(),
                        EnhancedPng.Icon(ResourceManager.Instance.GetMarker(MarkerType.Chest)));
                string name = Global.Instance.Info.MarkerImageToName(pair.Key.ToString());
                var icon = ResourceManager.Instance.GetMarker(pair.Key);
                return new Layer(name, Global.Instance.Info.GetMarkerByName(name).markerSet,
                    settings.DrawMarker(pair.Key), pair.Value.ToArray(), enhanced ? EnhancedPng.Icon(icon) : Png(icon));
            }).ToArray(), filter?.ToArray(), Png(terrain));
    }

    internal static bool PassesFilter(Marker marker, HashSet<string> filter, HashSet<Point> selected = null)
    {
        if (selected != null)
        {
            if (!selected.Contains(new Point(marker.x, marker.y))) return false;
            // An explicit name or location match can include an empty chest.
            if (filter == null) return true;
        }
        return marker.clipped ?? (marker.items == null || (filter == null && marker.footprint == DresserSize) ||
            marker.items.Any(item => filter == null || filter.Contains(item.name)));
    }

    internal static Marker Clip(Marker marker, HashSet<string> filter) =>
        new(marker.x, marker.y, clipped: PassesFilter(marker, filter), footprint: marker.footprint);

    // Old Enhanced PNGs have marker IDs but no measured footprints. Tile groups
    // use floor(size / 2) as their anchor; inventories and pile frames use the origin.
    internal static Layer WithFootprints(Layer layer)
    {
        var info = Global.Instance.Info.GetMarkerByName(layer.name);
        if (!Enum.TryParse(info?.markerImage, out MarkerType type)) type = MarkerType.Unknown;
        Footprint standard = layer.group == "Containers" ? new(2, 2, true) : type switch
        {
            MarkerType.Sign => new(2, 2, true),
            MarkerType.Heart or MarkerType.HeartFruit or MarkerType.PlanteraBulb or
                MarkerType.ShadowOrb or MarkerType.Tombstone => new(2, 2),
            MarkerType.Altar or MarkerType.Hellforge or MarkerType.Larva or MarkerType.LihzahrdAltar => new(3, 2),
            MarkerType.Statue => new(2, 3),
            MarkerType.Pylon => new(3, 4),
            MarkerType.CopperCache or MarkerType.SilverCache or MarkerType.GoldCache or
                MarkerType.EnchantedSword => new(3, 2, true),
            MarkerType.Torch => new(1, 1),
            _ when layer.group == "Gems" => new(1, 1),
            _ => null
        };
        if (standard == null && type != MarkerType.Picture) return layer;
        return layer with
        {
            markers = layer.markers.Select(m => m.footprint != null ? m : m with
            {
                footprint = standard ?? (m.count <= 9 ? new(3, 3) : m.count <= 12 ? new(4, 3) : new(6, 4))
            }).ToArray()
        };
    }

    internal static void Write(string path, Map data, bool newFile = false)
    {
        ValidatePins(data.pins, Bounds(data.width, data.height, data.crop));
        using var icon = new Icon(Properties.Resources.AppIcon, 16, 16);
        using var logo = icon.ToBitmap();
        string template = Global.ResourceText("InteractiveMap.html")
            .Replace("/*COFFEE_STYLE*/", Global.ResourceText("Desktop.Coffee.css"))
            .Replace("<!--COFFEE_URL-->", Global.CoffeeUrl)
            .Replace("/*LOGO*/", Convert.ToBase64String(Png(logo)))
            .Replace("/*PIN_ICON*/", data.pins == null ? "" : Convert.ToBase64String(EnhancedPng.PinIcon))
            .Replace("/*CATEGORIES*/", Global.ResourceText("Desktop.MarkerCategories.js"))
            .Replace("/*REPOSITORY*/", PngCredits.Repository)
            .Replace("/*LABELS*/", data.labels ? MarkerLabels.Script() : "");
        const string placeholder = "<!--MAP_DATA-->";
        int index = template.IndexOf(placeholder, StringComparison.Ordinal);
        using var output = new FileStream(path, newFile ? FileMode.CreateNew : FileMode.Create, FileAccess.Write);
        using var writer = new StreamWriter(output);
        writer.Write(template.AsSpan(0, index));
        writer.Flush();
        // The default JSON encoder escapes HTML delimiters, including </script> in world text.
        JsonSerializer.Serialize(output, data with { layers = data.layers.Select(WithFootprints).ToArray() }, JsonOptions);
        writer.Write(template.AsSpan(index + placeholder.Length));
    }

    internal static byte[] Png(Bitmap bitmap)
    {
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }
}
