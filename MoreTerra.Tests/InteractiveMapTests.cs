using System.Text.Json;

namespace MoreTerra.Tests;

public sealed class InteractiveMapTests : AppTest
{
    private JsonElement Export(Action<WorldMapper>? prepare = null)
    {
        var mapper = new WorldMapper();
        mapper.Initialize();
        mapper.OpenWorld();
        mapper.ProcessWorld(WorldPath, null);
        prepare?.Invoke(mapper);
        string path = Path.ChangeExtension(MapPath, ".html");
        using var preview = mapper.CreateInteractiveMap(path, null);
        string html = File.ReadAllText(path);
        Assert.DoesNotContain(Temp.FullName, html);
        Assert.DoesNotContain(Path.GetFileName(WorldPath), html);
        const string start = "<script type=\"application/json\" id=\"world\">";
        int offset = html.IndexOf(start, StringComparison.Ordinal) + start.Length;
        int end = html.IndexOf("</script>", offset, StringComparison.Ordinal);
        return JsonSerializer.Deserialize<JsonElement>(html.AsSpan(offset, end - offset));
    }

    [Fact]
    public void CroppedTerrainHasNoOverlaysAndMarkersUseWorldCoordinatesEvenWhenHidden()
    {
        WorldFixture.Write(WorldPath);
        Settings.CropImageUsing = 1;
        Settings.MarkerVisible("Heart", false);
        Settings.MarkerVisible("Spawn", false);
        Settings.FilterChests = true;
        Settings.FilterItem("Copper Ore", true);
        var map = Export();
        Assert.Equal(24, map.GetProperty("crop").GetInt32());
        Assert.Equal(480, map.GetProperty("width").GetInt32());
        Assert.Equal(90, map.GetProperty("surface").GetDouble());
        using var bytes = new MemoryStream(map.GetProperty("terrain").GetBytesFromBase64());
        using var image = new Bitmap(bytes);
        Assert.Equal(new Size(431, 371), image.Size);
        int Pixel(int x, int y) => image.GetPixel(x - 24, y - 24).ToArgb() & 0xffffff;
        Assert.Equal(0x093DBF, Pixel(61, 121));
        Assert.Equal(0xAE1845, Pixel(101, 121));
        Assert.Equal(0x7B98FE, Pixel(60, 60));
        Assert.Equal(0x7B98FE, Pixel(140, 60));

        var layers = map.GetProperty("layers").EnumerateArray().ToDictionary(l => l.GetProperty("name").GetString()!);
        JsonElement First(string name) => layers[name].GetProperty("markers")[0];
        Assert.False(layers["Heart"].GetProperty("visible").GetBoolean());
        Assert.Equal(2, layers["Heart"].GetProperty("markers").GetArrayLength());
        Assert.Equal(61, First("Heart").GetProperty("x").GetInt32());
        Assert.Equal(121, First("Heart").GetProperty("y").GetInt32());
        var heart = First("Heart").GetProperty("footprint");
        Assert.Equal(2, heart.GetProperty("w").GetInt32());
        Assert.Equal(2, heart.GetProperty("h").GetInt32());
        Assert.False(heart.GetProperty("topLeft").GetBoolean());
        Assert.True(First("Crystal Chest").GetProperty("footprint").GetProperty("topLeft").GetBoolean());
        Assert.False(First("Gold").TryGetProperty("footprint", out _));
        Assert.Equal(9, First("Gold").GetProperty("count").GetInt32());
        Assert.Equal("Brian", First("Guide").GetProperty("label").GetString());
        Assert.Equal(60, First("Guide").GetProperty("x").GetInt32());
        Assert.False(layers["Spawn"].GetProperty("visible").GetBoolean());
        Assert.Equal(140, First("Spawn").GetProperty("x").GetInt32());
        Assert.Equal("Life Crystal", First("Crystal Chest").GetProperty("items")[2].GetProperty("name").GetString());
        Assert.Equal(5, First("Chest").GetProperty("items")[0].GetProperty("count").GetInt32());
        Assert.Equal("Gold Ore", First("Chest").GetProperty("items")[2].GetProperty("name").GetString());
    }

    [Fact]
    public void HtmlKeepsDresserOriginsFootprintsAndEmptyInventories()
    {
        WorldFixture.Write(WorldPath, 329, 7, 9, dressers: true);
        Settings.MarkerVisible("Obsidian Dresser", false);
        var layers = Export().GetProperty("layers").EnumerateArray().ToDictionary(l => l.GetProperty("name").GetString()!);
        Assert.Equal("DPD", layers["Pink Dungeon Dresser"].GetProperty("code").GetString());
        Assert.False(layers["Obsidian Dresser"].GetProperty("visible").GetBoolean());
        foreach (var (name, x, count) in new[] { ("Pink Dungeon Dresser", 60, 3), ("Obsidian Dresser", 100, 0) })
        {
            var marker = Assert.Single(layers[name].GetProperty("markers").EnumerateArray());
            Assert.Equal(x, marker.GetProperty("x").GetInt32());
            Assert.Equal(180, marker.GetProperty("y").GetInt32());
            var footprint = marker.GetProperty("footprint");
            Assert.Equal(3, footprint.GetProperty("w").GetInt32());
            Assert.Equal(2, footprint.GetProperty("h").GetInt32());
            Assert.True(footprint.GetProperty("topLeft").GetBoolean());
            Assert.Equal(count, marker.GetProperty("items").GetArrayLength());
        }
    }

    [Fact]
    public void ClassicHtmlPreservesChestSelectionWithoutExportingUnrelatedFilterNames()
    {
        WorldFixture.Write(WorldPath);
        Settings.FilterChests = true;
        Settings.FilterItem("Life Crystal", true);
        Settings.FilterItem("Not in this world", true);
        var map = Export();
        Assert.Equal("Life Crystal", Assert.Single(map.GetProperty("chestFilter").EnumerateArray()).GetString());
        Assert.Contains("Not in this world", Settings.FilterItemStates);

        Settings.FilterItem("Life Crystal", false);
        Assert.Empty(Export().GetProperty("chestFilter").EnumerateArray());
        Settings.FilterChests = false;
        Assert.False(Export().TryGetProperty("chestFilter", out _));
    }

    [Fact]
    public void CroppedSpawnIsNotANavigationTarget()
    {
        WorldFixture.Write(WorldPath);
        Settings.CropImageUsing = 1;
        var map = Export(mapper => mapper.World.Header = mapper.World.Header with { SpawnPoint = new Point(23, 60) });
        Assert.DoesNotContain(map.GetProperty("layers").EnumerateArray(),
            layer => layer.GetProperty("name").GetString() == "Spawn");
    }

    [Fact]
    public void WorldTextRoundTripsInsideOneInertJsonBlockAndEmptyChestsAreClickable()
    {
        const string text = "</script><script>alert(\"x & y\")</script>\n'雪'";
        WorldFixture.Write(WorldPath, worldName: text);
        var map = Export(mapper =>
        {
            mapper.Chests[0].Name = text;
            mapper.Chests[0].Items.Clear();
            mapper.World.Signs[0].Text = text;
        });
        Assert.Equal(text, map.GetProperty("name").GetString());
        var markers = map.GetProperty("layers").EnumerateArray()
            .SelectMany(l => l.GetProperty("markers").EnumerateArray())
            .Where(m => m.TryGetProperty("label", out var label) && label.GetString() == text).ToList();
        Assert.Equal(2, markers.Count);
        Assert.Empty(Assert.Single(markers, m => m.TryGetProperty("items", out _)).GetProperty("items").EnumerateArray());
    }
}
