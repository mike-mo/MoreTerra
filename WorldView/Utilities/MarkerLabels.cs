using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Text.Json;

namespace MoreTerra.Utilities;

internal sealed class MarkerLabels(Size size)
{
    internal static string Script() => Global.ResourceText("Desktop.MarkerLabels.js");

    private static readonly Dictionary<string, string> Keys = LoadKeys();

    private static Dictionary<string, string> LoadKeys()
    {
        using var stream = typeof(MarkerLabels).Assembly.GetManifestResourceStream("MoreTerra.Desktop.MarkerKeys.json");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
    }

    internal static string Code(string name) => Keys.GetValueOrDefault(name);

    private sealed class Cluster(string code, Rectangle icon)
    {
        public readonly string Code = code;
        public readonly Rectangle Icon = icon;
        public int Count = 1;
    }

    // Work in output pixels. A coarse occupancy mask keeps dense ore maps linear in marker count.
    private const int Cell = 4;
    private const int Radius = 24;
    private readonly bool[,] occupied = new bool[(size.Height + Cell - 1) / Cell, (size.Width + Cell - 1) / Cell];
    private readonly Dictionary<(string, int, int), Cluster> clusters = [];

    private bool Block(Rectangle box, bool icon)
    {
        if (!icon && (box.Left < 1 || box.Top < 1 || box.Right >= size.Width || box.Bottom >= size.Height)) return false;
        int right = Math.Min(size.Width, box.Right), bottom = Math.Min(size.Height, box.Bottom);
        if (!icon)
            for (int y = box.Top / Cell; y * Cell < bottom; y++)
            for (int x = box.Left / Cell; x * Cell < right; x++)
                if (occupied[y, x]) return false;
        for (int y = box.Top / Cell; y * Cell < bottom; y++)
        for (int x = box.Left / Cell; x * Cell < right; x++)
            occupied[y, x] = true;
        return true;
    }

    internal void BlockIcon(Rectangle icon) => Block(Rectangle.Intersect(new Rectangle(Point.Empty, size), icon), true);

    internal void Add(string code, Rectangle icon, bool clipped)
    {
        BlockIcon(icon);
        // The original renderer can still draw part of an out-of-crop icon at the border.
        if (clipped || code == null) return;
        int col = icon.X / Radius, row = icon.Y / Radius;
        for (int y = row - 1; y <= row + 1; y++)
        for (int x = col - 1; x <= col + 1; x++)
        {
            if (!clusters.TryGetValue((code, x, y), out var group) ||
                Math.Abs(group.Icon.X - icon.X) >= Radius || Math.Abs(group.Icon.Y - icon.Y) >= Radius) continue;
            group.Count++;
            return;
        }
        clusters.Add((code, col, row), new Cluster(code, icon));
    }

    internal void Draw(Graphics graphics)
    {
        using var font = new Font("Consolas", 13, FontStyle.Bold, GraphicsUnit.Pixel);
        using var ink = new SolidBrush(Color.FromArgb(13, 28, 53));
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
        foreach (var group in clusters.Values)
        {
            var r = group.Icon;
            var text = group.Count == 1 ? group.Code : $"{group.Code} \u00d7{group.Count}";
            int w = 10 + 8 * text.Length, h = 20;
            int x = r.X + r.Width / 2, y = r.Y + r.Height / 2;
            int cx = Math.Max(1, Math.Min(x - w / 2, size.Width - w - 1));
            int cy = Math.Max(1, Math.Min(y - h / 2, size.Height - h - 1));
            ReadOnlySpan<Point> positions = [new(r.Right + 5, cy), new(r.Left - w - 5, cy),
                new(cx, r.Top - h - 5), new(cx, r.Bottom + 5)];
            foreach (var point in positions)
            {
                var box = new Rectangle(point.X, point.Y, w, h);
                if (!Block(box, false)) continue;
                int endX = Math.Clamp(x, box.Left, box.Right), endY = Math.Clamp(y, box.Top, box.Bottom);
                graphics.DrawLine(Pens.White, Math.Clamp(endX, r.Left, r.Right), Math.Clamp(endY, r.Top, r.Bottom), endX, endY);
                graphics.FillRectangle(ink, box);
                graphics.DrawRectangle(Pens.White, box.X, box.Y, w - 1, h - 1);
                graphics.DrawString(text, font, Brushes.White, box, center);
                break;
            }
        }
    }
}
