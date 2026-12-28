using MoreTerra.Structures;
using MoreTerra.Utilities;

namespace MoreTerra.Tests;

public sealed class WorldCatalogTests : AppTest
{
    private string Profile => Path.Combine(Temp.FullName, "desktop.xml");

    public WorldCatalogTests()
    {
        Assert.True(Global.HasDataDirectoryOverride);
        Settings.Initialize(Profile);
        Settings.InputWorldDirectory = "";
    }

    [Fact]
    public void LastMapFormatPersistsGloballyAndOlderOrInvalidSettingsUseStandardPng()
    {
        Settings.LastMapFormat = 2;
        Settings.SaveSettings();
        Settings.Initialize(Path.Combine(Temp.FullName, "new.xml"));
        Assert.Equal(0, Settings.LastMapFormat);
        Settings.Initialize(Profile);
        Assert.Equal(2, Settings.LastMapFormat);

        var profile = System.Xml.Linq.XDocument.Load(Profile);
        var item = profile.Descendants("item").Single(x => (string?)x.Attribute("name") == "LastMapFormat");
        item.SetAttributeValue("value", "3");
        profile.Save(Profile);
        Settings.Initialize(Profile);
        Assert.Equal(0, Settings.LastMapFormat);
        item.Remove();
        profile.Save(Profile);
        Settings.Initialize(Profile);
        Assert.Equal(0, Settings.LastMapFormat);
    }

    [Fact]
    public void DiscoveryDoesNotInventOpenTimesOrMetadataForUnreadableWorlds()
    {
        Settings.InputWorldDirectory = Temp.FullName;
        WorldFixture.Write(WorldPath);
        string backup = WorldPath + ".BAK2";
        WorldFixture.Write(backup);
        File.WriteAllBytes(Path.Combine(Temp.FullName, "broken.wld"), [1, 2]);
        Settings.RememberWorld(WorldPath);
        Settings.SaveSettings();
        Settings.Initialize(Profile);

        var catalog = new WorldCatalog();
        var entries = catalog.List();
        Assert.Equal(3, entries.Count);
        Assert.All(entries, entry => Assert.Null(entry.Opened));
        var world = entries[0];
        Assert.Equal(WorldPath, world.Path);
        Assert.Equal("Folder", world.Source);
        Assert.Equal((480, 420, "Classic", "Corruption", "Pre-Hardmode"),
            (world.Width, world.Height, world.Difficulty, world.Evil, world.Stage));
        Assert.Equal(backup, Assert.Single(entries, e => e.Backup).Path);
        var unreadable = entries[2];
        Assert.Equal((0, 0), (unreadable.Width, unreadable.Height));
        Assert.Null(unreadable.Difficulty);
        Assert.Null(unreadable.Evil);
        Assert.Null(unreadable.Stage);
    }

    [Fact]
    public void SuccessfulOpensPersistByFullPathAndDoNotUseTheModificationTime()
    {
        string other = Path.Combine(Temp.CreateSubdirectory("A & B;").FullName, Path.GetFileName(WorldPath));
        WorldFixture.Write(WorldPath);
        WorldFixture.Write(other);
        var modified = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(WorldPath, modified);
        var catalog = new WorldCatalog { Dark = true };
        catalog.Favorite(WorldPath, true);
        Assert.Null(Assert.Single(catalog.List()).Opened);
        var before = DateTime.UtcNow;
        Remember(catalog, WorldPath.ToUpperInvariant());
        Remember(catalog, other);
        Remember(catalog, Path.Combine(Temp.FullName, ".", Path.GetFileName(WorldPath)));
        var after = DateTime.UtcNow;
        Settings.Initialize(Path.Combine(Temp.FullName, "empty.xml"));
        Assert.False(new WorldCatalog().Dark);
        Assert.Empty(new WorldCatalog().List());
        Settings.Initialize(Profile);

        catalog = new WorldCatalog();
        Assert.True(catalog.Dark);
        Assert.Equal([WorldPath, other], Settings.RecentWorlds);
        var entries = catalog.List();
        Assert.Equal([WorldPath, other], entries.Select(e => e.Path));
        Assert.Equal("File", entries[0].Source);
        Assert.Equal(modified, DateTimeOffset.Parse(entries[0].Modified).UtcDateTime);
        Assert.InRange(DateTimeOffset.Parse(entries[0].Opened).UtcDateTime, before, after);
        Assert.True(entries[0].Favorite);
        Assert.False(entries[1].Favorite);
        File.Delete(other);
        Assert.Equal(WorldPath, Assert.Single(catalog.List()).Path);
    }

    [Fact]
    public void FavoritesSurviveRecentEvictionAndCanBeRemoved()
    {
        var catalog = new WorldCatalog();
        WorldFixture.Write(WorldPath);
        Remember(catalog, WorldPath);
        catalog.Favorite(WorldPath, true);
        for (int i = 0; i < 11; i++)
        {
            string path = Path.Combine(Temp.FullName, $"{i}.wld.bak");
            WorldFixture.Write(path);
            Remember(catalog, path);
        }
        Settings.Initialize(Profile);
        Assert.Equal(10, Settings.RecentWorlds.Count);
        Assert.EndsWith("10.wld.bak", Settings.RecentWorlds[0]);
        Assert.Equal(WorldPath, Assert.Single(catalog.List(), e => e.Favorite).Path);
        catalog.Favorite(WorldPath, false);
        Settings.Initialize(Profile);
        Assert.Equal(Settings.RecentWorlds, catalog.List().Select(e => e.Path));
    }

    [Fact]
    public void EnhancedPngRemembersOnlyKnownImageMetadataAndSkipsReplacedFiles()
    {
        WorldFixture.Write(WorldPath, worldName: "Moss & Stone");
        Settings.CropImageUsing = 1;
        var mapper = new WorldMapper();
        mapper.Initialize();
        mapper.OpenWorld();
        mapper.ProcessWorld(WorldPath, null);
        using var png = mapper.CreateEnhancedPNG(MapPath, null);
        var catalog = new WorldCatalog();
        Remember(catalog, WorldPath);
        catalog.Remember(MapPath, EnhancedPng.Load(MapPath), null);
        catalog.Favorite(MapPath, true);
        Settings.Initialize(Profile);

        Assert.Equal(WorldPath, Assert.Single(Settings.RecentWorlds));
        var entries = new WorldCatalog().List();
        Assert.Equal([MapPath, WorldPath], entries.Select(e => e.Path));
        var image = entries[0];
        Assert.True(image.Favorite);
        Assert.Equal("MoreTerra Enhanced PNG", image.Source);
        Assert.Equal(("Moss & Stone", png.Width, png.Height), (image.Name, image.Width, image.Height));
        Assert.NotNull(image.Opened);
        Assert.Null(image.Difficulty);
        Assert.Null(image.Evil);
        Assert.Null(image.Stage);
        File.SetLastWriteTimeUtc(MapPath, DateTime.UtcNow.AddDays(-1));
        Assert.Equal(WorldPath, Assert.Single(catalog.List()).Path);
    }

    [Fact]
    public void ValidationAcceptsQuotedFullPathsButRejectsRelativeMissingOrUnrelatedFiles()
    {
        foreach (var path in new[] { WorldPath, WorldPath + ".bak", WorldPath + ".BAK23", MapPath })
        {
            File.WriteAllBytes(path, []);
            Assert.Equal(path, WorldCatalog.ValidatePath($" \"{path}\" "));
        }
        foreach (var path in new[] { WorldPath + ".bak.tmp", MapPath + ".bak", WorldPath + ".bakX" })
        {
            File.WriteAllBytes(path, []);
            Assert.Throws<ArgumentException>(() => WorldCatalog.ValidatePath(path));
        }
        Assert.Throws<ArgumentException>(() => WorldCatalog.ValidatePath("Test World.wld"));
        Assert.Throws<ArgumentException>(() => WorldCatalog.ValidatePath(@"C:Test World.wld"));
        Assert.Throws<FileNotFoundException>(() => WorldCatalog.ValidatePath(WorldPath + ".bak1"));
    }

    private static void Remember(WorldCatalog catalog, string path)
    {
        var world = new World();
        world.GetWorldName(path);
        var header = world.Header;
        catalog.Remember(path, new(header.Name, header.MaxTiles.X, header.MaxTiles.Y, header.SurfaceLevel, 0, []), header);
    }
}
