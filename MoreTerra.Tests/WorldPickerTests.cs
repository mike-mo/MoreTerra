namespace MoreTerra.Tests;

public sealed class WorldPickerTests : AppTest
{
    [Fact]
    public void SameNameSavesFromLocalAndMultipleSteamAccountsKeepTheirOwnIdentity()
    {
        string local = Temp.CreateSubdirectory("Local").FullName;
        string steam = Temp.CreateSubdirectory("Steam").FullName;
        string otherSteam = Temp.CreateSubdirectory("Other Steam").FullName;
        string first = Path.Combine(steam, @"userdata\111\105600\remote\worlds");
        string second = Path.Combine(steam, @"userdata\222\105600\remote\worlds");
        string third = Path.Combine(otherSteam, @"userdata\111\105600\remote\worlds");
        foreach (string folder in new[] { local, first, second, third })
        {
            Directory.CreateDirectory(folder);
            WorldFixture.Write(Path.Combine(folder, "shared.wld"));
        }
        string unrelated = Directory.CreateDirectory(Path.Combine(steam, @"userdata\222\100\remote\worlds")).FullName;
        WorldFixture.Write(Path.Combine(unrelated, "other.wld"));
        string selected = Path.Combine(first, "shared.wld");
        byte[] original = File.ReadAllBytes(selected);
        DateTime modified = File.GetLastWriteTime(selected);
        using var readOnly = File.Open(selected, FileMode.Open, FileAccess.Read, FileShare.Read);

        var worlds = WorldDiscovery.Find(first, [selected], selected, local,
            [steam, otherSteam, steam.ToUpperInvariant(), Path.Combine(Temp.FullName, "Missing")]);

        Assert.Equal(4, worlds.Count);
        Assert.Equal(selected, worlds[0].FilePath);
        Assert.Contains("Recent", worlds[0].Title);
        Assert.Equal("Steam Cloud (111)", worlds[0].Source);
        Assert.Contains(worlds, w => w.Source == "Steam Cloud (222)");
        Assert.Contains(worlds, w => w.Source == "Local");
        Assert.Equal(4, worlds.Select(w => w.FilePath).Distinct().Count());
        Assert.All(worlds, w =>
        {
            Assert.Equal("Fixture World", w.Name);
            Assert.Contains("480 x 420) | Classic", w.Summary);
            Assert.Contains(w.Modified.ToString("g"), w.Summary);
        });
        Assert.Equal(modified, worlds[0].Modified);
        Assert.Equal(modified, File.GetLastWriteTime(selected));
        Assert.Equal(original, File.ReadAllBytes(selected));
    }

    [Fact]
    public void BackupFilesStaySeparateAndLockedOrInvalidSavesDoNotHideGoodWorlds()
    {
        WorldFixture.Write(WorldPath);
        WorldFixture.Write(WorldPath + ".bak");
        WorldFixture.Write(WorldPath + ".BAK2");
        WorldFixture.Write(WorldPath + ".bak.tmp");
        WorldFixture.Write(WorldPath + ".bakup");
        string locked = Path.Combine(Temp.FullName, "Locked.wld");
        WorldFixture.Write(locked);
        using var exclusive = File.Open(locked, FileMode.Open, FileAccess.Read, FileShare.None);
        string broken = Path.Combine(Temp.FullName, "Broken.wld");
        File.WriteAllBytes(broken, [1, 2]);

        var worlds = WorldDiscovery.Find(Temp.FullName, [locked, WorldPath + ".missing.wld"]);

        Assert.Equal(5, worlds.Count);
        Assert.Equal(WorldPath, worlds[0].FilePath);
        Assert.False(worlds[0].IsBackup);
        Assert.All(worlds.Skip(1).Take(2), w =>
        {
            Assert.True(w.IsBackup);
            Assert.Contains("Backup", w.Title);
            Assert.NotNull(w.Details);
        });
        Assert.Null(worlds.Single(w => w.FilePath == locked).Details);
        Assert.Null(worlds.Single(w => w.FilePath == broken).Details);
    }

    [Fact]
    public void RecentWorldsRoundTripInOrderWithoutSplittingPathsOrScanningOtherFolders()
    {
        Assert.True(Global.HasDataDirectoryOverride);
        Assert.Empty(WorldDiscovery.Find("", []));
        string history = Path.Combine(Temp.FullName, "settings.xml");
        for (int i = 0; i < 11; i++)
            Settings.RememberWorld(Path.Combine(Temp.FullName, $"{i}.wld"));
        string backup = Path.Combine(Temp.FullName, "A & B; Save.wld.bak");
        WorldFixture.Write(backup);
        WorldFixture.Write(WorldPath);
        Settings.RememberWorld(backup.ToUpperInvariant());
        Settings.RememberWorld(WorldPath);
        Settings.RememberWorld(backup);
        Settings.SaveSettings(history);
        Settings.Initialize(history);

        Assert.Equal(10, Settings.RecentWorlds.Count);
        Assert.Equal([backup, WorldPath], Settings.RecentWorlds.Take(2));
        Assert.Equal(Path.Combine(Temp.FullName, "3.wld"), Settings.RecentWorlds.Last());
        WorldFixture.Write(Path.Combine(Temp.FullName, "Not Recent.wld"));
        Assert.Equal([backup, WorldPath], WorldDiscovery.Find("", Settings.RecentWorlds).Select(w => w.FilePath));
        File.Delete(backup);
        Assert.Equal(WorldPath, Assert.Single(WorldDiscovery.Find("", Settings.RecentWorlds)).FilePath);
    }

    [Fact]
    public async Task BrowsingSelectsTheExactBackupAndDoesNotReplaceItWithAnotherSaveOnFailure()
    {
        WorldFixture.Write(WorldPath);
        string backup = WorldPath + ".bak";
        WorldFixture.Write(backup);
        Settings.InputWorldDirectory = Temp.FullName;
        Settings.OutputPreviewDirectory = Temp.FullName;
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var previous = FormWorldView.Form;
            try
            {
                using var host = new Panel();
                using var form = new FormWorldView { TopLevel = false };
                host.Controls.Add(form);
                host.CreateControl();
                form.Show();
                var picker = Assert.IsType<ComboBox>(Assert.Single(form.Controls.Find("comboBoxWorldFilePath", true)));
                var browse = Assert.Single(form.Controls.Find("buttonBrowseWorld", true));
                Assert.True(picker.Bottom <= browse.Top);
                Assert.True(picker.GetItemHeight(0) >= picker.Font.Height * 3);
                Assert.Equal(WorldPath, picker.Text);
                Assert.Empty(Settings.RecentWorlds);
                Assert.True(form.RefreshWorldPicker(backup));
                Assert.Equal(backup, picker.SelectedItem);
                Assert.Equal(backup, Assert.Single(Settings.RecentWorlds));
                Assert.False(form.RefreshWorldPicker(Path.Combine(Temp.FullName, "vanished.wld")));
                Assert.Equal(backup, picker.Text);
                picker.SelectedItem = WorldPath;
                Assert.Equal([WorldPath, backup], Settings.RecentWorlds);
                string other = Path.Combine(Temp.CreateSubdirectory("Other").FullName, Path.GetFileName(WorldPath));
                WorldFixture.Write(other);
                Assert.True(form.RefreshWorldPicker(other));
                Assert.Equal(other, picker.Text);
                Assert.Equal(Path.GetDirectoryName(other), Settings.InputWorldDirectory);
                Assert.True(form.RefreshWorldPicker());
                Assert.Equal(other, picker.Text);
                Assert.Contains(WorldPath, picker.Items.Cast<string>());
            }
            catch (Exception ex)
            {
                finished.SetException(ex);
                return;
            }
            finally { FormWorldView.Form = previous; }
            finished.SetResult();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);
    }
}
