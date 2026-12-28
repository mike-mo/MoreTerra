using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using MoreTerra.Structures;
using MoreTerra.Utilities;

namespace MoreTerra.Tests;

public sealed class EnhancedPngTests : AppTest
{
    private string EnhancedPath => Path.ChangeExtension(MapPath, ".enhanced.png");

    private WorldMapper Read()
    {
        var mapper = new WorldMapper();
        mapper.Initialize();
        mapper.OpenWorld();
        mapper.ProcessWorld(WorldPath, null);
        return mapper;
    }

    internal static void EqualPixels(Bitmap expected, Bitmap actual)
    {
        Assert.Equal(expected.Size, actual.Size);
        for (int y = 0; y < expected.Height; y++)
        for (int x = 0; x < expected.Width; x++)
        {
            if (expected.GetPixel(x, y) != actual.GetPixel(x, y))
                Assert.Fail($"Pixel ({x},{y}): expected {expected.GetPixel(x, y)}, got {actual.GetPixel(x, y)}");
        }
    }

    internal static void EqualMapPixels(Bitmap map, Bitmap exported)
    {
        int strip = map.Width >= 420 ? 34 : map.Width >= 220 ? 54 : 90;
        Assert.Equal(new Size(map.Width, map.Height + strip), exported.Size);
        using var top = exported.Clone(new Rectangle(Point.Empty, map.Size), exported.PixelFormat);
        EqualPixels(map, top);
        Assert.Equal(0x152232, exported.GetPixel(0, map.Height).ToArgb() & 0xffffff);
    }

    [Theory]
    [InlineData(9, ChestType.ObsidianDresser)]
    [InlineData(99, ChestType.UnknownDresser)]
    public void DressersKeepTheirOriginsAndSelectionsAfterReopening(int style, ChestType expected)
    {
        WorldFixture.Write(WorldPath, 329, 7, style, dressers: true);
        Settings.CropImageUsing = 1;
        using var classic = Read().CreatePreviewPNG(MapPath, null);
        using var enhanced = Read().CreateEnhancedPNG(EnhancedPath, null);
        EqualPixels(classic, enhanced);
        File.Delete(WorldPath);
        var saved = MapDocument.Open(EnhancedPath);
        var chests = saved.Chests.OrderBy(c => c.Coordinates.X).ToArray();
        Assert.Equal([ChestType.PinkDungeonDresser, expected], chests.Select(c => c.Type));
        Assert.Equal("Wardrobe", chests[0].Name);
        Assert.Equal("Life Crystal", chests[0].Items.Last().Name);
        Assert.Empty(chests[1].Items);
        var layers = saved.Map.layers.Where(l => l.group == "Containers").Select(l => l.name).ToArray();
        var selection = new MapOutput.Options(1, 0, layers, 0, 1, [[100, 180]], null, Labels: true);
        var path = Path.ChangeExtension(MapPath, ".selection.png");
        saved.Export(path, false, selection);
        var result = MapDocument.Open(path);
        var point = Assert.Single(result.Map.selectedChests);
        Assert.Equal([100, 180], point);
        Assert.True(result.Map.labels);
        using var terrain = EnhancedPng.CopyTerrain(result.Map);
        using var marked = EnhancedPng.Render(result.Map);
        Assert.Equal(terrain.GetPixel(37, 157), marked.GetPixel(37, 157));
        Assert.Equal(ResourceManager.Instance.GetMarker(chests[1].Marker).GetPixel(8, 8).ToArgb(),
            marked.GetPixel(77, 157).ToArgb());
        string list = Path.ChangeExtension(MapPath, ".txt");
        result.ExportList(list, "txt", [[60, 180]]);
        Assert.Contains("Pink Dungeon Dresser at 60, 180 Wardrobe", File.ReadAllLines(list));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void StandardPixelsAndCleanTerrainSurviveReopeningWithoutAWorld(int crop, bool filter)
    {
        WorldFixture.Write(WorldPath, worldName: "</script><b>Untrusted</b>");
        Settings.CropImageUsing = crop;
        Settings.MarkerVisible("Gold", false);
        Settings.FilterChests = filter;
        Settings.FilterItem("Life Crystal", true);
        using var regular = Read().CreatePreviewPNG(MapPath, null);
        using var enhanced = Read().CreateEnhancedPNG(EnhancedPath, null);
        using var decoded = new Bitmap(EnhancedPath);
        EqualMapPixels(regular, decoded);
        foreach (string name in Settings.MarkerStates.Keys) Settings.MarkerVisible(name, false);
        using var plain = Read().CreatePreviewPNG(MapPath, null);
        File.Delete(WorldPath);
        var map = EnhancedPng.Load(EnhancedPath);
        Assert.Equal(filter, map.chestFilter != null);
        Assert.False(map.layers.Single(l => l.name == "Gold").visible);
        Assert.Equal("Readable sign", map.layers.Single(l => l.name == "Sign").markers.Single().label);
        using var stream = new MemoryStream(map.terrain);
        using var terrain = new Bitmap(stream);
        EqualPixels(plain, terrain);
        using var restored = EnhancedPng.Render(map);
        EqualPixels(regular, restored);
        string bytes = Encoding.UTF8.GetString(File.ReadAllBytes(EnhancedPath));
        Assert.DoesNotContain(Temp.FullName, bytes);
        Assert.DoesNotContain("<script", bytes);
        Assert.DoesNotContain("</script>", bytes);
    }

    [Fact]
    public void UnknownChestsStayHiddenAndClampedMarkersDoNotDiscloseCroppedText()
    {
        WorldFixture.Write(WorldPath);
        Settings.CropImageUsing = 1;
        WorldMapper Prepare()
        {
            var mapper = Read();
            mapper.Chests[0].Type = ChestType.Unknown;
            mapper.Chests[1].Coordinates = new Point(12, 90);
            mapper.Chests[1].Name = "Outside chest";
            mapper.Chests[1].Items[0].Name = "Outside inventory";
            mapper.World.Signs.Add(new Sign(10, true, "Outside sign", new Point(95, 4)));
            return mapper;
        }
        using var regular = Prepare().CreatePreviewPNG(MapPath, null);
        using var enhanced = Prepare().CreateEnhancedPNG(EnhancedPath, null);
        EqualPixels(regular, enhanced);
        var map = EnhancedPng.Load(EnhancedPath);
        var unknown = map.layers.Single(l => l.name == InteractiveMap.UnknownChest);
        Assert.False(unknown.visible);
        Assert.NotEmpty(unknown.markers[0].items);
        Assert.DoesNotContain("Outside", Encoding.UTF8.GetString(File.ReadAllBytes(EnhancedPath)));
        using var reopened = EnhancedPng.Render(map);
        EqualPixels(regular, reopened);
    }

    [Fact]
    public void HtmlFromEnhancedKeepsDifferentFootprintsForTheSameCacheIcon()
    {
        WorldFixture.Write(WorldPath, samples: [(80, 185, 576, 18), (120, 186, 864, 0)]);
        using var image = Read().CreateEnhancedPNG(EnhancedPath, null);
        var map = EnhancedPng.Load(EnhancedPath);
        // As in the original format, a centered heart carries no per-marker dimensions.
        Assert.Null(map.layers.Single(l => l.name == "Heart").markers.First().footprint);
        string htmlPath = Path.ChangeExtension(MapPath, ".html");
        InteractiveMap.Write(htmlPath, map);
        string json = File.ReadAllText(htmlPath).Split("id=\"world\">")[1].Split("</script>")[0];
        var layers = JsonSerializer.Deserialize<InteractiveMap.Map>(json, InteractiveMap.JsonOptions)!.layers;
        var caches = layers.Single(l => l.name == "Copper Cache").markers;
        Assert.Equal(new InteractiveMap.Footprint(2, 1, true), caches.Single(m => m.x == 80).footprint);
        Assert.Equal(new InteractiveMap.Footprint(3, 2, true), caches.Single(m => m.x == 120).footprint);
        Assert.Equal(new InteractiveMap.Footprint(2, 2), layers.Single(l => l.name == "Heart").markers[0].footprint);
    }

    [Fact]
    public void EmbeddedCustomArtAndEdgePlacementDoNotDependOnTheCurrentProfile()
    {
        WorldFixture.Write(WorldPath);
        Settings.CropImageUsing = 1;
        var resources = ResourceManager.Instance;
        bool previous = resources.Custom;
        resources.Custom = true;
        var icon = resources.GetMarker(MarkerType.Spawn);
        Color pixel = icon.GetPixel(4, 4);
        try
        {
            icon.SetPixel(4, 4, Color.FromArgb(128, 98, 52, 163));
            WorldMapper Edge()
            {
                var mapper = Read();
                mapper.World.Header = mapper.World.Header with { SpawnPoint = new Point(24, 24) };
                return mapper;
            }
            using var regular = Edge().CreatePreviewPNG(MapPath, null);
            using var enhanced = Edge().CreateEnhancedPNG(EnhancedPath, null);
            resources.Custom = false;
            using var standardArt = Edge().CreatePreviewPNG(MapPath, null);
            Assert.NotEqual(standardArt.GetPixel(4, 4), regular.GetPixel(4, 4));
            EqualPixels(regular, enhanced);
            using var reopened = EnhancedPng.Render(EnhancedPng.Load(EnhancedPath));
            EqualPixels(regular, reopened);
        }
        finally
        {
            icon.SetPixel(4, 4, pixel);
            resources.Custom = previous;
        }
    }

    [Fact]
    public void RejectsOrdinaryStrippedCorruptAndUnsupportedFilesWithoutChangingThem()
    {
        WorldFixture.Write(WorldPath);
        using var regular = Read().CreatePreviewPNG(MapPath, null);
        Assert.Throws<InvalidDataException>(() => EnhancedPng.Load(MapPath));
        using var enhanced = Read().CreateEnhancedPNG(EnhancedPath, null);
        var map = EnhancedPng.Load(EnhancedPath);
        byte[] png = File.ReadAllBytes(EnhancedPath);
        void Reject(byte[] bytes)
        {
            File.WriteAllBytes(EnhancedPath, bytes);
            Assert.Throws<InvalidDataException>(() => EnhancedPng.Load(EnhancedPath));
            Assert.Equal(bytes, File.ReadAllBytes(EnhancedPath));
        }
        int terrain = png.AsSpan().IndexOf("mtTR"u8) - 4;
        int metadata = png.AsSpan().IndexOf("mtMP"u8) - 4;
        Assert.True(terrain > 0 && metadata > terrain);
        Reject([.. png[..terrain], .. png[^12..]]);
        Reject(png[..^3]);
        int idat = png.AsSpan().IndexOf("IDAT"u8) - 4;
        int length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(idat));
        using var truncated = new MemoryStream();
        truncated.Write(png.AsSpan(0, idat));
        PngChunks.Write(truncated, "IDAT"u8, png.AsSpan(idat + 8, length - 1));
        truncated.Write(png.AsSpan(idat + length + 12));
        Reject(truncated.ToArray());
        byte[] bad = png.ToArray();
        bad[terrain + 25] ^= 1;
        Reject(bad);
        BinaryPrimitives.WriteInt32BigEndian(bad.AsSpan(terrain), int.MaxValue);
        Reject(bad);
        void ReplaceMetadata(byte[] payload)
        {
            using var modified = new MemoryStream();
            modified.Write(png.AsSpan(0, metadata));
            PngChunks.Write(modified, "mtMP"u8, payload);
            modified.Write(png.AsSpan(^12));
            Reject(modified.ToArray());
        }
        ReplaceMetadata([99, 0]);
        ReplaceMetadata([1, .. JsonSerializer.SerializeToUtf8Bytes(map with { terrain = null })]);
        ReplaceMetadata([2, .. "null"u8]);
        ReplaceMetadata([2, .. "<script>not data</script>"u8]);
        ReplaceMetadata([2, .. JsonSerializer.SerializeToUtf8Bytes(map with { terrain = null, width = int.MaxValue })]);
        var first = map.layers[0].markers[0];
        map.layers[0].markers[0] = first with { footprint = new InteractiveMap.Footprint(int.MaxValue, 2) };
        ReplaceMetadata([2, .. JsonSerializer.SerializeToUtf8Bytes(map with { terrain = null })]);
        map.layers[0].markers[0] = first;
        map.layers[0] = map.layers[0] with { icon = "not an image"u8.ToArray() };
        ReplaceMetadata([2, .. JsonSerializer.SerializeToUtf8Bytes(map with { terrain = null })]);
    }
}
