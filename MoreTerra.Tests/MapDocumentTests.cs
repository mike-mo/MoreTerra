namespace MoreTerra.Tests;

public sealed class MapDocumentTests : AppTest
{
    [Fact]
    public void LocalViewAndPinsSurviveUpdatedSavesButNotReplacementWorlds()
    {
        var id = Guid.NewGuid();
        WorldFixture.Write(WorldPath, guid: id);
        var world = MapDocument.Open(WorldPath);
        var key = MapPreferences.Key(world);
        var state = new MapPreferences(new() { ["Guide"] = false }, 0, true, true, 30, 2, 3, true,
            new(200, 140, 6, null, null, false, null), [new(60, 180, "Private stash")]);
        state.Validate(world.Map);
        state.SaveView(key, world.Map);
        Assert.Throws<InvalidDataException>(() =>
            MapPreferences.EditPin(key, world.Map, -1, null, new(60, 180, "Camp\tname")));
        MapPreferences.EditPin(key, world.Map, -1, null, state.Pins[0]);
        WorldFixture.Write(WorldPath, firstStyle: 1, guid: id);
        var updated = MapDocument.Open(WorldPath);
        var restored = MapPreferences.Read(MapPreferences.Key(updated), updated.Map);
        Assert.Equal(state.View, restored.View);
        Assert.Equal(state.Pins, restored.Pins);
        Assert.False(restored.Layers["Guide"]);
        Assert.Throws<InvalidDataException>(() => restored.Validate(world.Map with { crop = 61 }));

        WorldFixture.Write(WorldPath, guid: Guid.NewGuid());
        Assert.Null(MapPreferences.Read(MapPreferences.Key(MapDocument.Open(WorldPath)), world.Map));
    }

    [Fact]
    public void ViewSavesPreserveLegacyPinsAndNeverReviveDeletedPins()
    {
        WorldFixture.Write(WorldPath);
        var world = MapDocument.Open(WorldPath);
        var key = MapPreferences.Key(world);
        var directory = Directory.CreateDirectory(Path.Combine(Global.ApplicationRootDirectory, "Maps"));
        File.WriteAllText(Path.Combine(directory.FullName, key + ".json"),
            """{"layers":{},"mark":true,"pins":[{"x":60,"y":180,"name":"Original"}]}""");
        var stale = MapPreferences.Read(key, world.Map);
        var original = stale.Pins.Single();
        var renamed = original with { Name = "New name" };
        MapPreferences.EditPin(key, world.Map, 0, original, renamed);
        (stale with { View = new(150, 200, 3, null, null, false, null) }).SaveView(key, world.Map);
        var result = MapPreferences.Read(key, world.Map);
        Assert.Equal(150, result.View.X);
        Assert.Equal(renamed, Assert.Single(result.Pins));
        var conflict = MapPreferences.EditPin(key, world.Map, 0, original, null);
        Assert.True(conflict.Conflict);
        Assert.Equal(renamed, Assert.Single(conflict.Pins));
        MapPreferences.EditPin(key, world.Map, 0, renamed, null);
        stale.SaveView(key, world.Map);
        Assert.True(MapPreferences.EditPin(key, world.Map, 0, original, renamed).Conflict);
        Assert.Empty(MapPreferences.Read(key, world.Map).Pins);
    }

    [Fact]
    public void IndependentWritersKeepEachAdditionAndRejectConflictingRenames()
    {
        WorldFixture.Write(WorldPath);
        var world = MapDocument.Open(WorldPath);
        var key = MapPreferences.Key(world);
        var view = new MapPreferences(new(), 0, false, true, 5, 1, 0, false, null, []);
        view.SaveView(key, world.Map);
        Parallel.For(0, 12, i =>
        {
            MapPreferences.EditPin(key, world.Map, -1, null, new(i, 130, $"Pin {i}"));
            view.SaveView(key, world.Map);
        });
        var pins = MapPreferences.Read(key, world.Map).Pins;
        Assert.Equal(Enumerable.Range(0, 12), pins.Select(p => p.X).Order());
        var first = pins[0] with { Name = "First edit" };
        MapPreferences.EditPin(key, world.Map, 0, pins[0], first);
        var draft = pins[0] with { Name = "Second edit" };
        var conflict = MapPreferences.EditPin(key, world.Map, 0, pins[0], draft);
        Assert.True(conflict.Conflict);
        Assert.Equal(first, conflict.Pins[0]);
        Assert.False(MapPreferences.EditPin(key, world.Map, -1, null, draft).Conflict);
        var saved = MapPreferences.Read(key, world.Map).Pins;
        Assert.Equal(first, saved[0]);
        Assert.Equal(draft, saved[^1]);
    }

    [Fact]
    public void SwitchingToAnEnhancedCopyKeepsNamedChestsWithoutInventingWorldInformation()
    {
        string backup = WorldPath + ".bak2";
        WorldFixture.Write(backup, worldName: "One & two");
        var world = MapDocument.Open(backup);
        Assert.NotNull(world.Summary());
        Assert.Equal("12345", world.Header?.Seed);
        Assert.Equal(2, world.Map.layers.Where(l => l.group == "Containers").Sum(l => l.markers.Length));
        Assert.Single(world.Map.layers.Single(l => l.name == "Sign").markers);
        Assert.Single(world.Map.layers.Single(l => l.name == "Guide").markers);
        var inventories = world.Map.layers.SelectMany(l => l.markers).Where(m => m.items != null);
        Assert.Equal(inventories.Select(m => (m.x, m.y)), world.Chests.Select(c => (c.Coordinates.X, c.Coordinates.Y)));

        File.Delete(backup);
        MapDocument.Save(MapPath, false, temp =>
            MapOutput.Write(temp, world.Map, false, new(1, 0, ["Chest", "Crystal Chest"], 15, 1, null, null)));
        var copy = MapDocument.Open(MapPath);
        Assert.Null(copy.Summary());
        Assert.Equal("One & two", copy.Map.name);
        Assert.Equal(2, copy.Chests.Count);
        Assert.Equal("Chest 100", copy.Chests.Single(c => c.Coordinates.X == 100).Name);
        Assert.Throws<IOException>(() => copy.Destination(MapPath, 1));
        Assert.Throws<IOException>(() => copy.Destination(Path.Combine(Temp.FullName, ".", "TEST MAP.PNG"), 0));

        foreach (var format in new[] { "csv", "xml", "txt" })
        {
            string path = Path.Combine(Temp.FullName, "list." + format);
            copy.ExportList(path, format, [copy.Chests.ToList().FindIndex(c => c.Coordinates.X == 60)]);
            var text = File.ReadAllText(path);
            Assert.Contains("Life Crystal", text);
            Assert.DoesNotContain(copy.Chests.Single(c => c.Coordinates.X == 100).Items.Last().Name, text);
        }
    }

    [Fact]
    public void RefusesUnsafeNamesAndPreservesExistingOutputOnFailure()
    {
        WorldFixture.Write(WorldPath);
        var world = MapDocument.Open(WorldPath);
        Assert.Throws<IOException>(() => world.Destination(@"..\file.png", 0));
        Assert.Throws<IOException>(() => world.Destination(WorldPath, 0));
        Assert.Throws<IOException>(() => world.Destination(WorldPath + ":alternate.png", 0));
        Assert.Throws<IOException>(() => world.Destination(Path.Combine(Temp.FullName, "missing", "file.png"), 0));
        Assert.Throws<IOException>(() => world.Destination(Temp.FullName + "\\", 0));
        Assert.Throws<IOException>(() => world.Destination(MapPath, 2));
        File.WriteAllText(MapPath, "prior export");
        Assert.Throws<IOException>(() => MapDocument.Save(MapPath, true, temp =>
        {
            File.WriteAllText(temp, "incomplete");
            throw new IOException("Failed to finish encoding.");
        }));
        Assert.Equal("prior export", File.ReadAllText(MapPath));
        Assert.Equal(2, Temp.GetFiles().Length);
    }

    [Fact]
    public void FullPathsKeepCustomNamesAndAllowConfirmedReplacementOfOtherExports()
    {
        WorldFixture.Write(WorldPath);
        var world = MapDocument.Open(WorldPath);
        var stem = Path.Combine(Temp.FullName, "My map");
        string path = world.Destination(stem, 1);
        Assert.Equal(stem + ".enhanced.png", path);
        Assert.Equal(stem + ".html", world.Destination(stem, 2));
        Assert.Equal(stem + ".png", world.Destination(stem, 0));
        Assert.Equal(stem + ".v2.PNG", world.Destination(stem + ".v2.PNG", 1));
        var options = new MapOutput.Options(1, 0, ["Chest"], 0, 1, null, null);
        world.Export(path, false, options);
        var png = MapDocument.Open(path);
        var original = File.ReadAllBytes(path);
        Assert.Equal(stem, png.SuggestedBase(""));
        Assert.Throws<IOException>(() => png.Destination(stem, 1));
        var other = Directory.CreateDirectory(Path.Combine(Temp.FullName, "Copies"));
        var output = png.Destination(Path.Combine(other.FullName, Path.GetFileName(path)), 1);
        File.WriteAllText(output, "existing");
        Assert.Throws<IOException>(() => png.Export(output, false, options));
        Assert.Equal("existing", File.ReadAllText(output));
        png.Export(output, true, options);
        Assert.Equal(png.Map.terrain, MapDocument.Open(output).Map.terrain);
        Assert.Equal(original, File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData(0, "png")]
    [InlineData(1, "enhanced.png")]
    [InlineData(2, "html")]
    public void NativeSaveAsStartsFromTheEditedDestinationAndDefersReplacement(int format, string suffix)
    {
        var name = "An edited map." + suffix;
        using var dialog = MainWindow.MapDialog(Path.Combine(Temp.FullName, name), format);
        Assert.Equal(name, dialog.FileName);
        Assert.Equal(Temp.FullName, dialog.InitialDirectory);
        Assert.Equal(suffix, dialog.DefaultExt);
        Assert.False(dialog.OverwritePrompt);
    }
}
