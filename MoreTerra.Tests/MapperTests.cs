using System.Text.Json;
using MoreTerra.Structures;

namespace MoreTerra.Tests;

public sealed class MapperTests : AppTest
{
    private Bitmap Render(params string[] markers)
    {
        foreach (string key in Settings.MarkerStates.Keys)
            Settings.MarkerVisible(key, markers.Contains(key));
        var mapper = new WorldMapper();
        mapper.Initialize();
        mapper.OpenWorld();
        mapper.ProcessWorld(WorldPath, null);
        using var result = mapper.CreatePreviewPNG(MapPath, null);
        using var png = new Bitmap(MapPath);
        return new Bitmap(png);
    }

    private static void Pixel(Bitmap png, int x, int y, int rgb)
    {
        int actual = png.GetPixel(x, y).ToArgb() & 0xffffff;
        Assert.True(actual == rgb, $"({x},{y}) expected #{rgb:X6}, got #{actual:X6}");
    }

    private static void Marker(Bitmap plain, Bitmap marked, int x, int y, MarkerType? type)
    {
        var art = type.HasValue ? ResourceManager.Instance.GetMarker(type.Value) : null;
        for (int i = 0; i < 16; i++)
        for (int j = 0; j < 16; j++)
        {
            int px = x - 8 + i, py = y - 8 + j;
            var expected = art?.GetPixel(i, j) is { A: 255 } color ? color : plain.GetPixel(px, py);
            Pixel(marked, px, py, expected.ToArgb() & 0xffffff);
        }
    }

    [Theory]
    [InlineData(188, 0, 0)]
    [InlineData(191, 1, 24)]
    [InlineData(318, 2, 41)]
    public void PositionsMarkersAndPreservesTerrain(int version, int crop, int offset)
    {
        WorldFixture.Write(WorldPath, version);
        Settings.CropImageUsing = crop;
        using var plain = Render();
        using var marked = Render("Heart", "Gold", "Guide", "Spawn");
        int removed = crop == 0 ? 0 : offset * 2 + 1;
        Assert.Equal(new Size(480 - removed, 420 - removed), marked.Size);
        Pixel(plain, 60 - offset, 120 - offset, 0x093DBF);
        Pixel(plain, 100 - offset, 120 - offset, 0xAE1845);
        Pixel(plain, 140 - offset, 121 - offset, 0xB9A417);
        Pixel(plain, 60 - offset, 60 - offset, 0x7B98FE);
        if (crop == 1) Pixel(marked, 0, 0, 0x976B4B);
        if (version >= 269)
        {
            Pixel(marked, 70 - offset, 250 - offset, 0x7B463E);
            Pixel(marked, 70 - offset, 251 - offset, 0x2E3A36);
            Pixel(marked, 70 - offset, 252 - offset, 0xBD9FE9);
            Pixel(marked, 70 - offset, 253 - offset, 0x808080);
        }
        Marker(plain, marked, 61 - offset, 121 - offset, MarkerType.Heart);
        Marker(plain, marked, 101 - offset, 121 - offset, MarkerType.Heart);
        Marker(plain, marked, 140 - offset, 121 - offset, MarkerType.Gold);
        Marker(plain, marked, 60 - offset, 60 - offset, MarkerType.Guide);
        Marker(plain, marked, 140 - offset, 60 - offset, MarkerType.Spawn);
    }

    [Theory]
    [InlineData(null, true, true)]
    [InlineData("Life Crystal", true, false)]
    [InlineData("Gold Ore", false, true)]
    [InlineData("Copper Ore", false, false)]
    public void FiltersEachChestByItsContents(string? filter, bool crystal, bool normal)
    {
        WorldFixture.Write(WorldPath);
        using var plain = Render();
        Settings.FilterChests = filter != null;
        if (filter != null) Settings.FilterItem(filter, true);
        using var marked = Render("Crystal Chest", "Chest");
        Marker(plain, marked, 60, 180, crystal ? MarkerType.CrystalChest : null);
        Marker(plain, marked, 100, 180, normal ? MarkerType.Chest : null);
    }

    [Fact]
    public void EmbeddedMarkersMatchTheirAtlasCells()
    {
        using var sheet = new Bitmap(Path.Combine(AppContext.BaseDirectory, "markers.png"));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "markers.json")));
        foreach (var entry in manifest.RootElement.GetProperty("markers").EnumerateArray())
        {
            string key = entry.GetProperty("resource").GetString()!;
            var cell = entry.GetProperty("cell");
            var art = ResourceManager.Instance.GetMarker(key);
            Assert.Equal(new Size(16, 16), art.Size);
            for (int x = 0; x < 16; x++)
            for (int y = 0; y < 16; y++)
            {
                var expected = sheet.GetPixel(cell[0].GetInt32() * 16 + x, cell[1].GetInt32() * 16 + y);
                var actual = art.GetPixel(x, y);
                Assert.True(actual.A is 0 or 255 && actual.A == expected.A &&
                    (actual.A == 0 || actual.ToArgb() == expected.ToArgb()), $"{key} ({x},{y})");
            }
        }
    }
}
