using System.Drawing;
using System.IO;
using System.Linq;
using MoreTerra.Utilities;
using static MoreTerra.Utilities.InteractiveMap;

namespace MoreTerra;

internal static class MapOutput
{
    internal enum MarkerScope { Visible, None, All }
    // A real layer can be named "Pins", but validated layer names cannot contain NUL.
    internal const string PinsLayer = "\0pins";

    internal record Options(int Format, int Trim, string[] Layers, int Dim, int Size, int[] Chests, string[] Items,
        bool Labels = false, byte[] CurrentView = null, MarkerScope Scope = MarkerScope.Visible, SharedPin[] PersonalPins = null);

    // Apply the selection to the records themselves before either serializer sees them.
    internal static Map ForSharing(Map map, MarkerScope scope)
    {
        if (scope == MarkerScope.None)
            return map with { layers = [], pins = null, selectedChests = null, chestFilter = null };
        if (scope is not (MarkerScope.Visible or MarkerScope.All))
            throw new InvalidDataException("Unknown marker selection.");

        bool all = scope == MarkerScope.All;
        var bounds = Bounds(map.width, map.height, map.crop);
        var filter = all ? null : map.chestFilter?.ToHashSet();
        var selected = all ? null : map.selectedChests?.Select(p => new Point(p[0], p[1])).ToHashSet();
        var layers = map.layers.Where(l => all || l.visible).Select(l => l with
        {
            visible = true,
            markers = l.markers.Where(m => bounds.Contains(m.x, m.y) &&
                (all || l.group != "Containers" || PassesFilter(m, filter, selected))).ToArray()
        }).Where(l => l.markers.Length != 0).ToArray();
        var pins = map.pins?.Where(p => p == null || bounds.Contains(p.x, p.y)).ToArray();
        if (pins is { Length: 0 }) pins = null;
        ValidatePins(pins, bounds);

        // Older readers need an explicit selection to draw an empty chest.
        var containers = layers.Where(l => l.group == "Containers").SelectMany(l => l.markers);
        int[][] locations = containers.Any(m => m.items is { Length: 0 } && m.footprint != DresserSize)
            ? containers.Select(m => new[] { m.x, m.y }).ToArray() : null;
        return map with { layers = layers, pins = pins, chestFilter = null, selectedChests = locations };
    }

    internal static void Write(string path, Map map, bool fromPng, Options options)
    {
        if (options.Format is < 0 or > 2 || options.Trim is < 0 or > 2 || options.Layers == null ||
            options.Dim is < 0 or > 100 || options.Size is < 0 or > 2)
            throw new InvalidDataException("Invalid map export settings.");

        if (options.CurrentView != null)
        {
            if (options.Format != 0 || options.Trim != 0)
                throw new InvalidDataException("A current view can only be saved as a Standard PNG without trimming.");
            // Re-encode only the pixels. Never copy embedded chunks from the input.
            using var buffer = new MemoryStream(options.CurrentView, writable: false);
            using var view = new Bitmap(buffer);
            PngCredits.Save(path, view, map.name, newFile: true);
            return;
        }

        int crop = fromPng ? map.crop : options.Trim switch
        {
            1 => Global.OldLightingCrop,
            2 => Global.NewLightingCrop,
            _ => 0
        };
        var bounds = Bounds(map.width, map.height, crop);
        if (bounds.Width <= 0 || bounds.Height <= 0)
            throw new InvalidDataException("This world is too small for the selected trim.");

        bool trim = crop != map.crop;
        bool flat = options.Format == 0, html = options.Format == 2;
        var visible = options.Layers.ToHashSet();
        var filter = options.Items?.ToHashSet();
        // Resolve desktop selections before cropping. The file format's coordinate
        // pairs alone cannot distinguish two inventories at the same position.
        var selected = flat || options.Scope == MarkerScope.Visible ? options.Chests?.ToHashSet() : null;
        int inventory = 0;
        Layer SelectLayer(Layer layer)
        {
            var markers = layer.markers;
            if (selected != null && layer.group == "Containers")
                markers = markers.Where(m => m.items != null && selected.Contains(inventory++)).ToArray();
            if (trim && flat)
            {
                // Only non-tile markers are clamped to the edge by the original PNG renderer.
                bool clamp = layer.group is "Containers" or "People" || layer.name == "Sign";
                markers = clamp
                    ? markers.Select(m => bounds.Contains(m.x, m.y) ? m : Clip(m, filter)).ToArray()
                    : markers.Where(m => bounds.Contains(m.x, m.y)).ToArray();
            }
            return layer with { visible = visible.Contains(layer.name), markers = markers };
        }

        SharedPin[] pins = null;
        if (visible.Contains(PinsLayer) || (!flat && options.Scope == MarkerScope.All))
        {
            pins = (map.pins ?? []).Concat(options.PersonalPins ?? []).ToArray();
            if (flat) pins = pins.Where(p => p != null && bounds.Contains(p.x, p.y)).ToArray();
        }
        var layers = map.layers.Select(SelectLayer).ToArray();
        if (selected?.Any(i => i < 0 || i >= inventory) == true)
            throw new InvalidDataException("Invalid chest selection.");
        var output = map with
        {
            crop = crop, layers = layers, dim = options.Dim, size = options.Size, pins = pins,
            selectedChests = selected == null ? null : layers.Where(l => l.group == "Containers")
                .SelectMany(l => l.markers).Select(m => new[] { m.x, m.y }).ToArray(),
            chestFilter = options.Items, labels = options.Labels
        };
        if (!flat) output = ForSharing(output, options.Scope);

        using var image = html && !trim ? null : EnhancedPng.CopyTerrain(map, trim ? bounds : null);
        if (trim && options.Format != 0)
            output = output with { terrain = Png(image) };
        if (html)
        {
            InteractiveMap.Write(path, output, newFile: true);
            return;
        }

        EnhancedPng.DrawMarkers(output, image);
        if (options.Format == 1)
            EnhancedPng.Save(path, output, image, newFile: true);
        else
            PngCredits.Save(path, image, output.name, newFile: true);
    }
}
