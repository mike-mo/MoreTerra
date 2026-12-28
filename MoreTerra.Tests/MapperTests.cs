using System.Text.Json;
using MoreTerra.Structures;

namespace MoreTerra.Tests;

public sealed class MapperTests : AppTest
{
    private Bitmap Render(params string[] markers)
    {
        foreach (string key in Settings.MarkerStates.Keys)
            Settings.MarkerVisible(key, markers.Contains(key));
        return RenderCurrentPreset();
    }

    private Bitmap RenderCurrentPreset()
    {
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
        if (type.HasValue) Assert.NotNull(art);
        for (int i = 0; i < 16; i++)
        for (int j = 0; j < 16; j++)
        {
            int px = x - 8 + i, py = y - 8 + j;
            var expected = art?.GetPixel(i, j) is { A: 255 } color ? color : plain.GetPixel(px, py);
            Pixel(marked, px, py, expected.ToArgb() & 0xffffff);
        }
    }

    [Fact]
    public void ExposedAndLooseGemsUseTheirOwnMarkers()
    {
        CheckFrames([
            (178, 0, 18, 67, MarkerType.Amethyst),
            (178, 18, 0, 66, MarkerType.Topaz),
            (178, 36, 0, 63, MarkerType.Sapphire),
            (178, 54, 0, 65, MarkerType.Emerald),
            (178, 72, 0, 64, MarkerType.Ruby),
            (178, 90, 0, 68, MarkerType.Diamond),
            (178, 108, 0, 178, MarkerType.Amber),
            (185, 684, 18, 67, MarkerType.Amethyst),
            (185, 720, 18, 66, MarkerType.Topaz),
            (185, 756, 18, 63, MarkerType.Sapphire),
            (185, 792, 18, 65, MarkerType.Emerald),
            (185, 828, 18, 64, MarkerType.Ruby),
            (185, 864, 18, 68, MarkerType.Diamond),
            (185, 882, 18, 185, null),
            (185, 864, 0, 185, null),
            (185, 900, 18, 185, null)
        ]);
    }

    [Fact]
    public void OnlyCacheAndSwordAnchorsMarkDebris()
    {
        CheckFrames([
            (185, 576, 18, 754, MarkerType.CopperCache),
            (185, 612, 18, 755, MarkerType.SilverCache),
            (185, 648, 18, 756, MarkerType.GoldCache),
            (186, 864, 0, 754, MarkerType.CopperCache),
            (186, 918, 0, 754, MarkerType.CopperCache),
            (186, 972, 0, 755, MarkerType.SilverCache),
            (186, 1026, 0, 755, MarkerType.SilverCache),
            (186, 1080, 0, 756, MarkerType.GoldCache),
            (186, 1134, 0, 756, MarkerType.GoldCache),
            (186, 1152, 0, 186, null),
            (186, 1134, 18, 186, null),
            (186, 1188, 0, 186, null),
            (187, 918, 0, 757, MarkerType.EnchantedSword),
            (187, 864, 0, 187, null),
            (187, 936, 0, 187, null),
            (187, 918, 18, 187, null)
        ]);
    }

    private void CheckFrames((int Tile, int FrameX, int FrameY, int ExpectedTile, MarkerType? Marker)[] cases)
    {
        // Separate the individual frame samples so their marker cells cannot overlap.
        var samples = cases.Select((c, i) => (X: 24 * (i + 1), c.Tile, c.FrameX, c.FrameY)).ToArray();
        WorldFixture.Write(WorldPath, samples: samples);
        var tiles = new World().ReadAndProcessWorld(WorldPath, null);
        using var plain = Render();
        using var marked = Render("Amethyst", "Topaz", "Sapphire", "Emerald", "Ruby", "Diamond",
            "Amber", "Copper Cache", "Silver Cache", "Gold Cache", "Enchanted Sword");
        for (int i = 0; i < cases.Length; i++)
        {
            Assert.Equal(cases[i].ExpectedTile, tiles[samples[i].X, 320]);
            Marker(plain, marked, samples[i].X, 320, cases[i].Marker);
        }
    }

    [Theory]
    [InlineData(13, ChestType.LockedDesertChest, MarkerType.LockedDesertChest, 2, ChestType.LockedGoldChest, MarkerType.LockedGoldChest)]
    [InlineData(37, ChestType.BoulderChest, MarkerType.BoulderChest, 51, ChestType.MarbleChest, MarkerType.MarbleChest)]
    [InlineData(38, ChestType.Chest, MarkerType.Chest, 52, ChestType.Chest, MarkerType.Chest)]
    public void ChestSheetsUseSeparateStyleRanges(int first, ChestType firstType, MarkerType firstMarker,
        int second, ChestType secondType, MarkerType secondMarker)
    {
        WorldFixture.Write(WorldPath, firstStyle: first, secondStyle: second);
        var world = new World();
        world.ReadAndProcessWorld(WorldPath, null);
        Assert.Equal(2, world.ChestTypeList.Count);
        Assert.Equal([firstType, secondType], world.Chests.Select(c => c.Type));
        using var plain = Render();
        using var marked = Render("Chest", "Locked Desert Chest", "Locked Gold Chest", "Boulder Chest", "Marble Chest");
        Marker(plain, marked, 60, 180, firstMarker);
        Marker(plain, marked, 100, 180, secondMarker);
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
        Assert.Equal(new Size(480 - removed, 420 - removed + (crop == 2 ? 54 : 34)), marked.Size);
        Pixel(plain, 60 - offset, 120 - offset, 0x093DBF);
        Pixel(plain, 100 - offset, 120 - offset, 0xAE1845);
        Pixel(plain, 140 - offset, 121 - offset, 0xB9A417);
        Pixel(plain, 60 - offset, 60 - offset, 0x7B98FE);
        if (crop == 1) Pixel(marked, 0, 0, 0x976B4B);
        if (version >= 269)
        {
            Pixel(marked, 70 - offset, 250 - offset, 0xEA7744);
            Pixel(marked, 70 - offset, 251 - offset, 0x59555C);
            Pixel(marked, 70 - offset, 252 - offset, 0xC3A2EF);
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
    public void SwitchingPresetsRestoresChestFiltersAndMarkerSelection()
    {
        WorldFixture.Write(WorldPath);
        using var plain = Render();
        Settings.MarkerVisible("Chest", true);
        Settings.MarkerVisible("Crystal Chest", true);
        Settings.FilterChests = true;
        Settings.FilterItem("Life Crystal", true);
        Assert.True(Settings.AddNewSettings("Ore"));
        Settings.CurrentSettings = 1;
        Settings.FilterItem("Life Crystal", false);
        Settings.FilterItem("Copper Ore", true);
        Settings.FilterItem("Gold Ore", true);
        using var ore = RenderCurrentPreset();
        Marker(plain, ore, 60, 180, null);
        Marker(plain, ore, 100, 180, MarkerType.Chest);

        Settings.FilterItem("Life Crystal", true);
        Settings.MarkerVisible("Crystal Chest", false);
        using var hidden = RenderCurrentPreset();
        Marker(plain, hidden, 60, 180, null);
        Marker(plain, hidden, 100, 180, MarkerType.Chest);

        Settings.CurrentSettings = 0;
        using var original = RenderCurrentPreset();
        Marker(plain, original, 60, 180, MarkerType.CrystalChest);
        Marker(plain, original, 100, 180, null);
    }

    [Fact]
    public void DresserStylesUseTheCorrectContainerIconsAndOnlyTopLeftFrames()
    {
        string[] styles = [
            "", "Ebonwood", "Rich Mahogany", "Pearlwood", "Shadewood", "Blue Dungeon", "Green Dungeon",
            "Pink Dungeon", "Golden", "Obsidian", "Bone", "Cactus", "Spooky", "Skyware", "Honey", "Lihzahrd",
            "Palm Wood", "Mushroom", "Boreal Wood", "Slime", "Pumpkin", "Steampunk", "Glass", "Flesh", "Martian",
            "Meteorite", "Granite", "Marble", "Crystal", "Dynasty", "Frozen", "Living Wood", "Spider", "Lesion",
            "Solar", "Vortex", "Nebula", "Stardust", "Sandstone", "Bamboo", "Reef", "Balloon", "Ash Wood",
            "Aetherium", "Fallen Star", "Feywood", "Hallowed", "Gothic", "Demonite", "Crimtane", "Snow",
            "Flinx Fur", "Pine", "Easter", "Stone", "Jellyfish", "Harpy", "Cloud", "Duskware", "Librarian",
            "Spike", "Office", "Forbidden", "Aquarium", "Boulder", "Unknown"
        ];
        WorldFixture.Write(WorldPath, 329, 7, 65, dressers: true,
            samples: styles.Select((_, i) => (i + 200, 88, i * 54, 0)).ToArray());
        var world = new World();
        var tiles = world.ReadAndProcessWorld(WorldPath, null);
        Assert.Equal(styles.Length + 2, world.ChestTypeList.Count);
        Assert.Equal(88, tiles[62, 181]);
        Assert.Equal(ChestType.UnknownDresser, world.Chests[1].Type);
        var images = new HashSet<string>();
        for (int i = 0; i < styles.Length; i++)
        {
            string name = (styles[i] + " Dresser").TrimStart();
            var chest = new Chest { Type = world.ChestTypeList[new Point(200 + i, 320)] };
            var entry = Global.Instance.Info.MarkerSets["Containers"][(int)chest.Type];
            Assert.Equal(name, entry.name);
            Assert.Equal(entry.markerImage, chest.Marker.ToString());
            Assert.Equal(entry.markerImage, chest.Type.ToString());
            var icon = ResourceManager.Instance.GetMarker(chest.Marker);
            Assert.True(images.Add(Convert.ToBase64String(Utilities.InteractiveMap.Png(icon))), name);
        }
    }

    [Fact]
    public void ClassicDrawsDressersAtTheirCentersAndHonorsLayerAndItemFilters()
    {
        WorldFixture.Write(WorldPath, 329, 7, 9, dressers: true);
        using var plain = Render();
        using var both = Render("Pink Dungeon Dresser", "Obsidian Dresser");
        Marker(plain, both, 61, 181, MarkerType.PinkDungeonDresser);
        Marker(plain, both, 101, 181, MarkerType.ObsidianDresser);
        Settings.FilterChests = true;
        Settings.FilterItem("Life Crystal", true);
        using var filtered = Render("Pink Dungeon Dresser", "Obsidian Dresser");
        Marker(plain, filtered, 61, 181, MarkerType.PinkDungeonDresser);
        Marker(plain, filtered, 101, 181, null);
        using var disabled = Render("Obsidian Dresser");
        Marker(plain, disabled, 61, 181, null);
    }

    [Fact]
    public void EmbeddedMarkersMatchTheirSpriteSheetCells()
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
