using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MoreTerra.Utilities;
using static MoreTerra.Utilities.InteractiveMap;

namespace MoreTerra;

internal sealed class EnhancedMapForm : Form
{
    private readonly Map original;
    private readonly PictureBox preview = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom };
    private readonly ListView layers = Checklist("Layers");
    private readonly ListView items = Checklist("Chest items");
    private readonly CheckBox filter = new() { Text = "Only chests with checked items", AutoSize = true };
    private readonly ComboBox scope = FormWorldView.CreateMarkerScope();
    private readonly ListViewItem pinsLayer;
    private bool changingLayers;
    private bool changedFilter;

    private static ListView Checklist(string name)
    {
        var list = new ListView
        {
            Name = name, AccessibleName = name, CheckBoxes = true, View = View.Details,
            HeaderStyle = ColumnHeaderStyle.None, FullRowSelect = true, Dock = DockStyle.Fill
        };
        list.Columns.Add(name);
        list.Resize += (_, _) =>
        {
            // Native auto-sizing can repeatedly toggle scrollbars. Columns disappear before the last resize.
            if (!list.Disposing && !list.IsDisposed && list.Columns.Count > 0 &&
                list.Columns[0].Width != list.ClientSize.Width)
                list.Columns[0].Width = list.ClientSize.Width;
        };
        return list;
    }

    internal EnhancedMapForm(string path)
    {
        original = EnhancedPng.Load(path);
        if (original.CompatibilityWarning != null)
            Shown += (_, _) => MessageBox.Show(this, original.CompatibilityWarning, "Some map data was skipped",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        Text = "MoreTerra Enhanced PNG | " + original.name;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(760, 500);
        Size = new Size(1080, 660);
        AutoScaleMode = AutoScaleMode.Font;
        foreach (var layer in original.layers)
            layers.Items.Add(new ListViewItem(layer.name == "Pins" ? "Pins (marker)" : layer.name) { Checked = layer.visible });
        if (original.pins != null)
            pinsLayer = layers.Items.Add(new ListViewItem("Pins") { Checked = true });
        filter.Checked = original.chestFilter != null;
        items.Enabled = filter.Checked;
        var selected = original.chestFilter?.ToHashSet();
        var names = original.layers.SelectMany(l => l.markers).SelectMany(m => m.items ?? [])
            .Select(i => i.name).Concat(original.chestFilter ?? []).Distinct().Order();
        foreach (string name in names)
            items.Items.Add(new ListViewItem(name) { Checked = selected?.Contains(name) == true });

        var sidebar = new TableLayoutPanel { Dock = DockStyle.Left, Width = 245, RowCount = 4, ColumnCount = 1 };
        sidebar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        sidebar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        var show = new Button { Text = "Show all", AutoSize = true };
        var hide = new Button { Text = "Hide all", AutoSize = true };
        buttons.Controls.AddRange([show, hide]);
        sidebar.Controls.Add(buttons);
        sidebar.Controls.Add(layers);
        sidebar.Controls.Add(filter);
        sidebar.Controls.Add(items);
        if (pinsLayer != null)
        {
            var pins = new ListBox { Dock = DockStyle.Fill, AccessibleName = "Shared pins", HorizontalScrollbar = true };
            foreach (var pin in original.pins) pins.Items.Add($"{pin.x}, {pin.y}: {pin.name}");
            sidebar.RowCount += 2;
            sidebar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
            sidebar.Controls.Add(new Label { Text = "Shared pins (tile coordinates)", AutoSize = true });
            sidebar.Controls.Add(pins);
        }

        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(4) };
        var save = new Button { Text = "Save MoreTerra Enhanced PNG copy...", AutoSize = true };
        var html = new Button { Text = "Export Interactive HTML...", AutoSize = true };
        var disclosure = new Label { AutoSize = true, Anchor = AnchorStyles.Left };
        void UpdateDisclosure()
        {
            bool all = scope.SelectedIndex == (int)MapOutput.MarkerScope.All;
            disclosure.Text = scope.SelectedIndex == (int)MapOutput.MarkerScope.None ? "Terrain only." :
                (all ? "Includes hidden markers. " : "") + "Included markers share full inventories and sign text." +
                (pinsLayer != null && (all || pinsLayer.Checked) ? " Includes pin names and locations." : "");
        }
        scope.SelectedIndexChanged += (_, _) => UpdateDisclosure();
        UpdateDisclosure();
        actions.Controls.AddRange([scope, save, html, disclosure]);
        Controls.AddRange([preview, sidebar, actions]);
        show.Click += (_, _) => SetLayers(true);
        hide.Click += (_, _) => SetLayers(false);
        // Native lists raise ItemChecked while rows are still being assigned indexes.
        Load += (_, _) =>
        {
            layers.ItemChecked += (_, _) => { UpdateDisclosure(); UpdatePreview(); };
            items.ItemChecked += (_, _) => { changedFilter = true; UpdatePreview(); };
        };
        filter.CheckedChanged += (_, _) => { changedFilter = true; items.Enabled = filter.Checked; UpdatePreview(); };
        save.Click += (_, _) => SaveCopy(false);
        html.Click += (_, _) => SaveCopy(true);
        preview.Image = EnhancedPng.Render(original);
    }

    private void SetLayers(bool visible)
    {
        changingLayers = true;
        foreach (ListViewItem item in layers.Items) item.Checked = visible;
        changingLayers = false;
        UpdatePreview();
    }

    private Map Selection(bool all = false) => original with
    {
        pins = all || pinsLayer?.Checked == true ? original.pins : null,
        layers = original.layers.Select((layer, i) => layer with { visible = layers.Items[i].Checked }).ToArray(),
        selectedChests = !changedFilter ? original.selectedChests : filter.Checked ? null :
            original.layers.Where(l => l.group == "Containers").SelectMany(l => l.markers)
                .Where(m => m.items != null).Select(m => new[] { m.x, m.y }).ToArray(),
        chestFilter = filter.Checked ? items.CheckedItems.Cast<ListViewItem>().Select(i => i.Text).ToArray() : null
    };

    private void UpdatePreview()
    {
        if (changingLayers) return;
        Image previous = preview.Image;
        preview.Image = EnhancedPng.Render(Selection());
        previous?.Dispose();
    }

    private void SaveCopy(bool html)
    {
        using var dialog = new SaveFileDialog
        {
            Title = html ? "Export Interactive HTML" : "Save MoreTerra Enhanced PNG copy",
            Filter = html ? "Interactive map (*.html)|*.html" : "MoreTerra Enhanced PNG (*.png)|*.png",
            RestoreDirectory = true,
            OverwritePrompt = false
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            scope.SelectedIndex = 0;
            return;
        }
        try
        {
            SaveCopy(dialog.FileName, html);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ExternalException)
        {
            MessageBox.Show(this, ex.Message, "Could not save map copy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    internal void SaveCopy(string path, bool html)
    {
        var choice = (MapOutput.MarkerScope)scope.SelectedIndex;
        scope.SelectedIndex = 0;
        var map = MapOutput.ForSharing(Selection(choice == MapOutput.MarkerScope.All), choice);
        if (!path.EndsWith(html ? ".html" : ".png", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Choose a new file with the selected extension.");
        if (html)
        {
            InteractiveMap.Write(path, map, newFile: true);
        }
        else
        {
            using var marked = EnhancedPng.Render(map);
            EnhancedPng.Save(path, map, marked, newFile: true);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) preview.Image?.Dispose();
        base.Dispose(disposing);
    }
}
