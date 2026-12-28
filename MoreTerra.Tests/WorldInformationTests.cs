using MoreTerra.Structures;

namespace MoreTerra.Tests;

public sealed class WorldInformationTests : AppTest
{
    private static readonly DateTime Created = new(2019, 2, 3, 4, 5, 6, DateTimeKind.Utc);
    private static readonly DateTime Played = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);

    [Theory]
    [InlineData(135, 0, "Classic", null, null)]
    [InlineData(176, 1, "Expert", "1.3.3", null)]
    [InlineData(179, 1, "Expert", null, "-123")]
    [InlineData(208, 2, "Master", null, "000456")]
    [InlineData(230, 3, "Journey", "1.4.0", "000456")]
    [InlineData(315, 2, "Master", "1.4.5", "000456")]
    [InlineData(329, 42, "Unknown", "1.4.6", "000456")]
    public void NameLookupExposesOnlyStoredMetadata(int version, int mode, string difficulty,
        string? series, string? seed)
    {
        var header = ReadHeader(version, mode);
        Assert.Equal(difficulty, header.DifficultyName);
        Assert.Equal(series, header.TerrariaSeries);
        Assert.Equal(seed, header.Seed);
        Assert.Equal(version >= 141 ? Created : (DateTime?)null, header.Created);
        Assert.Equal(version >= 284 ? Played : (DateTime?)null, header.LastPlayed);
        var progress = header.Progress;
        Assert.False(progress.Incomplete);
        Assert.True(progress.Bosses["Duke Fishron"]);
        Assert.Equal(version >= 140, progress.Bosses.ContainsKey("Moon Lord"));
        Assert.Equal(version >= 178, progress.Rescued.ContainsKey("Tavernkeep"));
        Assert.Equal(version >= 201, progress.Rescued.ContainsKey("Golfer"));
        Assert.Equal(version >= 216, progress.BasicOres != null);
        Assert.Equal(version >= 217, progress.Pets.ContainsKey("Cat"));
        Assert.Equal(version >= 240, progress.Bosses.ContainsKey("Deerclops"));
        Assert.Equal(version >= 261, progress.TownSlimes.ContainsKey("Squire"));
        Assert.Equal(version >= 267, progress.Modifiers.ContainsKey("Get fixed boi"));
        Assert.Equal(version >= 328, progress.Modifiers.ContainsKey("No spiders"));
    }

    [Fact]
    public void VariableLengthSectionsPreserveIndependentFlagsAndOres()
    {
        var header = ReadHeader(329, 1);
        var progress = header.Progress;
        Assert.Equal("Expert", header.DifficultyName);
        Assert.True(header.HardMode);
        Assert.True(progress.Modifiers["For the worthy"]);
        Assert.False(progress.Modifiers["Drunk world"]);
        Assert.True(progress.Modifiers["Dual dungeons"]);
        Assert.False(progress.Modifiers["No lightning"]);
        Assert.True(progress.Modifiers["No spiders"]);
        Assert.True(progress.Bosses["Moon Lord"]);
        Assert.False(progress.Bosses["Lunatic Cultist"]);
        Assert.True(progress.Bosses["Empress of Light"]);
        Assert.False(progress.Bosses["Queen Slime"]);
        Assert.True(progress.Bosses["Deerclops"]);
        Assert.True(progress.Rescued["Tavernkeep"]);
        Assert.False(progress.Rescued["Stylist"]);
        Assert.True(progress.Rescued["Golfer"]);
        Assert.True(progress.Pets["Dog"]);
        Assert.False(progress.Pets["Bunny"]);
        Assert.True(progress.TownSlimes["Squire"]);
        Assert.Equal([7, 167, 9, 169], progress.BasicOres);
        Assert.Equal([221, 108, -1], header.OreTiers);
    }

    [Fact]
    public void ShortExtensionDoesNotReadTilesOrReusePriorFlags()
    {
        var world = new World();
        ReadHeader(329, 2, world);
        WorldFixture.Write(WorldPath, 230);
        Assert.Equal("Fixture World", world.GetWorldName(WorldPath));
        Assert.Null(world.Header.Created);
        Assert.Null(world.Header.LastPlayed);
        Assert.True(world.Header.Progress.Incomplete);
        Assert.Empty(world.Header.Progress.Pets);
        Assert.Equal(2, world.GetChests(WorldPath).Count);
        Assert.Equal(8, world.ReadAndProcessWorld(WorldPath, null)[140, 120]);
    }

    private sealed class TestForm : FormWorldView
    {
        public string? CopiedSeed { get; private set; }
        protected override void CopyWorldSeed(string value) => CopiedSeed = value;
    }

    [Fact]
    public async Task SummaryClearsSeedAndProgressOnSelectionChange()
    {
        var modern = ReadHeader(329, 3);
        var legacy = ReadHeader(176, 0);
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var previous = FormWorldView.Form;
            try
            {
                using var host = new Panel();
                using var form = new TestForm { TopLevel = false };
                host.Controls.Add(form);
                host.CreateControl();
                form.Show();
                T Find<T>(string name) where T : Control =>
                    Assert.IsType<T>(Assert.Single(form.Controls.Find(name, true)));
                Find<TabControl>("tabControlSettings").SelectedTab = Find<TabPage>("tabPageWorldInformation");
                var grid = Find<PropertyGrid>("worldPropertyGrid");
                var tree = Find<TreeView>("worldSummary");
                var seed = Find<TextBox>("worldSeed");
                var copy = Find<Button>("buttonCopySeed");
                grid.SelectedObject = modern;
                Assert.True(copy.Visible);
                Assert.Equal("000456", seed.Text);
                Assert.True(seed.ReadOnly);
                copy.PerformClick();
                Assert.Equal("000456", form.CopiedSeed);
                Assert.Contains(tree.Nodes.Cast<TreeNode>(), n => n.Text.StartsWith("Pet licenses"));
                Assert.Contains(tree.Nodes.Cast<TreeNode>().SelectMany(n => n.Nodes.Cast<TreeNode>()),
                    n => n.Text == "Basic tier 2: Lead");
                grid.SelectedObject = null;
                Assert.Empty(tree.Nodes);
                Assert.Empty(seed.Text);
                Assert.False(copy.Visible);
                grid.SelectedObject = legacy;
                Assert.False(copy.Visible);
                Assert.DoesNotContain(tree.Nodes.Cast<TreeNode>(), n => n.Text.StartsWith("Pet licenses"));
            }
            catch (Exception ex) { done.SetException(ex); return; }
            finally { FormWorldView.Form = previous; }
            done.SetResult();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await done.Task.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);
    }

    // A header and footer only. A name lookup must not need a tile or NPC section.
    private WorldHeader ReadHeader(int version, int mode, World? world = null)
    {
        using (var file = File.Create(WorldPath))
        using (var w = new BinaryWriter(file))
        {
            w.Write(version);
            w.Write("relogic\x02"u8);
            w.Write(1); w.Write(0L);
            w.Write((short)5);
            long table = file.Position;
            w.Write(new byte[5 * sizeof(int)]);
            w.Write((short)0);
            int start = (int)file.Position;
            w.Write("Progress");
            if (version == 179) w.Write(-123);
            if (version > 179) w.Write("000456");
            if (version >= 179) w.Write(1L);
            if (version >= 181) w.Write(new byte[16]);
            w.Write(45);
            w.Write(0); w.Write(7680); w.Write(0); w.Write(6720);
            w.Write(420); w.Write(480);
            if (version < 209) w.Write(mode != 0);
            else w.Write(mode);
            if (version == 230) w.Write(new byte[] { 0, 1 });
            if (version >= 315) w.Write(new byte[] { 0, 1, 0, 0, 0, 0, 0, 1, 0 });
            if (version >= 141) w.Write(Created.ToBinary());
            if (version >= 284) w.Write(Played.ToBinary());
            w.Write(new byte[1 + 17 * sizeof(int)]); // Styles
            w.Write(140); w.Write(60); w.Write(90.0); w.Write(130.0);
            w.Write(0.0); w.Write(true); w.Write(0); w.Write(false); w.Write(false);
            w.Write(300); w.Write(70); w.Write(false);
            w.Write(new byte[11 + 7 + 3]); // Bosses, NPCs, events and orbs
            w.Write(3); w.Write(true);
            if (version >= 257) w.Write(false);
            w.Write(new byte[3 * sizeof(int) + 2 * sizeof(double) + 1]); // Invasion, rain and sundial
            w.Write(false); w.Write(0); w.Write(0f);
            w.Write(221); w.Write(108); w.Write(-1);
            w.Write(new byte[8]); w.Write(0); w.Write((short)0); w.Write(0f);

            w.Write(2); w.Write(new string('\u00e9', 90)); w.Write("Player");
            w.Write(true); w.Write(12); w.Write(false);
            if (version >= 140) w.Write(false);
            if (version >= 201) w.Write(true);
            w.Write(100); w.Write(600);
            w.Write((short)2); w.Write(15); w.Write(25);
            if (version >= 289) { w.Write((short)1); w.Write((ushort)399); }
            if (version >= 140) w.Write(false);
            w.Write(true); // Fishron
            if (version >= 140) w.Write(new byte[] { 0, 0, 1 });
            w.Write(new byte[5]);
            if (version >= 140) w.Write(new byte[9]);
            if (version >= 170)
            {
                w.Write(true); w.Write(false); w.Write(300);
                w.Write(2); w.Write(17); w.Write(22);
            }
            if (version >= 174) { w.Write(false); w.Write(0); w.Write(1f); w.Write(0f); }
            if (version >= 178) w.Write(new byte[] { 1, 0, 0, 0 });
            if (version >= 208)
            {
                w.Write(new byte[version == 208 ? 4 : 5]);
                w.Write(false); w.Write(600); w.Write(new byte[3]);
            }
            if (version >= 230)
            {
                w.Write(2); w.Write(3); w.Write(4);
                w.Write(false); w.Write(false);
                w.Write(7); w.Write(167); w.Write(9); w.Write(169);
                w.Write(new byte[] { 0, 1, 0, 1, 0 });
            }
            if (version >= 315)
            {
                w.Write(true); w.Write(true); // Deerclops, Nerdy Slime
                w.Write(new byte[10]);
                w.Write(new byte[] { 0, 0, 0, 0, 0, 0, 1 });
                w.Write(new byte[4]); // Moondial and holidays
                w.Write(true); w.Write(false);
                w.Write(3); w.Write(12);
                w.Write(true); w.Write((byte)1); w.Write((short)300); w.Write((short)40);
                w.Write(true); // Dual dungeons
                if (version == 329) w.Write(new byte[] { 1, 0, 1 });
            }
            int footer = (int)file.Position;
            w.Write(true); w.Write("Progress"); w.Write(45);
            file.Position = table;
            w.Write(start);
            for (int i = 1; i < 5; i++) w.Write(footer);
        }
        world ??= new World();
        Assert.Equal("Progress", world.GetWorldName(WorldPath));
        Assert.Null(world.ChestTypeList);
        Assert.Null(world.Chests);
        return world.Header;
    }
}
