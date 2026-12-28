using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace MoreTerra.Utilities;

internal static class PngCredits
{
    internal const string Repository = "github.com/mike-mo/MoreTerra";

    // The public image grows downwards. Never resize the map or include the strip in mtTR.
    internal static int Height(int width) => width >= 420 ? 34 : width >= 220 ? 54 : 90;

    internal static void Save(string path, Bitmap map, string name, bool newFile = false)
    {
        using var image = Append(map, name);
        using var stream = new FileStream(path, newFile ? FileMode.CreateNew : FileMode.Create, FileAccess.Write);
        image.Save(stream, ImageFormat.Png);
    }

    internal static Bitmap Append(Bitmap map, string name)
    {
        int height = Height(map.Width);
        var format = Image.IsAlphaPixelFormat(map.PixelFormat) ? PixelFormat.Format32bppArgb : PixelFormat.Format24bppRgb;
        var image = new Bitmap(map.Width, map.Height + height, format);
        try
        {
            using var g = Graphics.FromImage(image);
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImageUnscaled(map, 0, 0);
            g.CompositingMode = CompositingMode.SourceOver;
            g.TranslateTransform(0, map.Height);
            using var background = new SolidBrush(Color.FromArgb(21, 34, 50));
            g.FillRectangle(background, 0, 0, map.Width, height);
            int width = Math.Max(144, map.Width);
            if (width > map.Width) g.ScaleTransform((float)map.Width / width, 1);
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using var bold = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel);
            using var regular = new Font("Segoe UI", 13, GraphicsUnit.Pixel);
            using var muted = new SolidBrush(Color.FromArgb(184, 202, 222));
            using var separator = new Pen(Color.FromArgb(57, 83, 109));
            using var line = new StringFormat
            {
                FormatFlags = StringFormatFlags.NoWrap,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter
            };
            int brand = height switch { 34 => width - 314, 54 => width - 108, _ => 10 };
            int middle = height == 34 ? 17 : 18;
            int nameWidth = height == 90 ? width - 20 : brand - 20;
            string title = string.IsNullOrWhiteSpace(name) ? "World" : name.ReplaceLineEndings(" ").Replace('\0', ' ').Trim();
            g.DrawString(title, bold, Brushes.White, new RectangleF(10, middle - 11, nameWidth, 22), line);
            if (height == 90) middle += 18;
            using var logo = new Icon(Properties.Resources.AppIcon, 16, 16);
            g.DrawIcon(logo, new Rectangle(brand, middle - 8, 16, 16));
            g.DrawString("MoreTerra", bold, Brushes.White, brand + 19, middle, line);
            if (height == 34)
                g.DrawLine(separator, brand + 97, 9, brand + 97, 25);
            if (height == 90)
            {
                int split = Repository.IndexOf('/') + 1;
                g.DrawString(Repository[..split], regular, muted, 10, 54, line);
                g.DrawString(Repository[split..], regular, muted, 10, 72, line);
            }
            else
                g.DrawString(Repository, regular, muted, height == 34 ? brand + 108 : 10, height == 34 ? 17 : 37, line);
            return image;
        }
        catch
        {
            image.Dispose();
            throw;
        }
    }
}
