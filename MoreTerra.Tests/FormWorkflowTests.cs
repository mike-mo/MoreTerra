using System.Reflection;
using MoreTerra.Structures;

namespace MoreTerra.Tests;

public sealed class FormWorkflowTests : AppTest
{
    private sealed class TestForm : FormWorldView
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

    private Task RunForm(Func<TestForm, Task> test, bool addPreset = false)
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
                using var form = new TestForm { TopLevel = false };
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
            Assert.Equal(318, Assert.IsType<WorldHeader>(grid.SelectedObject).ReleaseNumber);
            Assert.Equal(2, tree.Nodes.Count);
            Assert.Equal("Life Crystal", tree.Nodes[0].Nodes[2].Text);
            worlds.SelectedItem = other;
            Assert.Equal("World Name: Second World", form.Find<Label>("labelWorldName").Text);
            Assert.Equal(Path.ChangeExtension(other, ".png"), form.Find<TextBox>("textBoxOutputFile").Text);
            Assert.Null(preview.Image);
            Assert.Null(grid.SelectedObject);
            Assert.Empty(tree.Nodes);
            form.SelectTab("tabPageChestFinder");
            form.Find<CheckBox>("checkBoxFilterChests").Checked = true;
            form.Find<CheckBox>("checkBoxFilterChests").Checked = false;
            form.SelectTab("tabPageWorldInformation");
            Assert.Empty(tree.Nodes);
            await form.RunWorker("buttonLoadInformation");
            Assert.Null(form.Error);
            Assert.Equal(191, Assert.IsType<WorldHeader>(grid.SelectedObject).ReleaseNumber);
            Assert.Equal(2, tree.Nodes.Count);
        });
    }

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
        Assert.Equal(new Size(431, 371), png.Size);
        Assert.Equal(0x976B4B, png.GetPixel(0, 0).ToArgb() & 0xffffff);
        using var preview = form.Find<PictureBox>("pictureBox").Image;
        Assert.NotNull(preview);
        Assert.Equal(png.Size, preview.Size);
    });
}
