using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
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

    private JsonObject CreateMetadata()
    {
        WorldFixture.Write(WorldPath);
        Settings.CropImageUsing = 0;
        var mapper = Read();
        mapper.ExportScope = MapOutput.MarkerScope.All;
        using var image = mapper.CreateEnhancedPNG(EnhancedPath, null);
        var metadata = PngChunks.Read(File.ReadAllBytes(EnhancedPath), outer: true).metadata;
        Assert.Equal(2, metadata[0]);
        return JsonNode.Parse(metadata.AsSpan(1))!.AsObject();
    }

    private void ReplaceMetadata(byte version, string json)
    {
        byte[] png = File.ReadAllBytes(EnhancedPath);
        using var file = File.Create(EnhancedPath);
        file.Write(png.AsSpan(0, png.AsSpan().IndexOf("mtMP"u8) - 4));
        PngChunks.Write(file, "mtMP"u8, [version, .. Encoding.UTF8.GetBytes(json)]);
        file.Write(png.AsSpan(^12));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void UnsupportedFieldsAreSkippedButEarlierPinFilesNeedNoUpgrade(byte version)
    {
        var json = CreateMetadata();
        var original = EnhancedPng.Load(EnhancedPath);
        Assert.Null(original.CompatibilityWarning);
        Assert.False(json.ContainsKey("minimumAppVersion"));
        if (version == 3)
            json["pins"] = JsonNode.Parse("""[{"name":"NotForExport","x":60,"y":90}]""");
        else
            json["layers"]![0]!["markers"]![0]!["future"] = JsonNode.Parse("""{"text":"NotForExport"}""");
        ReplaceMetadata(version, json.ToJsonString());
        var source = File.ReadAllBytes(EnhancedPath);
        var doc = MapDocument.Open(EnhancedPath);
        if (version == 3)
        {
            Assert.Null(doc.Map.CompatibilityWarning);
            Assert.Equal("NotForExport", Assert.Single(doc.Map.pins).name);
        }
        else
            Assert.Contains("latest version", doc.Map.CompatibilityWarning);
        Assert.Equal(JsonSerializer.Serialize(original), JsonSerializer.Serialize(doc.Map with { pins = null }));
        var options = new MapOutput.Options(1, 0, ["Spawn"], 0, 1, null, null);
        doc.Export(MapPath, false, options);
        var copy = PngChunks.Read(File.ReadAllBytes(MapPath), outer: true);
        Assert.Equal(2, copy.metadata[0]);
        Assert.Equal(original.terrain, copy.terrain);
        Assert.DoesNotContain("NotForExport", Encoding.UTF8.GetString(copy.metadata));
        Assert.DoesNotContain("minimumAppVersion", Encoding.UTF8.GetString(copy.metadata));
        Assert.Null(EnhancedPng.Load(MapPath).CompatibilityWarning);
        string html = Path.ChangeExtension(MapPath, ".html");
        doc.Export(html, false, options with { Format = 2 });
        Assert.DoesNotContain("NotForExport", File.ReadAllText(html));
        Assert.Equal(source, File.ReadAllBytes(EnhancedPath));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PreservesUnfamiliarLayersAndTheirContainerReferences(bool keepKnown)
    {
        var json = CreateMetadata();
        var layers = json["layers"]!.AsArray();
        var chest = layers.Single(l => l!["group"]!.GetValue<string>() == "Containers" &&
            l["markers"]![0]!["x"]!.GetValue<int>() == 60)!;
        var future = chest.DeepClone();
        future["name"] = "Future vault";
        future["markers"]![0]!["x"] = 75;
        future["markers"]![0]!["items"]![0]!["name"] = "Future item";
        var other = layers.First(l => l!["group"]!.GetValue<string>() != "Containers")!.DeepClone();
        other["name"] = "Future </script> flower";
        other["group"] = "Plants & trees";
        other["markers"] = JsonNode.Parse("""[{"x":150,"y":60,"count":7,"label":"Bloom","footprint":{"w":3,"h":2}}]""");
        if (!keepKnown) layers.Clear();
        layers.Add(future);
        layers.Add(other);
        json["selectedChests"] = JsonNode.Parse(keepKnown ? "[[75,180],[60,180]]" : "[[75,180]]");
        json["chestFilter"] = JsonNode.Parse("""["Future item","Life Crystal"]""");
        ReplaceMetadata(2, json.ToJsonString());
        var doc = MapDocument.Open(EnhancedPath);
        Assert.Null(doc.Map.CompatibilityWarning);
        Assert.Equal(layers.Count, doc.Map.layers.Length);
        Assert.Contains(doc.Chests, c => c.Coordinates == new Point(75, 180) && c.Items[0].Name == "Future item");
        Assert.Equal(keepKnown, doc.Chests.Any(c => c.Coordinates == new Point(60, 180)));
        var options = new MapOutput.Options(1, 0, ["Future vault", "Future </script> flower"], 0, 1,
            [doc.Chests.Count - 1], doc.Map.chestFilter, Labels: true);
        doc.Export(MapPath, false, options);
        var bytes = PngChunks.Read(File.ReadAllBytes(MapPath), outer: true).metadata;
        Assert.Equal(2, bytes[0]);
        Assert.Equal("3.0.1", JsonNode.Parse(bytes.AsSpan(1))!["minimumAppVersion"]!.GetValue<string>());
        var copy = EnhancedPng.Load(MapPath);
        Assert.Null(copy.CompatibilityWarning);
        using var rendered = EnhancedPng.Render(copy);
        using var decoded = new Bitmap(MapPath);
        EqualMapPixels(rendered, decoded);
        string html = Path.ChangeExtension(MapPath, ".html");
        doc.Export(html, false, options with { Format = 2 });
        string body = File.ReadAllText(html).Split("id=\"world\">")[1].Split("</script>")[0];
        foreach (var map in new[] { copy, JsonSerializer.Deserialize<InteractiveMap.Map>(body, InteractiveMap.JsonOptions)! })
        {
            Assert.Null(map.selectedChests);
            Assert.Null(map.chestFilter);
            Assert.Equal(2, map.layers.Length);
            Assert.Equal("Future vault", map.layers[0].name);
            Assert.Equal(75, Assert.Single(map.layers[0].markers).x);
            Assert.Equal("Future item", map.layers[^2].markers[0].items[0].name);
            var flower = map.layers[^1];
            Assert.True(flower.visible);
            Assert.Equal("Future </script> flower", flower.name);
            Assert.Equal("Plants & trees", flower.group);
            Assert.Null(flower.code);
            Assert.Equal(other["icon"]!.GetValue<string>(), Convert.ToBase64String(flower.icon));
            Assert.Equal(new InteractiveMap.Marker(150, 60, 7, "Bloom", footprint: new(3, 2)), Assert.Single(flower.markers));
        }
        json["selectedChests"] = JsonNode.Parse("[[75,180],[76,180]]");
        ReplaceMetadata(2, json.ToJsonString());
        Assert.Throws<InvalidDataException>(() => EnhancedPng.Load(EnhancedPath));
    }

    [Fact]
    public void CopiesRequireOnlyTheFeaturesThatSurviveTheMarkerSelection()
    {
        var json = CreateMetadata();
        var layers = json["layers"]!.AsArray();
        var future = layers.Single(l => l!["name"]!.GetValue<string>() == "Spawn")!.DeepClone();
        future["name"] = "Pins";
        future["group"] = "Pins";
        future["visible"] = false;
        future.AsObject().Remove("icon");
        layers.Add(future);
        json["pins"] = JsonNode.Parse("""[{"name":"Camp","x":60,"y":90}]""");
        json["minimumAppVersion"] = "3.1.0";
        ReplaceMetadata(3, json.ToJsonString());
        var doc = MapDocument.Open(EnhancedPath);
        Assert.Null(doc.Map.CompatibilityWarning);
        var options = new MapOutput.Options(1, 0, ["Pins"], 0, 1, null, null);
        void Check(MapOutput.Options choice, string? minimum, params string[] names)
        {
            doc.Export(MapPath, true, choice);
            var bytes = PngChunks.Read(File.ReadAllBytes(MapPath), outer: true).metadata;
            Assert.Equal(minimum == "3.1.0" ? 3 : 2, bytes[0]);
            var metadata = JsonNode.Parse(bytes.AsSpan(1))!.AsObject();
            Assert.Equal(minimum != null, metadata.ContainsKey("minimumAppVersion"));
            Assert.Equal(minimum, metadata["minimumAppVersion"]?.GetValue<string>());
            var copy = EnhancedPng.Load(MapPath);
            Assert.Null(copy.CompatibilityWarning);
            Assert.Equal(names, copy.layers.Select(l => l.name));
            if (minimum == "3.1.0") Assert.Equal("Camp", Assert.Single(copy.pins).name);
            else Assert.Null(copy.pins);
            if (names.Contains("Pins"))
                Assert.Equal(doc.Map.layers[^1].icon, copy.layers.Single(l => l.name == "Pins").icon);
        }
        Check(options, "3.0.1", "Pins");
        Check(options with { Layers = [MapOutput.PinsLayer] }, "3.1.0");
        Check(options with { Layers = ["Spawn"] }, null, "Spawn");
        Check(options with { Scope = MapOutput.MarkerScope.None }, null);
        Check(options with { Scope = MapOutput.MarkerScope.All }, "3.1.0", doc.Map.layers.Select(l => l.name).ToArray());
    }

    [Fact]
    public void OnlyMissingUnfamiliarArtworkGetsAPlaceholder()
    {
        var json = CreateMetadata();
        var layer = json["layers"]![0]!.AsObject();
        layer.Remove("icon");
        ReplaceMetadata(2, json.ToJsonString());
        Assert.Throws<InvalidDataException>(() => EnhancedPng.Load(EnhancedPath));
        layer["name"] = "New type";
        ReplaceMetadata(2, json.ToJsonString());
        var map = EnhancedPng.Load(EnhancedPath);
        Assert.Null(map.CompatibilityWarning);
        Assert.Equal(new Size(16, 16), PngChunks.Read(map.layers[0].icon, icon: true).size);
        using var rendered = EnhancedPng.Render(map);
        EnhancedPng.Save(MapPath, map, rendered);
        Assert.Equal(map.layers[0].icon, EnhancedPng.Load(MapPath).layers[0].icon);
        foreach (var invalid in new[] { "", "AAAA", "not base64" })
        {
            layer["icon"] = invalid;
            ReplaceMetadata(2, json.ToJsonString());
            Assert.Throws<InvalidDataException>(() => EnhancedPng.Load(EnhancedPath));
        }
    }

    [Theory]
    [InlineData(3, null, "latest version")]
    [InlineData(3, "3.0.1", "latest version")]
    [InlineData(3, "3.1.0", "latest version")]
    [InlineData(3, "3.12.0", "MoreTerra 3.12.0 or later")]
    [InlineData(2, "4.0.0", "MoreTerra 4.0.0 or later")]
    public void OnlySkippedFeaturesNeedAnUpgradeAndCopiesRecomputeTheMinimum(byte version, string? minimum, string expected)
    {
        var json = CreateMetadata();
        if (minimum != null) json["minimumAppVersion"] = minimum;
        if (version == 3) json["pins"] = JsonNode.Parse("""[{"name":"Lookout","x":60,"y":90}]""");
        json["future"] = true;
        json["layers"]![0]!["name"] = "New type";
        ReplaceMetadata(version, json.ToJsonString());
        var map = EnhancedPng.Load(EnhancedPath);
        Assert.Contains(expected, map.CompatibilityWarning);
        Assert.Contains("copies", map.CompatibilityWarning);
        Assert.Contains("original", map.CompatibilityWarning);
        using var rendered = EnhancedPng.Render(map);
        EnhancedPng.Save(MapPath, map, rendered);
        var bytes = PngChunks.Read(File.ReadAllBytes(MapPath), outer: true).metadata;
        var copy = JsonNode.Parse(bytes.AsSpan(1))!.AsObject();
        Assert.Equal(version == 3 ? "3.1.0" : "3.0.1", copy["minimumAppVersion"]!.GetValue<string>());
        Assert.Equal(version == 3, copy.ContainsKey("pins"));
        Assert.False(copy.ContainsKey("future"));
        Assert.Null(EnhancedPng.Load(MapPath).CompatibilityWarning);
    }

    [Fact]
    public void ExtensionsDoNotRelaxVersionStructureIntegrityOrLimits()
    {
        var json = CreateMetadata();
        json["future"] = true;
        void Reject(byte version, string payload)
        {
            ReplaceMetadata(version, payload);
            Assert.Throws<InvalidDataException>(() => EnhancedPng.Load(EnhancedPath));
        }
        string valid = json.ToJsonString();
        ReplaceMetadata(2, valid);
        Assert.Contains("latest version", EnhancedPng.Load(EnhancedPath).CompatibilityWarning);
        foreach (var invalid in new[] { "null", "3", "\"3.1\"", "\"3.1.0.0\"", "\"03.1.0\"", "\"<b>3.1.0</b>\"", "\"3.65536.0\"" })
            Reject(2, "{\"minimumAppVersion\":" + invalid + "," + valid[1..]);
        Reject(4, valid);
        Reject(3, valid);
        Reject(2, """{"future":1,""" + valid[1..]);
        Reject(2, """{"width":1,""" + valid[1..]);
        Reject(2, """{"pins":[{"name":"Pin","x":50,"y":50}],""" + valid[1..]);
        Reject(3, """{"pins":[{"name":"Pin","x":-1,"y":50}],""" + valid[1..]);
        Reject(3, """{"pins":[],""" + valid[1..]);
        var layer = json["layers"]!.AsArray().First(l => l!["group"]!.GetValue<string>() != "Containers")!;
        layer["group"] = "Wrong group";
        Reject(2, json.ToJsonString());
        layer["name"] = "Future marker";
        var future = layer.DeepClone();
        layer["icon"] = "AAAA";
        Reject(2, json.ToJsonString());
        json = JsonNode.Parse(valid)!.AsObject();
        json["layers"]![0]!["markers"]![0]!.AsObject().Remove("x");
        Reject(2, json.ToJsonString());
        json["layers"] = new JsonArray(Enumerable.Range(0, 257).Select(i =>
        {
            var extra = future.DeepClone();
            extra["name"] = $"Future {i}";
            return extra;
        }).ToArray());
        Reject(2, json.ToJsonString());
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
        var selection = new MapOutput.Options(1, 0, layers, 0, 1, [saved.Chests.ToList().IndexOf(chests[1])], null, Labels: true);
        var path = Path.ChangeExtension(MapPath, ".selection.png");
        saved.Export(path, false, selection);
        var result = MapDocument.Open(path);
        Assert.Equal(100, Assert.Single(result.Chests).Coordinates.X);
        Assert.Null(result.Map.selectedChests);
        Assert.True(result.Map.labels);
        using var terrain = EnhancedPng.CopyTerrain(result.Map);
        using var marked = EnhancedPng.Render(result.Map);
        Assert.Equal(terrain.GetPixel(37, 157), marked.GetPixel(37, 157));
        Assert.Equal(ResourceManager.Instance.GetMarker(chests[1].Marker).GetPixel(8, 8).ToArgb(),
            marked.GetPixel(77, 157).ToArgb());
        string list = Path.ChangeExtension(MapPath, ".txt");
        saved.ExportList(list, "txt", [saved.Chests.ToList().IndexOf(chests[0])]);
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
        Assert.Null(map.chestFilter);
        Assert.DoesNotContain(map.layers, l => l.name == "Gold");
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
    public void HiddenUnknownChestsAndCroppedMarkersAreNotStored()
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
        using var enhanced = Prepare().CreateEnhancedPNG(EnhancedPath, null);
        var map = EnhancedPng.Load(EnhancedPath);
        Assert.DoesNotContain(map.layers, l => l.group == "Containers");
        Assert.DoesNotContain(map.layers.SelectMany(l => l.markers), m => m.clipped.HasValue);
        Assert.DoesNotContain("Outside", Encoding.UTF8.GetString(File.ReadAllBytes(EnhancedPath)));
        using var reopened = EnhancedPng.Render(map);
        EqualPixels(enhanced, reopened);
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
