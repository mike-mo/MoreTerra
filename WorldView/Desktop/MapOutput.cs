using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using MoreTerra.Utilities;
using static MoreTerra.Utilities.InteractiveMap;

namespace MoreTerra;

internal static class MapOutput
{
    internal record Options(int Format, int Trim, string[] Layers, int Dim, int Size, int[][] Chests, string[] Items,
        bool Labels = false, byte[] CurrentView = null);

    internal static void Write(string path, Map map, bool fromPng, Options options)
    {
        if (options.Format is < 0 or > 2 || options.Trim is < 0 or > 2 || options.Layers == null ||
            options.Dim is < 0 or > 100 || options.Size is < 0 or > 2 ||
            options.Chests?.Any(p => p is not { Length: 2 }) == true)
            throw new InvalidDataException("Invalid map export settings.");

        if (options.CurrentView != null)
        {
            if (options.Format != 0 || options.Trim != 0)
                throw new InvalidDataException("A current view can only be saved as a Standard PNG without trimming.");
            // Re-encode only the pixels. Never copy embedded chunks from the input.
            using var buffer = new MemoryStream(options.CurrentView, writable: false);
            using var view = new Bitmap(buffer);
            using var pixels = new Bitmap(view);
            using var outputFile = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
            pixels.Save(outputFile, ImageFormat.Png);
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
        bool html = options.Format == 2;
        var visible = options.Layers.ToHashSet();
        var filter = options.Items?.ToHashSet();
        Layer SelectLayer(Layer layer)
        {
            var markers = layer.markers;
            if (trim || (html && crop != 0))
            {
                // Only non-tile markers are clamped to the edge by the original PNG renderer.
                bool clamp = !html && (layer.group is "Containers" or "People" || layer.name == "Sign");
                markers = clamp
                    ? markers.Select(m => bounds.Contains(m.x, m.y) ? m : Clip(m, filter)).ToArray()
                    : markers.Where(m => bounds.Contains(m.x, m.y)).ToArray();
            }
            return layer with { visible = visible.Contains(layer.name), markers = markers };
        }

        var layers = map.layers.Select(SelectLayer).Where(l => l.markers.Length > 0).ToArray();
        var chests = layers.Where(l => l.group == "Containers").SelectMany(l => l.markers).Where(m => m.items != null);
        var items = options.Items;
        if (trim && items != null)
        {
            var inCrop = chests.SelectMany(m => m.items).Select(i => i.name).ToHashSet();
            items = items.Where(inCrop.Contains).ToArray();
        }
        var selected = options.Chests;
        if (selected != null)
        {
            var inCrop = chests.Select(m => new Point(m.x, m.y)).ToHashSet();
            selected = selected.Where(p => inCrop.Contains(new Point(p[0], p[1]))).ToArray();
        }
        var output = map with
        {
            crop = crop, layers = layers, dim = options.Dim, size = options.Size,
            selectedChests = selected, chestFilter = items, labels = options.Labels
        };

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
        {
            using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
            image.Save(stream, ImageFormat.Png);
        }
    }
}
