using System.Reflection;
using MoreTerra.Structures;
using MoreTerra.Utilities;

namespace MoreTerra.Tests;

public sealed class FormWorkflowTests : AppTest
{
    private sealed class TestForm(bool showCoffee) : FormWorldView(showCoffee)
    {
        private TaskCompletionSource? completed;
        private FormProgressDialog? dialog;
        public Exception? Error { get; private set; }
        public bool Succeeded { get; private set; }

        public T Find<T>(string name) where T : Control =>
            Assert.IsType<T>(Assert.Single(Controls.Find(name, true)));

        public void SelectTab(string name) =>
            Find<TabControl>("tabControlSettings").SelectedTab = Find<TabPage>(name);

        protected override void ReportWorldError(Exception ex) => Error = ex;

        protected override void ShowProgress(FormProgressDialog progress)
        {
            // Close still raises FormClosed on a hidden dialog with a handle.
            _ = progress.Handle;
            dialog = progress;
            completed = new(TaskCreationOptions.RunContinuationsAsynchronously);
            progress.FormClosed += (_, _) =>
            {
                Succeeded = progress.Success;
                completed.SetResult();
            };
        }

        public async Task RunWorker(string buttonName, bool tryClose = false)
        {
            Assert.False(Settings.OpenImage);
            Assert.False(Settings.FilterChests);
            Assert.True(File.Exists(Find<ComboBox>("comboBoxWorldFilePath").Text));
            if (buttonName == "buttonDrawWorld")
                Assert.False(string.IsNullOrEmpty(Find<TextBox>("textBoxOutputFile").Text));
            var button = Find<Button>(buttonName);
            Assert.True(button.Enabled);
            Error = null;
            completed = null;
            button.PerformClick();
            Assert.NotNull(completed);
            if (tryClose) dialog!.Close();
            bool worldEnabled = Find<ComboBox>("comboBoxWorldFilePath").Enabled;
            bool presetEnabled = Find<ComboBox>("comboBoxSettings").Enabled;
            await completed.Task.WaitAsync(TimeSpan.FromSeconds(15));
            Assert.False(worldEnabled, "The world selector was unlocked before the worker finished.");
            Assert.False(presetEnabled, "A preset can replace the selected world while a worker is active.");
            Assert.True(Find<ComboBox>("comboBoxSettings").Enabled);
            Assert.Equal(Error == null, Succeeded);
            Assert.True(button.Enabled);
            Assert.True(Find<ComboBox>("comboBoxWorldFilePath").Enabled);
            Assert.True(Find<Button>("buttonDrawWorld").Enabled);
        }
    }

    private Task RunForm(Func<TestForm, Task> test, bool addPreset = false, bool showCoffee = false)
    {
        WorldFixture.Write(WorldPath);
        Settings.InputWorldDirectory = Temp.FullName;
        Settings.OutputPreviewDirectory = Temp.FullName;
        Settings.OpenImage = false;
        if (addPreset) Assert.True(Settings.AddNewSettings("Cropped"));
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var previous = FormWorldView.Form;
            bool checkThreads = Control.CheckForIllegalCrossThreadCalls;
            Exception? failure = new InvalidOperationException("The form closed before the workflow finished.");
            try
            {
                Control.CheckForIllegalCrossThreadCalls = true;
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException, threadScope: true);
                // An unparented panel uses WinForms' hidden parking window, never a desktop window.
                using var host = new Panel();
                using var form = new TestForm(showCoffee) { TopLevel = false };
                host.Controls.Add(form);
                host.CreateControl();
                form.Show();
                form.BeginInvoke(new Action(async () =>
                {
                    try { await test(form); failure = null; }
                    catch (Exception ex) { failure = ex; }
                    finally { Application.ExitThread(); }
                }));
                Application.Run();
            }
            catch (Exception ex) { failure = ex; }
            finally
            {
                Control.CheckForIllegalCrossThreadCalls = checkThreads;
                FormWorldView.Form = previous;
            }
            if (failure == null) finished.SetResult();
            else finished.SetException(failure);
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return finished.Task.WaitAsync(TimeSpan.FromSeconds(45));
    }

    [Fact]
    public Task ChangingWorldClearsOldInformationBeforeReloading()
    {
        string other = Path.Combine(Temp.FullName, "Other Save.wld");
        WorldFixture.Write(other, 191, worldName: "Second World");
        return RunForm(async form =>
        {
            var worlds = form.Find<ComboBox>("comboBoxWorldFilePath");
            Assert.Equal(2, worlds.Items.Count);
            worlds.SelectedItem = WorldPath;
            Assert.Equal("World Name: Fixture World", form.Find<Label>("labelWorldName").Text);
            await form.RunWorker("buttonDrawWorld");
            Assert.Null(form.Error);
            var preview = form.Find<PictureBox>("pictureBox");
            Assert.NotNull(preview.Image);
            form.SelectTab("tabPageWorldInformation");
            var grid = form.Find<PropertyGrid>("worldPropertyGrid");
            var tree = form.Find<TreeView>("treeViewChestInformation");
            var summary = form.Find<TreeView>("worldSummary");
            var seed = form.Find<TextBox>("worldSeed");
            Assert.Equal(318, Assert.IsType<WorldHeader>(grid.SelectedObject).ReleaseNumber);
            Assert.Equal("Fixture World", summary.Nodes[0].Text);
            Assert.Equal("12345", seed.Text);
            Assert.Equal(WorldPath, Assert.Single(Settings.RecentWorlds));
            Assert.Equal(2, tree.Nodes.Count);
            Assert.Equal("Life Crystal", tree.Nodes[0].Nodes[2].Text);
            worlds.SelectedItem = other;
            Assert.Equal("World Name: Second World", form.Find<Label>("labelWorldName").Text);
            Assert.Equal(Path.ChangeExtension(other, ".png"), form.Find<TextBox>("textBoxOutputFile").Text);
            Assert.Null(preview.Image);
            Assert.Null(grid.SelectedObject);
            Assert.Empty(summary.Nodes);
            Assert.Empty(seed.Text);
            Assert.Empty(tree.Nodes);
            form.SelectTab("tabPageChestFinder");
            form.Find<CheckBox>("checkBoxFilterChests").Checked = true;
            form.Find<CheckBox>("checkBoxFilterChests").Checked = false;
            form.SelectTab("tabPageWorldInformation");
            Assert.Empty(tree.Nodes);
            await form.RunWorker("buttonLoadInformation");
            Assert.Null(form.Error);
            Assert.Equal(191, Assert.IsType<WorldHeader>(grid.SelectedObject).ReleaseNumber);
            Assert.Equal("Second World", summary.Nodes[0].Text);
            Assert.Equal([other, WorldPath], Settings.RecentWorlds);
            Assert.Equal(2, tree.Nodes.Count);
        });
    }

    [Fact]
    public Task RecentBackupLoadsAndDrawsTheSelectedFile() => RunForm(async form =>
    {
        string backup = WorldPath + ".bak";
        WorldFixture.Write(backup, 176, worldName: "Earlier World");
        form.SelectTab("tabPageWorldInformation");
        await form.RunWorker("buttonLoadInformation");
        Assert.Null(form.Error);
        Assert.Equal(WorldPath, Assert.Single(Settings.RecentWorlds));
        Assert.True(form.RefreshWorldPicker(backup));
        Assert.True(form.RefreshWorldPicker());
        Assert.Equal(backup, form.Find<ComboBox>("comboBoxWorldFilePath").SelectedItem);
        Assert.Empty(form.Find<TreeView>("worldSummary").Nodes);
        await form.RunWorker("buttonLoadInformation");
        Assert.Null(form.Error);
        Assert.Equal("Earlier World", form.Find<TreeView>("worldSummary").Nodes[0].Text);
        Assert.False(form.Find<Button>("buttonCopySeed").Visible);
        form.SelectTab("tabPageDrawWorld");
        await form.RunWorker("buttonDrawWorld");
        Assert.Null(form.Error);
        Assert.True(File.Exists(Path.ChangeExtension(backup, ".png")));
        Assert.False(File.Exists(Path.ChangeExtension(WorldPath, ".png")));
        Assert.Equal([backup, WorldPath], Settings.RecentWorlds);
        Assert.Equal("Earlier World", form.Find<TreeView>("worldSummary").Nodes[0].Text);
    });

    [Fact]
    public Task LoadInformationShowsDresserNamesAndMatchingIcons() => RunForm(async form =>
    {
        WorldFixture.Write(WorldPath, 329, 7, 9, dressers: true);
        form.Find<CheckBox>("checkBoxShowChestTypes").Checked = true;
        form.SelectTab("tabPageWorldInformation");
        await form.RunWorker("buttonLoadInformation");
        Assert.Null(form.Error);
        var tree = form.Find<TreeView>("treeViewChestInformation");
        Assert.NotNull(tree.ImageList);
        Assert.Equal("Pink Dungeon Dresser at (60,180)", tree.Nodes[0].Text);
        Assert.Equal("Obsidian Dresser at (100,180)", tree.Nodes[1].Text);
        Assert.Equal((int)ChestType.ObsidianDresser + 1, tree.Nodes[1].ImageIndex);
        Assert.True(tree.Nodes[1].ImageIndex < tree.ImageList.Images.Count);
        Assert.Empty(tree.Nodes[1].Nodes);
    });

    [Fact]
    public Task ClosingProgressCannotReleaseTheWorldWhileLoading() => RunForm(async form =>
    {
        form.SelectTab("tabPageWorldInformation");
        await form.RunWorker("buttonLoadInformation", tryClose: true);
        Assert.Null(form.Error);
        Assert.Equal(2, form.Find<TreeView>("treeViewChestInformation").Nodes.Count);
    });

    [Fact]
    public Task FilterEditsRefreshLoadedChestsWithoutRereadingTheWorld() => RunForm(async form =>
    {
        form.SelectTab("tabPageWorldInformation");
        await form.RunWorker("buttonLoadInformation");
        Assert.Null(form.Error);
        var tree = form.Find<TreeView>("treeViewChestInformation");
        Assert.Equal(2, tree.Nodes.Count);
        using var locked = File.Open(WorldPath, FileMode.Open, FileAccess.Read, FileShare.None);
        form.SelectTab("tabPageChestFinder");
        var filter = form.Find<CheckBox>("checkBoxFilterChests");
        var available = form.Find<ListBox>("lstAvailableItems");
        var selected = form.Find<ListBox>("lstFilteredItems");
        Assert.False(available.Enabled);
        filter.Checked = true;
        Assert.True(available.Enabled);
        form.Find<CheckBox>("checkBoxShowNormalItems").Checked = true;
        available.SelectedItem = "Life Crystal";
        Raise(available, "OnDoubleClick", EventArgs.Empty);
        Assert.Equal("Life Crystal", Assert.Single(selected.Items.Cast<string>()));
        Assert.DoesNotContain("Life Crystal", available.Items.Cast<string>());
        form.SelectTab("tabPageWorldInformation");
        Assert.Equal("Chest at (60,180)", Assert.Single(tree.Nodes.Cast<TreeNode>()).Text);
        form.SelectTab("tabPageChestFinder");
        selected.SelectedIndex = 0;
        Raise(selected, "OnKeyDown", new KeyEventArgs(Keys.Delete));
        Assert.Empty(selected.Items);
        Assert.Contains("Life Crystal", available.Items.Cast<string>());
        form.SelectTab("tabPageWorldInformation");
        Assert.Empty(tree.Nodes);
        form.SelectTab("tabPageChestFinder");
        filter.Checked = false;
        form.SelectTab("tabPageWorldInformation");
        Assert.Equal(2, tree.Nodes.Count);
    });

    // Raise the control events, not the form's handlers. No desktop input or focus is needed.
    private static void Raise(Control control, string name, EventArgs args) =>
        typeof(Control).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(control, [args]);

    [Fact]
    public Task PresetSelectionRestoresMarkerChecksAndCrop() => RunForm(form =>
    {
        var presets = form.Find<ComboBox>("comboBoxSettings");
        var delete = form.Find<Button>("buttonSettingsDelete");
        var crop = form.Find<ComboBox>("comboBoxCropImage");
        var colors = form.Find<CheckBox>("checkBoxOfficialColors");
        var tree = form.Find<TreeView>("treeViewMarkerList");
        TreeNode Heart() => tree.Nodes.Cast<TreeNode>().SelectMany(n => n.Nodes.Cast<TreeNode>())
            .Single(n => n.Text == "Heart");

        Assert.False(delete.Enabled);
        presets.SelectedItem = "Cropped";
        Assert.True(delete.Enabled);
        crop.SelectedIndex = 2;
        colors.Checked = false;
        Assert.False(Settings.OfficialColors);
        form.SelectTab("tabPageMarkers");
        var heart = Heart();
        heart.Parent!.Expand();
        tree.SelectedNode = heart;
        Raise(tree, "OnKeyPress", new KeyPressEventArgs(' '));
        Assert.False(heart.Checked);
        Assert.False(Settings.DrawMarker(MarkerType.Heart));
        Assert.Equal((int)CheckState.Indeterminate, heart.Parent.StateImageIndex);
        presets.SelectedItem = "Default";
        Assert.True(Heart().Checked);
        Assert.Equal(0, crop.SelectedIndex);
        Assert.True(colors.Checked);
        presets.SelectedItem = "Cropped";
        Assert.False(Heart().Checked);
        Assert.Equal(2, crop.SelectedIndex);
        Assert.False(colors.Checked);
        delete.PerformClick();
        Assert.Equal("Default", presets.SelectedItem);
        Assert.False(delete.Enabled);
        Assert.True(Heart().Checked);
        return Task.CompletedTask;
    }, addPreset: true);

    [Fact]
    public Task InvalidWorldReportsFailureThenAllowsRetry()
    {
        string invalid = Path.Combine(Temp.FullName, "Invalid.wld");
        File.WriteAllBytes(invalid, BitConverter.GetBytes(87));
        return RunForm(async form =>
        {
            var worlds = form.Find<ComboBox>("comboBoxWorldFilePath");
            worlds.SelectedItem = invalid;
            Assert.Equal("World Name: Not a valid World file", form.Find<Label>("labelWorldName").Text);
            form.SelectTab("tabPageWorldInformation");
            await form.RunWorker("buttonLoadInformation");
            Assert.NotNull(form.Error);
            Assert.Contains("old version", form.Error.Message);
            Assert.Empty(form.Find<TreeView>("treeViewChestInformation").Nodes);
            worlds.SelectedItem = WorldPath;
            await form.RunWorker("buttonLoadInformation");
            Assert.Null(form.Error);
            Assert.Equal(2, form.Find<TreeView>("treeViewChestInformation").Nodes.Count);
        });
    }

    [Fact]
    public Task InteractiveOutputFollowsTheSelectedBackupAndRecoversAfterSaveFailure() => RunForm(async form =>
    {
        var output = form.Find<TextBox>("textBoxOutputFile");
        var option = form.Find<CheckBox>("checkBoxInteractiveMap");
        var draw = form.Find<Button>("buttonDrawWorld");
        output.Text = Path.ChangeExtension(WorldPath, ".HTML");
        Assert.True(option.Checked);
        Assert.Contains("chest and dresser contents and sign text", draw.Text);
        Assert.Contains("hidden layers", draw.Text);
        form.Find<ComboBox>("comboBoxCropImage").SelectedIndex = 1;
        var backup = WorldPath + ".bak";
        WorldFixture.Write(backup, 176, worldName: "Earlier World");
        Assert.True(form.RefreshWorldPicker(backup));
        var expected = Path.ChangeExtension(backup, ".html");
        Assert.Equal(expected, output.Text);
        form.SelectTab("tabPageWorldInformation");
        await form.RunWorker("buttonLoadInformation");
        Assert.Null(form.Error);
        Assert.False(File.Exists(expected));
        form.SelectTab("tabPageDrawWorld");
        output.Text = Path.Combine(Temp.FullName, "missing", "map.html");
        await form.RunWorker("buttonDrawWorld");
        Assert.IsType<DirectoryNotFoundException>(form.Error);
        Assert.True(option.Enabled);
        output.Text = expected;
        await form.RunWorker("buttonDrawWorld");
        Assert.Null(form.Error);
        Assert.Contains("\"name\":\"Earlier World\"", File.ReadAllText(expected));
        Assert.Equal(new Size(431, 371), form.Find<PictureBox>("pictureBox").Image!.Size);
        form.Find<ComboBox>("comboBoxWorldFilePath").SelectedItem = WorldPath;
        Assert.Null(form.Find<PictureBox>("pictureBox").Image);
        Assert.Empty(form.Find<TreeView>("worldSummary").Nodes);
        Assert.Equal(Path.ChangeExtension(WorldPath, ".html"), output.Text);
        Raise(option, "OnClick", EventArgs.Empty);
        Assert.Equal(Path.ChangeExtension(WorldPath, ".png"), output.Text);
        Assert.Equal("Draw World", draw.Text);
        Assert.Equal(1, Settings.CropImageUsing);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ClassicReservesFooterSpaceOnlyWhenShowingCoffee(bool showCoffee) => RunForm(form =>
    {
        var tabs = form.Find<TabControl>("tabControlSettings");
        var link = form.Find<LinkLabel>("linkLabelCoffee");
        foreach (var size in new[] { form.Size, form.MinimumSize, new Size(900, 700) })
        {
            form.Size = size;
            foreach (TabPage tab in tabs.TabPages)
            {
                tabs.SelectedTab = tab;
                Assert.Equal(showCoffee, link.Visible);
                if (!showCoffee)
                {
                    Assert.InRange(form.ClientSize.Height - tabs.Bottom, -2, 6);
                    continue;
                }
                Assert.True(link.Top >= tabs.Bottom);
                Assert.True(form.ClientRectangle.Contains(link.Bounds), $"Footer {link.Bounds}, tabs {tabs.Bounds}, client {form.ClientRectangle}");
                Assert.InRange(form.ClientSize.Width - link.Left - link.Right, -1, 1);
            }
        }
        return Task.CompletedTask;
    }, showCoffee: showCoffee);

    [Fact]
    public Task InteractiveOutputSwitchesFormatsWithoutChangingPngDefault() => RunForm(async form =>
    {
        form.SelectTab("tabPageDrawWorld");
        var option = form.Find<CheckBox>("checkBoxInteractiveMap");
        var output = form.Find<TextBox>("textBoxOutputFile");
        Assert.False(option.Checked);
        Assert.True(option.Right < form.Find<Button>("buttonBrowseOutput").Left);
        Raise(option, "OnClick", EventArgs.Empty);
        Assert.True(option.Checked);
        Assert.Equal(Path.ChangeExtension(WorldPath, ".html"), output.Text);
        await form.RunWorker("buttonDrawWorld");
        Assert.Null(form.Error);
        Assert.StartsWith("<!doctype html>", File.ReadAllText(output.Text));
        Assert.False(File.Exists(Path.ChangeExtension(WorldPath, ".png")));
        output.Text = MapPath;
        Assert.False(option.Checked);
        await form.RunWorker("buttonDrawWorld");
        Assert.Null(form.Error);
        using var png = new Bitmap(MapPath);
        Assert.Equal(new Size(480, 420 + 34), png.Size);
        using var preview = form.Find<PictureBox>("pictureBox").Image;
    });

    [Fact]
    public Task EnhancedChecklistsHandleScrollingAndResizeDuringTeardown() => RunForm(form =>
    {
        var map = MapDocument.Open(WorldPath).Map;
        var spawn = map.layers.Single(l => l.name == "Spawn");
        var populated = map with
        {
            layers = Enumerable.Range(1, 40).Select(i => spawn with { name = $"New marker {i}", visible = true }).ToArray()
        };
        using var marked = EnhancedPng.Render(populated);
        EnhancedPng.Save(MapPath, populated, marked);
        using var editor = new EnhancedMapForm(MapPath) { TopLevel = false };
        var preview = editor.Controls.OfType<PictureBox>().Single();
        var initial = preview.Image;
        form.Parent!.Controls.Add(editor);
        editor.Show();
        Assert.Same(initial, preview.Image);
        editor.Height += 100;
        foreach (string name in new[] { "Layers", "Chest items" })
        {
            var list = Assert.IsType<ListView>(Assert.Single(editor.Controls.Find(name, true)));
            Assert.True(list.IsHandleCreated);
            Assert.InRange(list.Columns[0].Width, 1, list.ClientSize.Width);
            if (name == "Layers") Assert.Equal(40, list.CheckedItems.Count);
            // Native teardown can deliver another resize after ListView has removed its columns.
            list.Columns.Clear();
            list.Height -= 10;
        }
        editor.Close();
        Assert.True(editor.IsDisposed);
        return Task.CompletedTask;
    });

    [Fact]
    public Task EnhancedPngCanBeEditedAndSavedAsANewFileWithoutTheWorld() => RunForm(async form =>
    {
        var option = form.Find<CheckBox>("checkBoxEnhancedPng");
        var html = form.Find<CheckBox>("checkBoxInteractiveMap");
        var output = form.Find<TextBox>("textBoxOutputFile");
        Assert.False(option.Checked);
        var open = form.Find<Button>("buttonOpenEnhancedPng");
        Assert.True(option.Right < open.Left && open.Right < form.Find<Button>("buttonBrowseOutput").Left);
        Raise(html, "OnClick", EventArgs.Empty);
        Raise(option, "OnClick", EventArgs.Empty);
        Assert.True(option.Checked);
        Assert.False(html.Checked);
        Assert.Contains("Not private", form.Find<Button>("buttonDrawWorld").Text);
        Assert.Equal(Path.ChangeExtension(WorldPath, ".enhanced.png"), output.Text);
        await form.RunWorker("buttonDrawWorld");
        Assert.Null(form.Error);
        File.Delete(WorldPath);
        byte[] source = File.ReadAllBytes(output.Text);
        using var editor = new EnhancedMapForm(output.Text) { TopLevel = false };
        form.Parent!.Controls.Add(editor);
        editor.Show();
        var layers = (ListView)editor.Controls.Find("Layers", true).Single();
        var filter = editor.Controls.Find("Chest items", true).Single().Parent!.Controls.OfType<CheckBox>().Single();
        var items = (ListView)editor.Controls.Find("Chest items", true).Single();
        foreach (ListViewItem layer in layers.Items) layer.Checked = false;
        string plain = Path.Combine(Temp.FullName, "Clean.png");
        editor.SaveCopy(plain, false);
        var clean = EnhancedPng.Load(plain);
        Assert.All(clean.layers, l => Assert.False(l.visible));
        using var terrainStream = new MemoryStream(clean.terrain);
        using var terrain = new Bitmap(terrainStream);
        using var empty = new Bitmap(plain);
        EnhancedPngTests.EqualMapPixels(terrain, empty);
        foreach (ListViewItem layer in layers.Items)
            layer.Checked = layer.Text.Contains("Chest");
        filter.Checked = true;
        items.Items.Cast<ListViewItem>().Single(i => i.Text == "Life Crystal").Checked = true;
        Assert.Throws<IOException>(() => editor.SaveCopy(output.Text, false));
        editor.SaveCopy(MapPath, false);
        var copy = EnhancedPng.Load(MapPath);
        Assert.Equal(["Life Crystal"], copy.chestFilter);
        using var decoded = new Bitmap(MapPath);
        using var reopened = EnhancedPng.Render(copy);
        EnhancedPngTests.EqualMapPixels(reopened, decoded);
        using var restored = new EnhancedMapForm(MapPath) { TopLevel = false };
        form.Parent.Controls.Add(restored);
        restored.Show();
        var savedItems = (ListView)restored.Controls.Find("Chest items", true).Single();
        Assert.True(savedItems.Enabled);
        Assert.Equal("Life Crystal", Assert.Single(savedItems.CheckedItems.Cast<ListViewItem>()).Text);
        EnhancedPngTests.EqualMapPixels((Bitmap)restored.Controls.OfType<PictureBox>().Single().Image!, decoded);
        Assert.Equal(terrain.GetPixel(100, 180), decoded.GetPixel(100, 180));
        Assert.NotEqual(terrain.GetPixel(60, 180), decoded.GetPixel(60, 180));
        Assert.Equal(source, File.ReadAllBytes(output.Text));
        editor.SaveCopy(Path.ChangeExtension(MapPath, ".html"), true);
        Assert.Contains("\"chestFilter\":[\"Life Crystal\"]", File.ReadAllText(Path.ChangeExtension(MapPath, ".html")));
        form.Find<PictureBox>("pictureBox").Image?.Dispose();
    });

    [Theory]
    [InlineData("My map", "My map.png")]
    [InlineData("My map.PNG", "My map.PNG")]
    public Task DrawUsesSelectedCropAndOutputName(string name, string fileName) => RunForm(async form =>
    {
        form.SelectTab("tabPageDrawWorld");
        var output = form.Find<TextBox>("textBoxOutputFile");
        Assert.Equal(Path.ChangeExtension(WorldPath, ".png"), output.Text);
        output.Text = Path.Combine(Temp.FullName, name);
        form.Find<ComboBox>("comboBoxCropImage").SelectedIndex = 1;
        Assert.False(form.Find<CheckBox>("checkBoxOpenImage").Checked);
        await form.RunWorker("buttonDrawWorld");
        Assert.Null(form.Error);
        string expected = Path.Combine(Temp.FullName, fileName);
        Assert.Equal(expected, output.Text);
        using var png = new Bitmap(expected);
        Assert.Equal(new Size(431, 371 + 34), png.Size);
        Assert.Equal(0x976B4B, png.GetPixel(0, 0).ToArgb() & 0xffffff);
        using var preview = form.Find<PictureBox>("pictureBox").Image;
        Assert.NotNull(preview);
        EnhancedPngTests.EqualMapPixels((Bitmap)preview, png);
    });
}
