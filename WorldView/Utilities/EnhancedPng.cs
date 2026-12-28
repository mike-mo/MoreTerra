using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text.Json;
using static MoreTerra.Utilities.InteractiveMap;

namespace MoreTerra.Utilities;

internal static class EnhancedPng
{
    private const byte Version = 2;
    // The layer key is derived from the marker name, not part of the saved layer schema.
    private static readonly JsonSerializerOptions MetadataOptions = new(JsonOptions) { IgnoreReadOnlyProperties = true };

    internal static byte[] Icon(Bitmap source)
    {
        if (source.Width > PngChunks.MaxIconSide || source.Height > PngChunks.MaxIconSide)
            throw new InvalidDataException("MoreTerra Enhanced PNG supports marker artwork up to 256 x 256 pixels.");
        // Copy pixels, not custom image metadata (which can include local paths).
        using var icon = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
        icon.SetResolution(source.HorizontalResolution, source.VerticalResolution);
        for (int y = 0; y < icon.Height; y++)
        for (int x = 0; x < icon.Width; x++)
            icon.SetPixel(x, y, source.GetPixel(x, y));
        return Png(icon);
    }

    internal static void Save(string path, Map map, Bitmap marked, bool newFile = false)
    {
        Validate(map, marked.Size);
        using var image = PngCredits.Append(marked, map.name);
        byte[] visible = Png(image);
        using var metadata = new MemoryStream();
        metadata.WriteByte(Version);
        JsonSerializer.Serialize(metadata, map with { terrain = null }, MetadataOptions);
        if (metadata.Length > PngChunks.MaxMetadata || map.terrain.Length > PngChunks.MaxImage ||
            visible.Length > PngChunks.MaxImage)
            throw new InvalidDataException("This map exceeds the MoreTerra Enhanced PNG size limits.");

        // Private, ancillary, unsafe-to-copy chunks after IDAT. Leave the public
        // PNG, including its original IEND, byte-for-byte intact around them.
        using var output = new FileStream(path, newFile ? FileMode.CreateNew : FileMode.Create, FileAccess.Write);
        output.Write(visible.AsSpan(..^12));
        PngChunks.Write(output, "mtTR"u8, map.terrain);
        PngChunks.Write(output, "mtMP"u8, metadata.GetBuffer().AsSpan(0, (int)metadata.Length));
        output.Write(visible.AsSpan(^12..));
    }

    internal static Map Load(string path)
    {
        using var input = File.OpenRead(path);
        if (input.Length > 2 * PngChunks.MaxImage + PngChunks.MaxMetadata + 24)
            throw new InvalidDataException("This file exceeds the MoreTerra Enhanced PNG size limit.");
        var bytes = new byte[(int)input.Length];
        input.ReadExactly(bytes);
        var (size, terrain, metadata) = PngChunks.Read(bytes, outer: true);
        if (metadata[0] is not (1 or Version))
            throw new InvalidDataException($"Unsupported MoreTerra Enhanced PNG version {metadata[0]}.");

        Map map;
        try
        {
            map = JsonSerializer.Deserialize<Map>(metadata.AsSpan(1), JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Invalid MoreTerra Enhanced PNG marker data.", ex);
        }
        var terrainSize = PngChunks.Read(terrain).size;
        int strip = metadata[0] == 1 ? 0 : PngCredits.Height(terrainSize.Width);
        if (map == null || map.terrain != null || size.Width != terrainSize.Width ||
            size.Height != terrainSize.Height + strip)
            throw new InvalidDataException("Invalid MoreTerra Enhanced PNG terrain.");
        Validate(map, terrainSize);
        return map with { terrain = terrain };
    }

    private static void Validate(Map map, Size size)
    {
        PngChunks.CheckSize(map.width, map.height);
        var bounds = Bounds(map.width, map.height, map.crop);
        if (map.crop is not (0 or Global.OldLightingCrop or Global.NewLightingCrop) ||
            size != bounds.Size || map.dim is < 0 or > 100 || map.size is < 0 or > 2 ||
            !double.IsFinite(map.surface) || map.surface <= 0 || map.surface >= map.height ||
            map.name is null or { Length: > 1024 } || map.layers is null or { Length: > 256 } ||
            map.selectedChests is { Length: > 250000 } ||
            map.selectedChests?.Any(p => p is not { Length: 2 } || !bounds.Contains(p[0], p[1])) == true ||
            map.chestFilter is { Length: > 10000 } || map.chestFilter?.Any(InvalidName) == true)
            throw new InvalidDataException("Invalid MoreTerra Enhanced PNG world information.");

        var names = new HashSet<string>();
        var itemNames = new HashSet<string>(map.chestFilter ?? []);
        var unmatched = map.selectedChests?.Select(p => new Point(p[0], p[1])).ToHashSet();
        int count = 0;
        long drawPixels = 0;
        foreach (var layer in map.layers)
        {
            if (layer == null || InvalidName(layer.name) || !names.Add(layer.name) ||
                layer.group == null || layer.group != (layer.name == UnknownChest ? "Containers" :
                    Global.Instance.Info.GetMarkerByName(layer.name)?.markerSet) ||
                layer.markers is null or { Length: 0 } || (count += layer.markers.Length) > 250000 ||
                layer.icon is null or { Length: > 524288 })
                throw new InvalidDataException("Invalid MoreTerra Enhanced PNG layer.");
            var icon = PngChunks.Read(layer.icon, icon: true).size;
            drawPixels += (long)icon.Width * icon.Height * layer.markers.Length;
            if (drawPixels > 256_000_000)
                throw new InvalidDataException("MoreTerra Enhanced PNG marker coverage is too large.");
            foreach (var m in layer.markers)
            {
                if (m == null || m.x < 0 || m.x >= map.width || m.y < 0 || m.y >= map.height ||
                    m.clipped.HasValue == bounds.Contains(m.x, m.y) || m.count is < 1 or > 24000000 ||
                    m.footprint is { w: < 1 or > 64 } or { h: < 1 or > 64 } ||
                    m.label is { Length: > 65536 } || m.items is { Length: > 1024 } ||
                    (m.clipped.HasValue ? m.items != null || m.label != null :
                        (m.items != null) != (layer.group == "Containers")) ||
                    m.items?.Any(i => i == null || InvalidName(i.name) || i.count is < 1 or > short.MaxValue) == true)
                    throw new InvalidDataException("Invalid MoreTerra Enhanced PNG marker or inventory.");
                if (m.items != null)
                {
                    unmatched?.Remove(new Point(m.x, m.y));
                    foreach (var item in m.items) itemNames.Add(item.name);
                    if (itemNames.Count > 10000)
                        throw new InvalidDataException("Too many different MoreTerra Enhanced PNG chest items.");
                }
            }
        }
        if (unmatched?.Count > 0)
            throw new InvalidDataException("Invalid MoreTerra Enhanced PNG chest selection.");
    }

    private static bool InvalidName(string value) =>
        string.IsNullOrWhiteSpace(value) || value.Length > 512 || value.Contains('\0');

    internal static Bitmap CopyTerrain(Map map, Rectangle? area = null)
    {
        using var stream = new MemoryStream(map.terrain, writable: false);
        using var clean = new Bitmap(stream);
        return clean.Clone(area ?? new Rectangle(Point.Empty, clean.Size), PixelFormat.Format24bppRgb);
    }

    internal static Bitmap Render(Map map)
    {
        var result = CopyTerrain(map);
        try
        {
            DrawMarkers(map, result);
            return result;
        }
        catch
        {
            result.Dispose();
            throw;
        }
    }

    internal static void DrawMarkers(Map map, Bitmap bitmap)
    {
        using var graphics = Graphics.FromImage(bitmap);
        if (map.dim > 0)
        {
            using var shade = new SolidBrush(Color.FromArgb((map.dim * 255 + 50) / 100, Color.Black));
            graphics.FillRectangle(shade, 0, 0, bitmap.Width, bitmap.Height);
        }
        if (map.size != 1)
        {
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
        }
        // Relative to native artwork, the HTML viewer's 1:1.25:1.5 choices are 80%, 100%, 120%.
        int Scale(int length) => Math.Max(1, (length * (4 + map.size) + 2) / 5);
        var filter = map.chestFilter?.ToHashSet();
        var selected = map.selectedChests?.Select(p => new Point(p[0], p[1])).ToHashSet();
        var labels = map.labels ? new MarkerLabels(bitmap.Size) : null;
        foreach (var layer in map.layers)
        {
            if (!layer.visible) continue;
            using var stream = new MemoryStream(layer.icon, writable: false);
            using var icon = new Bitmap(stream);
            int width = Scale(icon.Width), height = Scale(icon.Height);
            var locations = layer.group == "Containers" ? selected : null;
            string code = labels == null ? null : layer.code;
            foreach (var m in layer.markers)
            {
                if (!PassesFilter(m, filter, locations)) continue;
                // Keep the stored inventory origin for filters, lists and reopening.
                int offset = layer.group == "Containers" && m.footprint == DresserSize ? 1 : 0;
                int x = Math.Max(m.x + offset - width / 2 - map.crop, 0);
                int y = Math.Max(m.y + offset - height / 2 - map.crop, 0);
                if (map.size == 1)
                    WorldMapper.DrawMarker(graphics, icon, m.x + offset, m.y + offset, map.crop);
                else
                    graphics.DrawImage(icon, x, y, width, height);
                labels?.Add(code, new Rectangle(x, y, width, height), m.clipped.HasValue);
            }
        }
        labels?.Draw(graphics);
    }
}
