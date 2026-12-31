using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MoreTerra.Utilities;

namespace MoreTerra;

public partial class FormWorldView
{
    private readonly CheckBox interactiveOutput = new()
    {
        Name = "checkBoxInteractiveMap",
        AutoSize = true,
        Text = "Interactive &HTML",
        TabIndex = 7
    };

    private readonly CheckBox enhancedOutput = new()
    {
        Name = "checkBoxEnhancedPng",
        AutoSize = true,
        Text = "&MoreTerra Enhanced PNG",
        TabIndex = 8
    };
    private bool renderEnhanced;
    private readonly ComboBox markerScope = CreateMarkerScope();

    internal static ComboBox CreateMarkerScope()
    {
        var choice = new ComboBox
        {
            Name = "markerScope", AccessibleName = "Markers stored in this file",
            DropDownStyle = ComboBoxStyle.DropDownList, Width = 132
        };
        choice.Items.AddRange(["Visible markers", "No markers", "All markers"]);
        choice.SelectedIndex = 0;
        return choice;
    }
    private string MapExtension => interactiveOutput.Checked ? ".html" : ".png";
    private string SuggestedExtension => enhancedOutput.Checked ? ".enhanced.png" : MapExtension;

    private void SetupMapOutput()
    {
        groupBoxImageOutput.Text = "Map Output";
        markerScope.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        markerScope.Visible = false;
        markerScope.TabIndex = buttonDrawWorld.TabIndex;
        buttonDrawWorld.Parent.Controls.Add(markerScope);
        markerScope.Location = new Point(buttonDrawWorld.Left,
            buttonDrawWorld.Top + (buttonDrawWorld.Height - markerScope.Height) / 2);
        markerScope.SelectedIndexChanged += (_, _) => UpdateExportButton();
        var open = new Button
        {
            Name = "buttonOpenEnhancedPng",
            Text = "&Open MoreTerra Enhanced PNG...",
            AutoSize = true,
            Height = buttonBrowseOutput.Height,
            TabIndex = 9
        };
        open.Click += OpenEnhancedPng;
        groupBoxImageOutput.Controls.AddRange([interactiveOutput, enhancedOutput, open]);
        interactiveOutput.Location = new Point(textBoxOutputFile.Left,
            buttonBrowseOutput.Top + (buttonBrowseOutput.Height - interactiveOutput.Height) / 2);
        enhancedOutput.Location = new Point(interactiveOutput.Right + 8, interactiveOutput.Top);
        open.Location = new Point(enhancedOutput.Right + 8, buttonBrowseOutput.Top);
        buttonBrowseOutput.SetBounds(buttonBrowseOutput.Right - 76, buttonBrowseOutput.Top, 76, buttonBrowseOutput.Height);
        interactiveOutput.Click += ChangeMapExtension;
        enhancedOutput.Click += ChangeMapExtension;
        textBoxOutputFile.TextChanged += (_, _) =>
        {
            string path = textBoxOutputFile.Text;
            if (IsHtmlMap(path) || path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                interactiveOutput.Checked = IsHtmlMap(path);
        };
        interactiveOutput.CheckedChanged += OutputChanged;
        enhancedOutput.CheckedChanged += OutputChanged;
    }

    private void OutputChanged(object sender, EventArgs e)
    {
        if (sender == interactiveOutput && interactiveOutput.Checked) enhancedOutput.Checked = false;
        if (sender == enhancedOutput && enhancedOutput.Checked) interactiveOutput.Checked = false;
        markerScope.SelectedIndex = 0;
        UpdateExportButton();
        checkBoxOpenImage.Text = interactiveOutput.Checked ? "Open in browser" : "Open World image when done";
    }

    private void UpdateExportButton()
    {
        bool sharing = enhancedOutput.Checked || interactiveOutput.Checked;
        markerScope.Visible = sharing;
        int left = sharing ? markerScope.Right + 8 : markerScope.Left;
        buttonDrawWorld.SetBounds(left, buttonDrawWorld.Top, buttonDrawWorld.Right - left, buttonDrawWorld.Height);
        string format = enhancedOutput.Checked ? "Enhanced PNG" : "Interactive HTML";
        buttonDrawWorld.Text = !sharing ? "Draw World" : $"Export {format}\n" +
            ((MapOutput.MarkerScope)markerScope.SelectedIndex switch
            {
                MapOutput.MarkerScope.None => "Terrain only. No marker data.",
                MapOutput.MarkerScope.All => "All markers, including hidden inventories and sign text.",
                _ => "Visible markers share full inventories and sign text."
            });
    }

    private void ChangeMapExtension(object sender, EventArgs e)
    {
        string path = textBoxOutputFile.Text;
        if (path.Length == 0) return;
        if (path.EndsWith(".enhanced.png", StringComparison.OrdinalIgnoreCase))
            path = path[..^".enhanced.png".Length];
        else if (IsHtmlMap(path) || path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            path = Path.ChangeExtension(path, null);
        textBoxOutputFile.Text = path + SuggestedExtension;
    }

    private void OpenEnhancedPng(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Open MoreTerra Enhanced PNG",
            Filter = "MoreTerra Enhanced PNG (*.png)|*.png",
            InitialDirectory = SettingsManager.Instance.OutputPreviewDirectory,
            RestoreDirectory = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            using var viewer = new EnhancedMapForm(dialog.FileName);
            viewer.ShowDialog(this);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            MessageBox.Show(this, ex.Message, "Could not open MoreTerra Enhanced PNG", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static bool IsHtmlMap(string path) =>
        string.Equals(Path.GetExtension(path), ".html", StringComparison.OrdinalIgnoreCase);

    private static bool TryOpenMap(string path, out string error)
    {
        if (!IsHtmlMap(path)) return ShellLauncher.TryOpenImage(path, out error);
        string full = Path.GetFullPath(path);
        if (File.Exists(full)) return ShellLauncher.TryOpen(full, out error);
        error = "The interactive map was not found at " + full;
        return false;
    }
}
