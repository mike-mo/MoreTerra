using System.Xml.Linq;
using Microsoft.VisualBasic.FileIO;
using MoreTerra.Structures;
using MoreTerra.Utilities;

namespace MoreTerra.Tests;

public sealed class ReaderTests : AppTest
{
    [Theory]
    [InlineData(146)]
    [InlineData(156)]
    [InlineData(179)]
    [InlineData(188)]
    [InlineData(189)]
    [InlineData(190)]
    [InlineData(191)]
    [InlineData(230)]
    [InlineData(268)]
    [InlineData(269)]
    [InlineData(293)]
    [InlineData(294)]
    [InlineData(314)]
    [InlineData(315)]
    [InlineData(318)]
    [InlineData(329)]
    public void ReadsSectionedWorld(int version)
    {
        WorldFixture.Write(WorldPath, version);
        var world = new World();
        Assert.Equal("Fixture World", world.GetWorldName(WorldPath));
        var tiles = world.ReadAndProcessWorld(WorldPath, null);
        Assert.Equal(version, world.Header.ReleaseNumber);
        Assert.Equal(new Point(480, 420), world.Header.MaxTiles);
        Assert.Equal(new Point(140, 60), world.Header.SpawnPoint);
        Assert.Equal(90, world.Header.SurfaceLevel);
        Assert.Equal(130, world.Header.RockLayer);
        Assert.Equal(TileProperties.BackgroundOffset + 5, tiles[23, 419]);
        Assert.Equal(TileProperties.BackgroundOffset, tiles[24, 0]);
        Assert.Equal(0, tiles[24, 24]);
        Assert.Equal(TileProperties.BackgroundOffset + 1, tiles[24, 90]);
        Assert.Equal(TileProperties.BackgroundOffset + 4, tiles[24, 168]);
        Assert.Equal(TileProperties.BackgroundOffset + 6, tiles[24, 218]);
        Assert.Equal(8, tiles[140, 122]);
        Assert.NotEqual(8, tiles[140, 123]);
        Assert.Equal(12, tiles[100, 120]);
        Assert.Equal(4, world.SubmergedMarkers.Count);
        Assert.Equal(12, world.SubmergedMarkers[new Point(61, 121)]);
        Assert.Equal(TileProperties.Water, tiles[61, 121]);
        if (version >= 269)
        {
            Assert.Equal(500, tiles[70, 250]);
            Assert.Equal(TileProperties.WallOffset + 256, tiles[70, 251]);
            Assert.Equal(TileProperties.Shimmer, tiles[70, 252]);
            Assert.Equal(1, tiles[70, 253]);
        }

        Assert.Equal(version >= 225 ? ChestType.CrystalChest : ChestType.Chest, world.Chests[0].Type);
        Assert.Equal(ChestType.Chest, world.Chests[1].Type);
        foreach (var chests in new[] { world.Chests, new World().GetChests(WorldPath) })
        {
            Assert.Equal(2, chests.Count);
            Assert.Equal(new Point(60, 180), chests[0].Coordinates);
            Assert.Equal("Chest 100", chests[1].Name);
            Assert.Equal(new[] { (0, 5, "Dirt Block", 0), (1, 2, "Iron Pickaxe", 0), (39, 1, "Life Crystal", 7) },
                chests[0].Items.Select(i => (i.Id, i.Count, i.Name, (int)i.Prefix)));
            Assert.Equal(new[] { (0, 5, "Dirt Block", 0), (1, 2, "Iron Pickaxe", 0), (version < 294 ? 39 : 2, 1, "Gold Ore", 7) },
                chests[1].Items.Select(i => (i.Id, i.Count, i.Name, (int)i.Prefix)));
        }
        Assert.Equal("Readable sign", Assert.Single(world.Signs).Text);
        Assert.Collection(world.Npcs, n => Assert.Equal(NPCType.Unknown, n.Type), guide =>
        {
            Assert.Equal(NPCType.Guide, guide.Type);
            Assert.Equal("Brian", guide.Name);
            Assert.Equal(969f, guide.Position.X);
            Assert.Equal(new Point(30, 40), guide.HomeTile);
        });
    }

    [Theory]
    [InlineData(3500, "Tin Axe (3500)")]
    [InlineData(3865, "Ogre Mask")]
    [InlineData(4619, "Pi\u00f1a Colada")]
    public void ChestLookupResolvesModernIdsAlongsideLegacyNames(int id, string name)
    {
        WorldFixture.Write(WorldPath, secondItem: id);
        Assert.Equal(name, new World().GetChests(WorldPath)[1].Items.Last().Name);
    }

    [Fact]
    public void InventoryOnlyReadPreservesDresserSlotsNamesAndListTypes()
    {
        WorldFixture.Write(WorldPath, 329, 7, 9, dressers: true);
        var chests = new World().GetChests(WorldPath);
        Assert.Equal([ChestType.PinkDungeonDresser, ChestType.ObsidianDresser], chests.Select(c => c.Type));
        Assert.Equal("Wardrobe", chests[0].Name);
        var last = chests[0].Items.Last();
        Assert.Equal((39, "Life Crystal", 1, 7), (last.Id, last.Name, last.Count, (int)last.Prefix));
        Assert.Empty(chests[1].Items);
        using var csv = new StringWriter();
        ChestExport.WriteCsv(csv, chests);
        Assert.Contains("Pink Dungeon Dresser,60,180,5,Dirt Block", csv.ToString());
        Assert.Contains("Empty Obsidian Dresser,100,180,", csv.ToString());
        using var stream = new MemoryStream();
        ChestExport.WriteXml(stream, "Test", chests);
        stream.Position = 0;
        Assert.Equal(["Pink Dungeon Dresser", "Obsidian Dresser"],
            XDocument.Load(stream).Descendants("chest").Select(c => c.Attribute("type")!.Value));
        var path = Path.ChangeExtension(MapPath, ".txt");
        ChestExport.WriteFile(path, "txt", null, chests, classicText: true);
        Assert.Contains("Pink Dungeon Dresser at 60, 180", File.ReadAllLines(path));
        Assert.Contains("Empty Obsidian Dresser at 100, 180", File.ReadAllLines(path));
    }

    [Fact]
    public void XmlPreservesSpecialCharactersAndSparseSlotsAcrossChests()
    {
        const string worldName = "A & B's \"<world>\"";
        WorldFixture.Write(WorldPath, version: 191, firstStyle: 2, secondStyle: 5);
        var world = new World();
        world.ReadAndProcessWorld(WorldPath, null);
        var items = world.Chests[0].Items;
        items[0].Name = "Moonman & Company";
        items[1].Name = "\"Iron\" <Pickaxe>";
        items[0].Prefix = items[1].Prefix = 7;

        using var stream = new MemoryStream();
        ChestExport.WriteXml(stream, worldName, world.Chests);
        stream.Position = 0;
        var root = XDocument.Load(stream).Root!;
        Assert.Equal("chests", root.Name);
        Assert.Equal(worldName, (string?)root.Attribute("worldName"));
        var chests = root.Elements("chest").ToArray();
        Assert.Equal(new[] { ("Gold Chest (Locked)", 60, 180), ("Barrel", 100, 180) },
            chests.Select(c => ((string)c.Attribute("type")!, (int)c.Attribute("xPosition")!, (int)c.Attribute("yPosition")!)));
        static IEnumerable<(int, string, int)> Items(XElement chest) =>
            chest.Elements("item").Select(i => ((int)i.Attribute("id")!, (string)i.Attribute("name")!, (int)i.Attribute("count")!));
        Assert.Equal(new[] { (0, "Moonman & Company", 5), (1, "\"Iron\" <Pickaxe>", 2), (39, "Life Crystal", 1) }, Items(chests[0]));
        Assert.Equal(new[] { (0, "Dirt Block", 5), (1, "Iron Pickaxe", 2), (39, "Gold Ore", 1) }, Items(chests[1]));
    }

    [Fact]
    public void ExportsDistinguishChestStylesFromBothTileSheets()
    {
        WorldFixture.Write(WorldPath, firstStyle: 13, secondStyle: 51);
        var world = new World();
        world.ReadAndProcessWorld(WorldPath, null);
        Assert.Equal([ChestType.LockedDesertChest, ChestType.MarbleChest], world.Chests.Select(c => c.Type));
        using var stream = new MemoryStream();
        ChestExport.WriteXml(stream, "Fixture World", world.Chests);
        stream.Position = 0;
        Assert.Equal(["Locked Desert Chest", "Marble Chest"],
            XDocument.Load(stream).Root!.Elements("chest").Select(c => (string?)c.Attribute("type")));
        using var csv = new StringWriter();
        ChestExport.WriteCsv(csv, world.Chests);
        var rows = csv.ToString().Split(Environment.NewLine);
        Assert.StartsWith("Locked Desert Chest,60,180,", rows[1]);
        Assert.StartsWith("Marble Chest,100,180,", rows[2]);
    }

    [Fact]
    public void TextExportsPreserveClassicEmptyLabelsAndDesktopNames()
    {
        var chest = new Chest(0, new Point(10, 20)) { Type = ChestType.MarbleChest, Name = "Base" };
        var classic = Path.Combine(Temp.FullName, "classic.txt");
        var desktop = Path.Combine(Temp.FullName, "desktop.txt");
        ChestExport.WriteFile(classic, "txt", "World", [chest], classicText: true);
        ChestExport.WriteFile(desktop, "txt", "World", [chest]);
        Assert.Equal(["Empty Chest at 10, 20", ""], File.ReadAllLines(classic));
        Assert.Equal(["Marble Chest at 10, 20 Base", ""], File.ReadAllLines(desktop));
    }

    [Fact]
    public void CsvKeepsQuotedAndMultilineNamesInTheirSlotsAndPadsEmptyChests()
    {
        var chest = new Chest(0, new Point(10, 20)) { Type = ChestType.Chest };
        chest.AddItem(new Item("Iron, \"Heavy\"", 2, 0) { Id = 0 });
        chest.AddItem(new Item("Life\r\nCrystal", 1, 0) { Id = 2 });
        var empty = new Chest(1, new Point(30, 40)) { Type = ChestType.GoldChest };
        using var csv = new StringWriter();
        ChestExport.WriteCsv(csv, [chest, empty]);

        using var parser = new TextFieldParser(new StringReader(csv.ToString()));
        parser.SetDelimiters(",");
        var header = parser.ReadFields()!;
        Assert.Equal(43, header.Length);
        Assert.Equal("Item 20 Name", header[^1]);
        var row = parser.ReadFields()!;
        Assert.Equal(header.Length, row.Length);
        Assert.Equal(["2", "Iron, \"Heavy\"", "", "", "1", "Life\r\nCrystal"], row[3..9]);
        Assert.All(row[9..], field => Assert.Empty(field));
        var emptyRow = parser.ReadFields()!;
        Assert.Equal(header.Length, emptyRow.Length);
        Assert.Equal(["Empty Gold Chest", "30", "40"], emptyRow[..3]);
        Assert.All(emptyRow[3..], field => Assert.Empty(field));
        Assert.True(parser.EndOfData);
    }

    [Fact]
    public void ExportsSparseSlotsWithoutCollapsingItemsWithTheSamePrefix()
    {
        WorldFixture.Write(WorldPath);
        var chests = new World().GetChests(WorldPath);
        using var csv = new StringWriter();
        ChestExport.WriteCsv(csv, chests);
        var fields = csv.ToString().Split(Environment.NewLine)[1].Split(',');
        Assert.Equal(83, fields.Length);
        Assert.Equal("Dirt Block", fields[4]);
        Assert.Equal("Iron Pickaxe", fields[6]);
        Assert.Equal("Life Crystal", fields[82]);
    }

    [Theory]
    [InlineData("legacy", "old version")]
    [InlineData("player", "not a Terraria world")]
    [InlineData("truncated", null)]
    public void InvalidWorldFailsAndReleasesFile(string scenario, string? expected)
    {
        WorldFixture.Write(WorldPath);
        using (var file = File.Open(WorldPath, FileMode.Open))
        {
            if (scenario == "legacy") file.Write(BitConverter.GetBytes(87));
            if (scenario == "player") { file.Position = 11; file.WriteByte(3); }
            if (scenario == "truncated")
            {
                file.Position = 26 + 2 * sizeof(int);
                using var reader = new BinaryReader(file);
                file.SetLength(reader.ReadInt32() + 8);
            }
        }
        Assert.Equal("Not a valid World file", new World().GetWorldName(WorldPath));
        foreach (Action read in new Action[] {
            () => new World().ReadAndProcessWorld(WorldPath, null),
            () => new World().GetChests(WorldPath) })
        {
            var error = Assert.ThrowsAny<Exception>(read);
            if (expected == null) Assert.IsType<EndOfStreamException>(error);
            else Assert.Contains(expected, error.Message);
            using var exclusive = File.Open(WorldPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
    }
}
