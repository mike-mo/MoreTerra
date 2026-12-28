using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MoreTerra.Structures;

namespace MoreTerra;

public partial class FormWorldView
{
    private void InitializeWorldSummary()
    {
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var summary = new TabPage("Summary") { UseVisualStyleBackColor = true };
        var details = new TabPage("Details");
        var tree = new TreeView
        {
            Name = "worldSummary", Dock = DockStyle.Fill, AccessibleName = "World summary"
        };
        var seedRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Visible = false
        };
        seedRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        seedRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var seed = new TextBox
        {
            Name = "worldSeed", AccessibleName = "World seed", ReadOnly = true,
            Anchor = AnchorStyles.Left | AnchorStyles.Right
        };
        var copy = new Button
        {
            Name = "buttonCopySeed", Text = "Copy seed", AutoSize = true, UseVisualStyleBackColor = true
        };
        seedRow.Controls.Add(seed);
        seedRow.Controls.Add(copy);
        summary.Controls.Add(tree);
        summary.Controls.Add(seedRow);
        details.Controls.Add(worldPropertyGrid);
        tabs.TabPages.Add(summary);
        tabs.TabPages.Add(details);
        worldInfoGroupBox.Controls.Add(tabs);

        copy.Click += (_, _) =>
        {
            try
            {
                CopyWorldSeed(seed.Text);
            }
            catch (ExternalException ex)
            {
                MessageBoxShow("Could not copy the seed. Select the text and press Ctrl+C to try again."
                    + Environment.NewLine + ex.Message, "Clipboard unavailable", MessageBoxButtons.OK,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1);
            }
        };

        // Follow the existing grid's load and clear lifecycle, including world changes.
        worldPropertyGrid.SelectedObjectsChanged += (_, _) =>
        {
            tree.Nodes.Clear();
            seed.Clear();
            seedRow.Visible = false;
            if (worldPropertyGrid.SelectedObject is not WorldHeader header) return;

            if (!string.IsNullOrWhiteSpace(header.Seed))
            {
                seed.Text = header.Seed;
                seedRow.Visible = true;
            }
            PopulateSummary(tree, header);
        };
    }

    protected virtual void CopyWorldSeed(string value) => Clipboard.SetText(value);

    private static void PopulateSummary(TreeView tree, WorldHeader header)
    {
        var world = tree.Nodes.Add(header.Name);
        world.Nodes.Add(header.TerrariaSeries == null
            ? $"File version: {header.ReleaseNumber}"
            : $"Terraria {header.TerrariaSeries}.x (file {header.ReleaseNumber})");
        world.Nodes.Add("Difficulty: " + header.DifficultyName);
        world.Nodes.Add("Hardmode: " + YesNo(header.HardMode));
        world.Nodes.Add($"Size: {header.MaxTiles.X} x {header.MaxTiles.Y}");
        if (header.Created is DateTime created) world.Nodes.Add($"Created: {created.ToLocalTime():g}");
        if (header.LastPlayed is DateTime played) world.Nodes.Add($"Last played: {played.ToLocalTime():g}");
        world.Expand();

        var progress = header.Progress;
        if (progress.Incomplete) tree.Nodes.Add("Some progression data is unreadable.");
        AddFlags("World modifiers", progress.Modifiers);
        AddFlags("Bosses and pillars defeated", progress.Bosses);
        AddFlags("NPCs rescued", progress.Rescued);
        AddFlags("Pet licenses purchased", progress.Pets);
        AddFlags("Town slimes unlocked", progress.TownSlimes);
        var ores = tree.Nodes.Add("Ore variants");
        if (progress.BasicOres != null) AddOres("Basic", progress.BasicOres);
        AddOres("Hardmode", header.OreTiers);

        static string YesNo(bool value) => value ? "Yes" : "No";

        void AddFlags(string title, IReadOnlyDictionary<string, bool> flags)
        {
            if (flags.Count == 0) return;
            var group = tree.Nodes.Add($"{title} ({flags.Values.Count(value => value)})");
            foreach (var (name, value) in flags)
                group.Nodes.Add($"{name}: {YesNo(value)}");
        }

        void AddOres(string title, IReadOnlyList<int> variants)
        {
            for (int i = 0; i < variants.Count; i++)
            {
                int id = variants[i];
                ores.Nodes.Add($"{title} tier {i + 1}: {OreName(id)}");
            }
        }
    }

    internal static string OreName(int id) => id switch
    {
        -1 => "Not set",
        6 or 7 or 8 or 9 or 107 or 108 or 111 or 166 or 167 or 168 or 169 or 221 or 222 or 223
            when Global.Instance.Info.Tiles.TryGetValue(id, out var tile) => tile.markerName,
        _ => $"Unknown (tile {id})"
    };
}
