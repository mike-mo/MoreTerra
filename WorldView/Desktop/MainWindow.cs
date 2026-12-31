using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using MoreTerra.Utilities;

namespace MoreTerra;

internal sealed class MainWindow : Form
{
    private readonly WebView2 browser = new() { Dock = DockStyle.Fill, AllowExternalDrop = false };
    private readonly WorldCatalog catalog = new();
    private readonly bool showCoffee;
    private MapDocument document;
    private string mapKey;
    private readonly Timer saveTimer = new() { Interval = 350 };
    private MapPreferences unsaved;
    private bool busy;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    internal MainWindow(bool showCoffee)
    {
        this.showCoffee = showCoffee;
        Text = $"MoreTerra {Application.ProductVersion}";
        Icon = Properties.Resources.AppIcon;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = LogicalToDeviceUnits(new Size(560, 520));
        var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
        var initial = LogicalToDeviceUnits(new Size(1410, 960));
        Size = new Size(Math.Min(initial.Width, screen.Width), Math.Min(initial.Height, screen.Height));
        Controls.Add(browser);
        saveTimer.Tick += (_, _) =>
        {
            try { FlushPreferences(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
            {
                WarnPreferences(ex);
            }
        };
        FormClosed += (_, _) => saveTimer.Dispose();
        FormClosing += (_, e) =>
        {
            if (busy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                MessageBox.Show(this, "Wait for the current operation to finish before closing.", Text);
                return;
            }
            try { FlushPreferences(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
            {
                e.Cancel = MessageBox.Show(this, $"Could not save map preferences.\n\n{ex.Message}\n\nClose without saving?",
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes;
            }
        };
    }

    internal static string Page()
    {
        static string Read(string file) => Global.ResourceText("Desktop." + file);
        return Read("Desktop.html").Replace("/*STYLES*/", Read("Desktop.css") + "\n" + Read("Coffee.css"))
            .Replace("/*SCRIPT*/", Read("Viewport.js") + "\n" + MarkerLabels.Script() + "\n" +
                Read("MarkerCategories.js") + "\n" + Read("Desktop.js"))
            .Replace("/*PIN_ICON*/", Convert.ToBase64String(EnhancedPng.PinIcon));
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder:
                Path.Combine(Global.ApplicationRootDirectory, "WebView2"));
            if (IsDisposed) return;
            await browser.EnsureCoreWebView2Async(environment);
            if (IsDisposed) return;
            var core = browser.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.NewWindowRequested += (_, args) => args.Handled = true;
            core.PermissionRequested += (_, args) => args.State = CoreWebView2PermissionState.Deny;
            bool first = true;
            core.NavigationStarting += (_, args) =>
            {
                // NavigateToString starts as a data URI, then commits with about:blank as its source.
                args.Cancel = !first;
                first = false;
            };
            core.WebMessageReceived += (_, args) =>
            {
                if (args.Source != "about:blank") return;
                var request = JsonSerializer.Deserialize<JsonElement>(args.WebMessageAsJson);
                if (request.GetProperty("action").GetString() == "preferences")
                {
                    if (document == null || request.GetProperty("key").GetString() != mapKey) return;
                    try
                    {
                        var state = request.GetProperty("state").Deserialize<MapPreferences>(Json) with { Pins = [] };
                        state.Validate(document.Map);
                        unsaved = state;
                        saveTimer.Stop();
                        saveTimer.Start();
                    }
                    catch (Exception ex) when (ex is JsonException or InvalidDataException) { WarnPreferences(ex); }
                    return;
                }
                if (busy) return;
                // Native modal dialogs need their own message loop outside WebView callbacks.
                BeginInvoke(() => HandleRequest(request));
            };
            core.NavigateToString(Page());
        }
        catch (Exception ex) when (ex is WebView2RuntimeNotFoundException or InvalidOperationException
            or IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            if (IsDisposed) return;
            MessageBox.Show(this, $"MoreTerra needs the Microsoft Edge WebView2 Runtime. Opening Classic instead.\n\n{ex.Message}", Text);
            Hide();
            ShowClassic(null);
            Close();
        }
    }

    [DllImport("user32.dll")]
    private static extern nint SetThreadDpiAwarenessContext(nint context);

    private void ShowClassic(IWin32Window owner)
    {
        // Keep the fixed-pixel Classic dialogs on their original GDI scaling.
        const int DpiUnawareGdiScaled = -5;
        var previous = SetThreadDpiAwarenessContext(DpiUnawareGdiScaled);
        try
        {
            using var classic = new FormWorldView(showCoffee);
            classic.ShowDialog(owner);
        }
        finally
        {
            if (previous != 0) SetThreadDpiAwarenessContext(previous);
        }
    }

    private void WarnPreferences(Exception ex) =>
        browser.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { warning = $"Local changes not saved: {ex.Message}" }));

    private void FlushPreferences()
    {
        saveTimer.Stop();
        if (unsaved == null) return;
        unsaved.SaveView(mapKey, document.Map);
        unsaved = null;
    }

    private async void HandleRequest(JsonElement request)
    {
        if (busy || IsDisposed) return;
        busy = true;
        try
        {
            var response = await Dispatch(request);
            var result = await Task.Run(() => JsonSerializer.Serialize(new { response }, Json));
            if (!IsDisposed) browser.CoreWebView2.PostWebMessageAsJson(result);
        }
        catch (Exception ex) when (ex.GetType() == typeof(Exception) || ex is IOException or InvalidDataException or ArgumentException
            or InvalidOperationException or UnauthorizedAccessException or NotSupportedException
            or JsonException or System.Runtime.InteropServices.ExternalException or FormatException
            or IndexOutOfRangeException or OverflowException or System.Collections.Generic.KeyNotFoundException)
        {
            string error = request.GetProperty("action").GetString() == "refresh"
                ? $"Refresh failed. The previous map is still open. {ex.Message}" : ex.Message;
            if (!IsDisposed) browser.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { error }));
        }
        finally { busy = false; }
    }

    private async Task<object> Dispatch(JsonElement request)
    {
        string TextOf(string key) => request.GetProperty(key).GetString();
        var settings = SettingsManager.Instance;
        switch (TextOf("action"))
        {
            case "library":
                return new { catalog.Dark, settings.LastMapFormat, showCoffee, files = await Task.Run(catalog.List) };
            case "theme":
                catalog.Dark = request.GetProperty("dark").GetBoolean();
                return null;
            case "coffee" when showCoffee:
                if (!ShellLauncher.TryOpen(Global.CoffeeUrl, out string error))
                    throw new InvalidOperationException($"Couldn't open {Global.CoffeeUrl}: {error}");
                return null;
            case "classic":
                ShowClassic(this);
                return await Task.Run(catalog.List);
            case "browse":
                using (var picker = new OpenFileDialog
                {
                    Title = "Open a Terraria world or MoreTerra Enhanced PNG",
                    Filter = "Worlds, backups and MoreTerra Enhanced PNGs|*.wld;*.wld.bak*;*.png|Worlds and backups|*.wld;*.wld.bak*|MoreTerra Enhanced PNG|*.png",
                    InitialDirectory = settings.InputWorldDirectory, RestoreDirectory = true
                })
                {
                    if (picker.ShowDialog(this) != DialogResult.OK) return null;
                    return await Open(picker.FileName);
                }
            case "open":
                return await Open(TextOf("path"));
        }
        if (document == null) throw new InvalidOperationException("Open a map first.");
        switch (TextOf("action"))
        {
            case "refresh":
                return await Open(document.FilePath);
            case "editPin":
                if (TextOf("key") != mapKey) throw new InvalidOperationException("The active map has changed.");
                FlushPreferences();
                return MapPreferences.EditPin(mapKey, document.Map, request.GetProperty("index").GetInt32(),
                    request.GetProperty("original").Deserialize<MapPreferences.Pin>(Json),
                    request.GetProperty("replacement").Deserialize<MapPreferences.Pin>(Json));
            case "copyTile":
                int x = request.GetProperty("x").GetInt32(), y = request.GetProperty("y").GetInt32();
                var map = document.Map;
                if (!InteractiveMap.Bounds(map.width, map.height, map.crop).Contains(x, y))
                    throw new InvalidDataException("Choose a tile inside the map.");
                Clipboard.SetText(FormattableString.Invariant($"{x}, {y}"));
                return null;
            case "favorite":
                catalog.Favorite(document.FilePath, request.GetProperty("favorite").GetBoolean());
                return null;
            case "terrain":
                int tint = request.GetProperty("tint").GetInt32();
                document = await Task.Run(() => document.WithTerrain(tint));
                return document.Map.terrain;
            case "copy":
                Clipboard.SetText(document.Header?.Seed ?? throw new InvalidOperationException("No world seed available."));
                return null;
            case "saveAs":
                using (var save = MapDialog(TextOf("path"), request.GetProperty("format").GetInt32()))
                    return save.ShowDialog(this) == DialogResult.OK ? save.FileName : null;
            case "list":
                var format = TextOf("format");
                if (format is not ("csv" or "xml" or "txt")) throw new InvalidDataException("Invalid list format.");
                var inventories = request.GetProperty("chests").Deserialize<int[]>();
                using (var save = new SaveFileDialog
                {
                    Filter = $"Chest list (*.{format})|*.{format}", FileName = "Chests." + format,
                    DefaultExt = format, InitialDirectory = settings.OutputPreviewDirectory, RestoreDirectory = true
                })
                {
                    if (save.ShowDialog(this) != DialogResult.OK) return null;
                    var file = save.FileName;
                    if (!file.EndsWith("." + format, StringComparison.OrdinalIgnoreCase))
                        throw new IOException($"Choose a .{format} file for the chest list.");
                    await Task.Run(() => MapDocument.Save(file, true, temp => document.ExportList(temp, format, inventories)));
                    return file;
                }
            case "export":
                var options = request.GetProperty("options").Deserialize<MapOutput.Options>(Json);
                var path = document.Destination(TextOf("path"), options.Format);
                bool overwrite = File.Exists(path);
                if (overwrite && MessageBox.Show(this, $"Replace this file?\n\n{path}", "Confirm export",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return null;
                await Task.Run(() => document.Export(path, overwrite, options));
                settings.OutputPreviewDirectory = Path.GetDirectoryName(path);
                settings.LastMapFormat = options.Format;
                try { settings.SaveSettings(); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    MessageBox.Show(this, $"Map exported, but the export preferences could not be saved.\n\n{ex.Message}",
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return path;
            default:
                throw new InvalidDataException("Unknown desktop command.");
        }
    }

    internal static SaveFileDialog MapDialog(string path, int format)
    {
        string title = format switch
        {
            0 => "Standard PNG",
            1 => "MoreTerra Enhanced PNG",
            2 => "Interactive HTML",
            _ => throw new InvalidDataException("Unknown map format.")
        };
        var ext = format == 2 ? "html" : "png";
        var folder = Path.GetDirectoryName(path);
        var name = Path.GetFileName(path);
        return new SaveFileDialog
        {
            Title = $"Save {title} as",
            Filter = $"{title} (*.{ext})|*.{ext}",
            DefaultExt = format == 1 ? "enhanced.png" : ext,
            SupportMultiDottedExtensions = true,
            InitialDirectory = Directory.Exists(folder) ? folder : SettingsManager.Instance.OutputPreviewDirectory,
            FileName = name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 ? name : "",
            RestoreDirectory = true,
            // Browsing only edits the destination. Confirm once, at export time.
            OverwritePrompt = false
        };
    }

    private async Task<object> Open(string path)
    {
        FlushPreferences();
        var result = await Task.Run(() =>
        {
            path = WorldCatalog.ValidatePath(path);
            using var source = Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase)
                ? File.OpenRead(path) : null;
            var next = MapDocument.Open(path);
            var key = MapPreferences.Key(next);
            MapPreferences preferences = null;
            string warning = null;
            try { preferences = MapPreferences.Read(key, next.Map); }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or InvalidDataException)
            {
                warning = $"Could not load local pins and preferences: {ex.Message}";
            }
            if (next.Header != null && preferences?.Tint > 0) next = next.WithTerrain(preferences.Tint);
            var info = next.Summary();
            var map = next.Map with { layers = next.Map.layers.Select(InteractiveMap.WithFootprints).ToArray() };
            catalog.Remember(next.FilePath, map, next.Header);
            var files = catalog.List();
            var selected = files.FirstOrDefault(f => string.Equals(f.Path, next.FilePath, StringComparison.OrdinalIgnoreCase))
                ?? throw new IOException("The selected file is no longer available.");
            var suggestedBase = next.SuggestedBase(SettingsManager.Instance.OutputPreviewDirectory);
            return (next, response: new { files, selected, map, info, suggestedBase, key, preferences, warning, map.CompatibilityWarning });
        });
        document = result.next;
        mapKey = result.response.key;
        return result.response;
    }
}
