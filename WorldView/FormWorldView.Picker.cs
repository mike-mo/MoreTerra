using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MoreTerra;

public partial class FormWorldView
{
    private List<WorldChoice> worldChoices = [];
    private Dictionary<string, string> worldNames = new(StringComparer.OrdinalIgnoreCase);
    private ToolTip worldToolTip;

    private void InitializeWorldPicker()
    {
        // Keep the full path as the combo value for rendering and export, even for duplicate names.
        var picker = comboBoxWorldFilePath;
        picker.DrawMode = DrawMode.OwnerDrawVariable;
        picker.IntegralHeight = false;
        picker.MeasureItem += (_, e) => e.ItemHeight = picker.Font.Height * 3 + 8;
        picker.DrawItem += DrawWorldChoice;
        picker.DropDown += (_, _) =>
        {
            picker.DropDownWidth = Math.Max(picker.Width, Math.Min(Screen.FromControl(picker).WorkingArea.Width,
                picker.Font.Height * 46));
            picker.DropDownHeight = (picker.Font.Height * 3 + 8) * 6 + 2;
        };
        picker.SelectedIndexChanged += WorldSelectionChanged;
        // An automatically selected world only becomes recent when the user chooses or uses it.
        picker.SelectionChangeCommitted += RememberSelectedWorld;
        buttonDrawWorld.Click += RememberSelectedWorld;
        buttonLoadInformation.Click += RememberSelectedWorld;
        buttonBrowseWorld.Click += BrowseWorld;
        worldToolTip = new ToolTip(components);
        labelWorldName.AutoSize = false;
        labelWorldName.AutoEllipsis = true;
        labelWorldName.Width = buttonBrowseWorld.Left - labelWorldName.Left - 4;
        labelWorldName.Height = buttonBrowseWorld.Height;
        labelWorldName.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
        labelWorldName.TextAlign = ContentAlignment.MiddleLeft;
        labelWorldName.UseMnemonic = false;
    }

    private void DrawWorldChoice(object sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0 || e.Index >= worldChoices.Count)
            return;

        var choice = worldChoices[e.Index];
        var bounds = Rectangle.Inflate(e.Bounds, -3, 0);
        const TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
        if (e.State.HasFlag(DrawItemState.ComboBoxEdit))
        {
            TextRenderer.DrawText(e.Graphics, $"{choice.Title} | {Path.GetFileName(choice.FilePath)}",
                e.Font, bounds, e.ForeColor, flags | TextFormatFlags.EndEllipsis);
        }
        else
        {
            bounds.Height = e.Font.Height;
            bounds.Y += 4;
            TextRenderer.DrawText(e.Graphics, choice.Title, e.Font, bounds, e.ForeColor, flags | TextFormatFlags.EndEllipsis);
            bounds.Y += bounds.Height;
            TextRenderer.DrawText(e.Graphics, choice.Summary, e.Font, bounds, e.ForeColor, flags | TextFormatFlags.EndEllipsis);
            bounds.Y += bounds.Height;
            TextRenderer.DrawText(e.Graphics, choice.FilePath, e.Font, bounds, e.ForeColor, flags | TextFormatFlags.PathEllipsis);
        }
        e.DrawFocusRectangle();
    }

    private void BrowseWorld(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Terraria Worlds and Backups|*.wld;*.wld.bak*|Terraria Worlds|*.wld|Terraria Backups|*.wld.bak*",
            Title = "Select World File",
            InitialDirectory = SettingsManager.Instance.InputWorldDirectory,
            RestoreDirectory = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        if (!WorldDiscovery.IsWorldFile(dialog.FileName, out _))
        {
            MessageBox.Show(this, "Select a .wld world or a .wld.bak backup.", "Select World",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!RefreshWorldPicker(dialog.FileName))
            ReportWorldError(new FileNotFoundException("The selected world is no longer available."));
    }

    internal bool RefreshWorldPicker(string selectedFile = null)
    {
        var settings = SettingsManager.Instance;
        string directory = selectedFile == null ? settings.InputWorldDirectory : Path.GetDirectoryName(selectedFile);
        var choices = WorldDiscovery.Find(directory, settings.RecentWorlds, selectedFile);
        int selection = choices.Count == 0 ? -1 : 0;
        if (selectedFile != null)
        {
            selection = choices.FindIndex(c => string.Equals(c.FilePath, selectedFile, StringComparison.OrdinalIgnoreCase));
            if (selection < 0)
                return false;
        }

        var picker = comboBoxWorldFilePath;
        picker.BeginUpdate();
        picker.SelectedIndexChanged -= WorldSelectionChanged;
        try
        {
            picker.Items.Clear();
            worldChoices = choices;
            worldNames = choices.ToDictionary(c => c.FilePath, c => c.Name, StringComparer.OrdinalIgnoreCase);
            picker.Items.AddRange(choices.Select(c => c.FilePath).ToArray());
            picker.SelectedIndex = selection;
        }
        finally
        {
            picker.SelectedIndexChanged += WorldSelectionChanged;
            picker.EndUpdate();
        }
        if (selectedFile != null)
            settings.InputWorldDirectory = directory;
        ApplyWorldSelection(remember: selectedFile != null);
        return true;
    }

    private void WorldSelectionChanged(object sender, EventArgs e) => ApplyWorldSelection(remember: true);

    private void ApplyWorldSelection(bool remember)
    {
        UpdateSelectedWorld();
        int index = comboBoxWorldFilePath.SelectedIndex;
        if (index < 0)
        {
            worldToolTip.SetToolTip(comboBoxWorldFilePath, null);
            return;
        }

        var choice = worldChoices[index];
        worldToolTip.SetToolTip(comboBoxWorldFilePath, $"{choice.Title}\n{choice.Summary}\n{choice.FilePath}");
        if (remember)
            RememberSelectedWorld(this, EventArgs.Empty);
    }

    private void RememberSelectedWorld(object sender, EventArgs e)
    {
        int index = comboBoxWorldFilePath.SelectedIndex;
        if (index >= 0 && worldChoices[index].Details != null && File.Exists(worldChoices[index].FilePath))
            SettingsManager.Instance.RememberWorld(worldChoices[index].FilePath);
    }
}
