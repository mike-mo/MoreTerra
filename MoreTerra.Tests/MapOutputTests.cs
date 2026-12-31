using System.Text;
using System.Text.Json;
using MoreTerra.Utilities;
using static MoreTerra.Utilities.InteractiveMap;

namespace MoreTerra.Tests;

public sealed class MapOutputTests : AppTest
{
    private WorldMapper Read()
    {
        WorldFixture.Write(WorldPath);
        var mapper = new WorldMapper();
        mapper.Initialize();
        mapper.OpenWorld();
        mapper.ProcessWorld(WorldPath, null);
        return mapper;
    }

    private static int InventoryAt(Map map, int x) => map.layers.SelectMany(l => l.markers)
        .Where(m => m.items != null).Select((m, i) => (m, i)).Single(entry => entry.m.x == x).i;

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void StandardPngMatchesTheExistingRenderer(int trim, bool filter)
    {
        Settings.CropImageUsing = trim;
        Settings.MarkerVisible("Gold", false);
        Settings.FilterChests = filter;
        Settings.FilterItem("Life Crystal", true);
        Settings.OfficialColors = true;
        var map = Read().CreateMapSnapshot();
        using var expected = Read().CreatePreviewPNG(Path.ChangeExtension(MapPath, ".expected.png"), null);
        string[] visible = map.layers.Where(l => l.visible).Select(l => l.name).ToArray();
        MapOutput.Write(MapPath, map, false, new(0, trim, visible, 0, 1, null, map.chestFilter));
        using var actual = new Bitmap(MapPath);
        EnhancedPngTests.EqualMapPixels(expected, actual);
        using var classic = new Bitmap(Path.ChangeExtension(MapPath, ".expected.png"));
        EnhancedPngTests.EqualPixels(classic, actual);
        Assert.Throws<InvalidDataException>(() => EnhancedPng.Load(MapPath));
    }

    [Fact]
    public void PinsFollowLayerVisibilityAndNeverMarkTheStoredTerrain()
    {
        var map = Read().CreateMapSnapshot();
        var pin = new SharedPin(228, 193, "Base </script><b>camp</b> & \"friends\"");
        var options = new MapOutput.Options(1, 2, [MapOutput.PinsLayer], 0, 1, null, null,
            PersonalPins: [pin, new(40, 193, "Left edge"), new(438, 193, "Right edge")]);
        MapOutput.Write(MapPath, map, false, options);
        var saved = MapDocument.Open(MapPath);
        Assert.Equal(pin, Assert.Single(saved.Map.pins));
        using var terrain = EnhancedPng.CopyTerrain(saved.Map);
        using var marked = new Bitmap(MapPath);
        int x = pin.x - saved.Map.crop, y = pin.y - saved.Map.crop;
        Assert.NotEqual(terrain.GetPixel(x, y), marked.GetPixel(x, y));
        using var rendered = EnhancedPng.Render(saved.Map);
        EnhancedPngTests.EqualMapPixels(rendered, marked);

        var flat = Path.ChangeExtension(MapPath, ".flat.png");
        MapOutput.Write(flat, map, false, options with { Format = 0 });
        using var png = new Bitmap(flat);
        EnhancedPngTests.EqualPixels(marked, png);
        Assert.DoesNotContain("Base", Encoding.UTF8.GetString(File.ReadAllBytes(flat)));
        Assert.Throws<InvalidDataException>(() => EnhancedPng.Load(flat));

        var local = new SharedPin(222, 110, "Local only");
        var copy = new MapOutput.Options(1, 0, [], 0, 1, null, null, PersonalPins: [local]);
        foreach (int format in new[] { 0, 1, 2 })
        {
            var path = Path.ChangeExtension(MapPath, format == 2 ? ".html" : $".{format}.png");
            saved.Export(path, false, copy with { Format = format });
            var text = Encoding.UTF8.GetString(File.ReadAllBytes(path));
            Assert.DoesNotContain("Local only", text);
            Assert.DoesNotContain("Base ", text);
            Assert.DoesNotContain("\"pins\":", text);
            if (format == 2) continue;
            using var image = new Bitmap(path);
            EnhancedPngTests.EqualMapPixels(terrain, image);
            if (format == 1) Assert.Null(EnhancedPng.Load(path).pins);
        }
        var html = Path.ChangeExtension(MapPath, ".shared.html");
        saved.Export(html, false, copy with { Format = 2, Scope = MapOutput.MarkerScope.All });
        var page = File.ReadAllText(html);
        Assert.DoesNotContain("</script><b>camp", page);
        var json = page.Split("id=\"world\">")[1].Split("</script>")[0];
        Assert.Equal([pin, local], JsonSerializer.Deserialize<Map>(json, JsonOptions)!.pins);
        Assert.Equal(pin, Assert.Single(saved.Map.pins));

        var trimmed = Path.ChangeExtension(MapPath, ".trimmed.html");
        MapOutput.Write(trimmed, map, false, options with { Format = 2 });
        var trimmedJson = File.ReadAllText(trimmed).Split("id=\"world\">")[1].Split("</script>")[0];
        Assert.Equal(pin, Assert.Single(JsonSerializer.Deserialize<Map>(trimmedJson, JsonOptions)!.pins));
    }

    [Fact]
    public void WholeMapPinFitsEvenWhenTerrainIsNarrowerThanTheIcon()
    {
        using var terrain = new Bitmap(8, 32, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        var pin = new SharedPin(7, 0, "Corner");
        var map = new Map("Narrow", 8, 32, 12, 0, [], terrain: Png(terrain)) { pins = [pin] };
        var options = new MapOutput.Options(1, 0, [MapOutput.PinsLayer], 0, 1, null, null);
        MapOutput.Write(MapPath, map, true, options);
        Assert.Equal(pin, Assert.Single(EnhancedPng.Load(MapPath).pins));
        using var marked = new Bitmap(MapPath);
        Assert.Contains(Enumerable.Range(0, 8), x => marked.GetPixel(x, 0).ToArgb() != Color.Black.ToArgb());
        for (int y = 8; y < 32; y++)
        for (int x = 0; x < 8; x++)
            Assert.Equal(Color.Black.ToArgb(), marked.GetPixel(x, y).ToArgb());
    }

    [Fact]
    public void PinLimitsAndNamesApplyOnlyToIncludedRecords()
    {
        var map = Read().CreateMapSnapshot() with
        {
            pins = Enumerable.Repeat(new SharedPin(1, 1, "Border"), 10000).ToArray()
        };
        var options = new MapOutput.Options(1, 1, [MapOutput.PinsLayer], 0, 1, null, null,
            PersonalPins: [new(50, 50, "Camp"), new(3, 3, "Old\tname")]);
        Assert.Throws<InvalidDataException>(() => MapOutput.Write(MapPath, map, false, options with { Trim = 0 }));
        MapOutput.Write(MapPath, map, false, options);
        Assert.Equal("Camp", Assert.Single(EnhancedPng.Load(MapPath).pins).name);
        var invalid = map with { pins = [new(50, 50, "Old\tname")] };
        Assert.Contains("tabs", Assert.Throws<InvalidDataException>(() =>
            MapOutput.ForSharing(invalid, MapOutput.MarkerScope.All)).Message);
    }

    [Fact]
    public void PinDataMustFitTheMapAndNameLimits()
    {
        var map = Read().CreateMapSnapshot();
        using var image = EnhancedPng.CopyTerrain(map);
        foreach (var pin in new SharedPin[] { new(-1, 90, "Outside"), new(3, 5, " "), new(3, 5, "A\0B"), new(3, 5, new string('x', 81)) })
            Assert.Throws<InvalidDataException>(() => EnhancedPng.Save(MapPath, map with { pins = [pin] }, image));
        Assert.False(File.Exists(MapPath));
    }

    [Fact]
    public void ViewExportPreservesCanvasPixelsAboveTheStripAndNeverReplacesTheSource()
    {
        WorldFixture.Write(WorldPath);
        var world = MapDocument.Open(WorldPath);
        world.Export(MapPath, false, new(1, 1, ["Chest"], 0, 1, null, null));
        var saved = MapDocument.Open(MapPath);
        using var canvas = new Bitmap(413, 227);
        canvas.SetPixel(117, 83, Color.Gold);
        var options = new MapOutput.Options(0, 0, [], 0, 1, null, null, CurrentView: Png(canvas));
        var path = Path.ChangeExtension(MapPath, ".view.png");
        Assert.Throws<IOException>(() => saved.Destination(MapPath, 0));
        Assert.Throws<InvalidDataException>(() => saved.Export(path, false, options with { Format = 1 }));
        Assert.Throws<InvalidDataException>(() => saved.Export(path, false, options with { Trim = 1 }));
        saved.Export(path, false, options);
        using var result = new Bitmap(path);
        EnhancedPngTests.EqualMapPixels(canvas, result);
        Assert.Throws<InvalidDataException>(() => EnhancedPng.Load(path));
    }

    [Fact]
    public void DesktopUsesTerrariaColorsWithoutChangingClassicOrRecoloringASavedImage()
    {
        Settings.OfficialColors = false;
        Settings.CropImageUsing = 0;
        using var legacy = Read().CreateEnhancedPNG(MapPath, null);
        var saved = MapDocument.Open(MapPath);
        var world = MapDocument.Open(WorldPath);
        using var terrain = EnhancedPng.CopyTerrain(world.Map);
        using var original = EnhancedPng.CopyTerrain(saved.Map);
        // The fixture contains dirt at (24, 24), with different colors in the two palettes.
        Assert.Equal(Color.FromArgb(0x97, 0x6b, 0x4b), terrain.GetPixel(24, 24));
        Assert.Equal(Color.FromArgb(0xaf, 0x83, 0x65), original.GetPixel(24, 24));
        Assert.False(Settings.OfficialColors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void TerrainTreatmentsUseTheOriginalSnapshotAndExportBeforeMarkers(int tint)
    {
        WorldFixture.Write(WorldPath);
        var source = MapDocument.Open(WorldPath);
        var treated = source.WithTerrain(2).WithTerrain(tint);
        Assert.Equal(source.WithTerrain(tint).Map.terrain, treated.Map.terrain);
        Assert.Equal(source.Map.terrain, treated.WithTerrain(0).Map.terrain);
        using var terrain = EnhancedPng.CopyTerrain(treated.Map);
        var dirt = terrain.GetPixel(24, 24);
        Assert.NotEqual(Color.FromArgb(0x97, 0x6b, 0x4b), dirt);
        if (tint == 3) Assert.True(dirt.R == dirt.G && dirt.G == dirt.B);
        else Assert.True(dirt.R > dirt.G && dirt.G > dirt.B);

        var options = new MapOutput.Options(1, 0, ["Chest", "Crystal Chest"], 0, 1, null, null);
        treated.Export(MapPath, false, options);
        var reopened = MapDocument.Open(MapPath);
        Assert.Equal(treated.Map.terrain, reopened.Map.terrain);
        Assert.Throws<InvalidOperationException>(() => reopened.WithTerrain(0));
        var flat = Path.ChangeExtension(MapPath, ".flat.png");
        treated.Export(flat, false, options with { Format = 0 });
        using var marked = new Bitmap(MapPath);
        using var visible = new Bitmap(flat);
        EnhancedPngTests.EqualPixels(marked, visible);
        Assert.Equal(dirt, visible.GetPixel(24, 24));
        Assert.Contains(Enumerable.Range(52, 16).Select(x => visible.GetPixel(x, 180)), c => c.R != c.G);

        var html = Path.ChangeExtension(MapPath, ".html");
        treated.Export(html, false, options with { Format = 2 });
        var json = File.ReadAllText(html).Split("id=\"world\">")[1].Split("</script>")[0];
        Assert.Equal(treated.Map.terrain, JsonSerializer.Deserialize<Map>(json, JsonOptions)!.terrain);
    }

    [Theory]
    [InlineData(0, 8)]
    [InlineData(1, 10)]
    [InlineData(2, 12)]
    public void SelectionAndAppearanceSurviveReopeningWithoutChangingTerrain(int size, int side)
    {
        var map = Read().CreateMapSnapshot();
        using var icon = new Bitmap(10, 10);
        using (var graphics = Graphics.FromImage(icon)) graphics.Clear(Color.Red);
        map = map with
        {
            layers = map.layers.Select(l => l.group == "Containers" ? l with { icon = EnhancedPng.Icon(icon) } : l).ToArray()
        };
        var before = JsonSerializer.SerializeToUtf8Bytes(map, JsonOptions);
        MapOutput.Write(MapPath, map, false, new(1, 0, ["Crystal Chest", "Chest"], 100, size, [InventoryAt(map, 60)], null));
        Assert.Equal(before, JsonSerializer.SerializeToUtf8Bytes(map, JsonOptions));
        var reopened = EnhancedPng.Load(MapPath);
        Assert.Equal(100, reopened.dim);
        Assert.Equal(size, reopened.size);
        Assert.Null(reopened.selectedChests);
        Assert.Equal(map.terrain, reopened.terrain);
        Assert.Equal(60, Assert.Single(Assert.Single(reopened.layers).markers).x);
        using var visible = new Bitmap(MapPath);
        using var rendered = EnhancedPng.Render(reopened);
        EnhancedPngTests.EqualMapPixels(rendered, visible);
        Assert.Equal(side, Enumerable.Range(40, 40).Count(x => visible.GetPixel(x, 180).ToArgb() == Color.Red.ToArgb()));
        Assert.Equal(Color.Black.ToArgb(), visible.GetPixel(100, 180).ToArgb());
    }

    [Fact]
    public void TrimRedactsOutsideDataAndHtmlRetainsOnlyIncludedInventoryAndSavedBounds()
    {
        var mapper = Read();
        mapper.Chests[1].Coordinates = new Point(438, 180);
        mapper.Chests[1].Name = "Outside chest";
        mapper.Chests[1].Items[0].Name = "Outside item";
        mapper.World.Signs[0].Position = new Point(40, 300);
        mapper.World.Signs[0].Text = "Outside sign";
        var map = mapper.CreateMapSnapshot();
        var options = new MapOutput.Options(1, 2, ["Heart", "Crystal Chest"], 37, 2, [0, 1],
            ["Life Crystal", "Outside item"], Scope: MapOutput.MarkerScope.All);
        MapOutput.Write(MapPath, map, false, options);
        Assert.DoesNotContain("Outside", Encoding.UTF8.GetString(File.ReadAllBytes(MapPath)));
        var saved = EnhancedPng.Load(MapPath);
        string path = Path.ChangeExtension(MapPath, ".html");
        MapOutput.Write(path, saved, true, options with { Format = 2, Trim = 0, Items = saved.chestFilter });
        var html = File.ReadAllText(path);
        Assert.DoesNotContain("Outside", html);
        string json = html.Split("id=\"world\">")[1].Split("</script>")[0];
        var data = JsonSerializer.Deserialize<Map>(json, JsonOptions)!;
        Assert.Equal(41, data.crop);
        Assert.Equal(37, data.dim);
        Assert.Equal(2, data.size);
        Assert.Null(data.chestFilter);
        Assert.Null(data.selectedChests);
        var chest = Assert.Single(data.layers, l => l.group == "Containers");
        Assert.True(chest.visible);
        Assert.Contains(chest.markers[0].items, item => item.name == "Life Crystal");
        Assert.DoesNotContain(data.layers, l => l.name == "Sign");
        Assert.Equal(saved.terrain, data.terrain);
        using var terrain = EnhancedPng.CopyTerrain(data);
        Assert.Equal(new Size(397, 337), terrain.Size);
        using var original = EnhancedPng.CopyTerrain(map, new Rectangle(41, 41, 397, 337));
        EnhancedPngTests.EqualPixels(original, terrain);
    }

    [Fact]
    public void VisibleOmitsFilteredContentsAndHiddenTextFromWorldAndReopenedMap()
    {
        var mapper = Read();
        mapper.World.Signs[0].Text = "Hidden message";
        var map = mapper.CreateMapSnapshot();
        foreach (bool reopened in new[] { false, true })
        {
            var options = new MapOutput.Options(1, 0, ["Chest", "Crystal Chest"], 15, 1, [InventoryAt(map, 60)], null);
            string stem = Path.Combine(Temp.FullName, reopened ? "copy" : "world");
            string flat = stem + ".png", editable = stem + ".enhanced.png", html = stem + ".html";
            MapOutput.Write(flat, map, reopened, options with { Format = 0 });
            MapOutput.Write(editable, map, reopened, options);
            MapOutput.Write(html, map, reopened, options with { Format = 2 });
            using var visible = new Bitmap(flat);
            using var marked = new Bitmap(editable);
            EnhancedPngTests.EqualPixels(visible, marked);
            var bytes = File.ReadAllBytes(flat);
            Assert.Equal(-1, bytes.AsSpan().IndexOf("mtMP"u8));
            Assert.Equal(-1, bytes.AsSpan().IndexOf("mtTR"u8));
            var json = File.ReadAllText(html).Split("id=\"world\">")[1].Split("</script>")[0];
            map = EnhancedPng.Load(editable);
            foreach (var embedded in new[] { map, JsonSerializer.Deserialize<Map>(json, JsonOptions)! })
            {
                Assert.Null(embedded.selectedChests);
                Assert.Null(embedded.chestFilter);
                var included = Assert.Single(Assert.Single(embedded.layers).markers);
                Assert.Equal(60, included.x);
                Assert.Equal(3, included.items.Length);
                Assert.NotEmpty(embedded.terrain);
            }
        }
    }

    [Fact]
    public void VisibleExportsOnlyTheSelectedInventoryEvenWhenContainersShareATile()
    {
        var map = Read().CreateMapSnapshot();
        var chest = map.layers.Single(l => l.name == "Chest");
        var hidden = chest.markers[0] with { items = [new("Hidden item", 1)] };
        var vault = hidden with { items = [new("Petal", 8)] };
        map = map with
        {
            layers = [chest with { markers = [hidden] },
                chest with { name = "Moon Vault", markers = [hidden, vault] }]
        };
        MapOutput.Write(MapPath, map, false, new(1, 0, [], 0, 1, null, null, Scope: MapOutput.MarkerScope.All));
        var source = MapDocument.Open(MapPath);
        Assert.Equal(3, source.Chests.Count);
        var options = new MapOutput.Options(1, 0, ["Chest", "Moon Vault"], 0, 1, [2], null);
        string copy = Path.ChangeExtension(MapPath, ".copy.png"), html = Path.ChangeExtension(MapPath, ".html");
        source.Export(copy, false, options);
        source.Export(html, false, options with { Format = 2 });
        var json = File.ReadAllText(html).Split("id=\"world\">")[1].Split("</script>")[0];
        foreach (var saved in new[] { EnhancedPng.Load(copy), JsonSerializer.Deserialize<Map>(json, JsonOptions)! })
        {
            var layer = Assert.Single(saved.layers);
            Assert.Equal("Moon Vault", layer.name);
            Assert.Equal("Petal", Assert.Single(Assert.Single(layer.markers).items).name);
        }
        string list = Path.ChangeExtension(MapPath, ".txt");
        source.ExportList(list, "txt", [2]);
        Assert.Contains("Petal", File.ReadAllText(list));
        Assert.DoesNotContain("Hidden item", File.ReadAllText(list));
    }

    [Fact]
    public void AllRestoresHiddenAndEmptyContainersButNoneRemovesAllRecordsOnReexport()
    {
        var mapper = Read();
        mapper.Chests[1].Items.Clear();
        var map = mapper.CreateMapSnapshot() with { selectedChests = [], chestFilter = ["Stale"] };
        var options = new MapOutput.Options(1, 0, [], 0, 1, [], ["Stale"],
            Scope: MapOutput.MarkerScope.All, PersonalPins: [new(85, 110, "Home")]);
        MapOutput.Write(MapPath, map, true, options);
        var saved = EnhancedPng.Load(MapPath);
        Assert.Null(saved.chestFilter);
        Assert.All(saved.layers, l => Assert.True(l.visible));
        Assert.Contains(saved.layers, l => l.name == "Spawn");
        Assert.Empty(Assert.Single(saved.layers.Single(l => l.name == "Chest").markers).items);
        using var rendered = EnhancedPng.Render(saved);
        using var clean = EnhancedPng.CopyTerrain(saved);
        Assert.NotEqual(clean.GetPixel(100, 180), rendered.GetPixel(100, 180));
        foreach (int format in new[] { 1, 2 })
        {
            string file = Path.ChangeExtension(MapPath, format == 1 ? ".none.png" : ".html");
            MapOutput.Write(file, saved, true, options with { Format = format, Scope = MapOutput.MarkerScope.None,
                Layers = ["Spawn", MapOutput.PinsLayer, "Sign", "Chest"] });
            var none = format == 1 ? EnhancedPng.Load(file) : JsonSerializer.Deserialize<Map>(
                File.ReadAllText(file).Split("id=\"world\">")[1].Split("</script>")[0], JsonOptions)!;
            Assert.Empty(none.layers);
            Assert.Null(none.pins);
            Assert.Null(none.selectedChests);
            Assert.Null(none.chestFilter);
            Assert.Equal(map.terrain, none.terrain);
        }
    }

    [Fact]
    public void LayerKeysStayDistinctAcrossAllSupportedMarkers()
    {
        var names = Global.Instance.Info.Markers.Values.Select(m => m.name).Append(UnknownChest).Distinct().ToArray();
        var codes = names.Select(MarkerLabels.Code).ToArray();
        Assert.Contains("Amber", names);
        Assert.Equal(codes.Length, codes.Distinct().Count());
        Assert.All(codes, code => Assert.Matches("^[A-Z]{3}$", code));
        Assert.Equal("AMY", MarkerLabels.Code("Amethyst"));
        Assert.Equal("AMB", MarkerLabels.Code("Amber"));
    }

    [Fact]
    public void LabelsRenderOnlyOnSelectedMarkersAndRemainEditableAfterReopening()
    {
        var map = Read().CreateMapSnapshot();
        var options = new MapOutput.Options(1, 0, ["Crystal Chest"], 0, 1, [InventoryAt(map, 60)], null, Labels: true);
        MapOutput.Write(MapPath, map, false, options);
        var saved = EnhancedPng.Load(MapPath);
        Assert.True(saved.labels);
        Assert.Equal(map.terrain, saved.terrain);
        using var actual = new Bitmap(MapPath);
        using var rendered = EnhancedPng.Render(saved);
        EnhancedPngTests.EqualMapPixels(rendered, actual);
        using var unlabeled = EnhancedPng.Render(saved with { labels = false });
        Assert.NotEqual(Png(unlabeled), Png(rendered));
        using var empty = EnhancedPng.Render(saved with { selectedChests = [] });
        using var terrain = EnhancedPng.CopyTerrain(map);
        EnhancedPngTests.EqualPixels(terrain, empty);

        var flat = Path.ChangeExtension(MapPath, ".flat.png");
        options = options with { Chests = [InventoryAt(saved, 60)] };
        MapOutput.Write(flat, saved, true, options with { Format = 0 });
        using var flatImage = new Bitmap(flat);
        EnhancedPngTests.EqualPixels(actual, flatImage);
        var html = Path.ChangeExtension(MapPath, ".html");
        MapOutput.Write(html, saved, true, options with { Format = 2 });
        var body = File.ReadAllText(html).Split("id=\"world\">")[1].Split("</script>");
        var data = JsonSerializer.Deserialize<Map>(body[0], JsonOptions)!;
        Assert.True(data.labels);
        Assert.Contains("class MarkerLabels", body[1]);
        Assert.Equal(60, Assert.Single(Assert.Single(data.layers).markers).x);
    }

    [Fact]
    public void HtmlKeepsMarkerAndChestChoicesAndOnlyLinksOutOnRequest()
    {
        var map = Read().CreateMapSnapshot();
        string path = Path.ChangeExtension(MapPath, ".html");
        MapOutput.Write(path, map, false, new(2, 0, ["Crystal Chest", "Heart"], 0, 1, [InventoryAt(map, 60)], null));
        var html = File.ReadAllText(path);
        var parts = html.Split("id=\"world\">");
        var body = parts[1].Split("</script>");
        var data = JsonSerializer.Deserialize<Map>(body[0], JsonOptions)!;
        Assert.Null(data.selectedChests);
        Assert.Equal(["Crystal Chest", "Heart"], data.layers.Where(l => l.visible).Select(l => l.name).Order());
        Assert.DoesNotContain(data.layers, l => !l.visible);
        var template = parts[0] + body[1];
        Assert.Contains("default-src 'none'", template);
        Assert.Contains("<a href=\"https://github.com/mike-mo/MoreTerra/releases/latest\"", template);
        Assert.Contains("<a href=\"https://buymeacoffee.com/mikemo\" class=\"coffee\" target=\"_blank\" rel=\"noopener noreferrer\">Buy me a coffee</a>", template);
        Assert.DoesNotContain("/*COFFEE_STYLE*/", template);
        Assert.Contains("in the desktop app", template);
        Assert.DoesNotContain("(not HTML)", template);
        Assert.DoesNotMatch(@"type=['""]file['""]|FileReader|showOpenFilePicker", template);
        Assert.DoesNotMatch(@"(?:src|action)=""https?://", template);
        Assert.DoesNotContain("Use saved chest filter", template);
    }

    [Fact]
    public void OlderEnhancedPngUsesNativeIconsAndAnEmptySelectionHidesAllChests()
    {
        var map = Read().CreateMapSnapshot();
        using var original = EnhancedPng.Render(map);
        var image = Png(original);
        var legacy = new { map.name, map.width, map.height, map.surface, map.crop, map.layers, map.chestFilter };
        using (var stream = File.Create(MapPath))
        {
            stream.Write(image.AsSpan(..^12));
            PngChunks.Write(stream, "mtTR"u8, map.terrain);
            PngChunks.Write(stream, "mtMP"u8, [1, .. JsonSerializer.SerializeToUtf8Bytes(legacy, JsonOptions)]);
            stream.Write(image.AsSpan(^12..));
        }
        var saved = EnhancedPng.Load(MapPath);
        Assert.False(saved.labels);
        using var rendered = EnhancedPng.Render(saved);
        EnhancedPngTests.EqualPixels(original, rendered);

        string path = Path.ChangeExtension(MapPath, ".copy.png");
        MapOutput.Write(path, saved, true, new(1, 2, ["Chest", "Crystal Chest"], 0, 1, [], null));
        var copy = EnhancedPng.Load(path);
        Assert.Null(copy.selectedChests);
        Assert.Empty(copy.layers);
        using var hidden = new Bitmap(path);
        using var clean = EnhancedPng.CopyTerrain(map);
        EnhancedPngTests.EqualMapPixels(clean, hidden);
        string again = Path.ChangeExtension(MapPath, ".again.png");
        MapOutput.Write(again, copy, true, new(1, 0, [], 0, 1, [], null));
        using var repeated = new Bitmap(again);
        EnhancedPngTests.EqualPixels(hidden, repeated);
        Assert.Equal(map.terrain, EnhancedPng.Load(again).terrain);
    }

    [Theory]
    [InlineData(128)]
    [InlineData(336)]
    [InlineData(704)]
    public void LongDisplayNamesCannotOverwriteTheCreditOrTerrain(int width)
    {
        using var terrain = new Bitmap(width, 20);
        terrain.SetPixel(width - 1, 19, Color.OrangeRed);
        using var shortName = PngCredits.Append(terrain, "Vale");
        using var longName = PngCredits.Append(terrain, "Vale\n" + new string('W', 1000));
        EnhancedPngTests.EqualMapPixels(terrain, longName);
        Assert.NotEqual(Png(shortName), Png(longName));
        int right = width >= 420 ? width - 314 : width >= 220 ? width - 108 : 0;
        var credit = Rectangle.FromLTRB(right, terrain.Height + (right == 0 ? 29 : 0), width, longName.Height);
        using var first = shortName.Clone(credit, shortName.PixelFormat);
        using var second = longName.Clone(credit, longName.PixelFormat);
        EnhancedPngTests.EqualPixels(first, second);
        Assert.Contains(Enumerable.Range(0, second.Width).SelectMany(x =>
            Enumerable.Range(0, second.Height).Select(y => second.GetPixel(x, y))), c => c.R > 160);
    }

    [Fact]
    public void NoFormatOverwritesAnExistingDestination()
    {
        var map = Read().CreateMapSnapshot();
        File.WriteAllText(MapPath, "keep");
        foreach (int format in new[] { 0, 1, 2 })
        {
            Assert.Throws<IOException>(() => MapOutput.Write(MapPath, map, false, new(format, 0, [], 0, 1, null, null)));
            Assert.Equal("keep", File.ReadAllText(MapPath));
        }
    }
}
