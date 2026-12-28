using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using MoreTerra.Structures;
using NDesk.Options;

namespace MoreTerra
{
    static class Program
    {
        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int dwProcessId);
        private const int ATTACH_PARENT_PROCESS = -1;

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0)
            {
                AttachConsole(ATTACH_PARENT_PROCESS);
                try
                {
                    Global.Instance.InConsole = true;
                    return RunCommandLine(args);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("Error: " + ex.Message);
                    return 1;
                }
            }

            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.SetDefaultFont(new System.Drawing.Font("Microsoft Sans Serif", 8.25f));

            String error = Global.Instance.Initialize();
#if DEBUG
            if (error != String.Empty)
            {
                MessageBox.Show(error);
                return 1;
            }
#endif
            InitializeManagers();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool showCoffee = RecordInteractiveLaunch(Global.ApplicationRootDirectory);
            Application.Run(new MainWindow(showCoffee));
            SettingsManager.Instance.Shutdown();
            return 0;
        }

        // Separate from preset settings so a window closing later can't overwrite another start.
        internal static bool RecordInteractiveLaunch(string directory)
        {
            try
            {
                using var mutex = new Mutex(false, "MoreTerra.InteractiveLaunch",
                    new NamedWaitHandleOptions { CurrentUserOnly = true, CurrentSessionOnly = false });
                try
                {
                    if (!mutex.WaitOne(TimeSpan.FromSeconds(3)))
                        throw new IOException("Another instance is updating the launch count.");
                }
                catch (AbandonedMutexException)
                {
                    // We now own the mutex. Atomic replacement left a complete snapshot.
                }
                try
                {
                    string path = Path.Combine(directory, "InteractiveLaunches.txt");
                    int count = 0;
                    if (File.Exists(path) && (!int.TryParse(File.ReadAllText(path), out count) || count is < 0 or > 3))
                        throw new InvalidDataException("Invalid launch count.");
                    if (count == 3) return true;
                    count++;
                    MapDocument.Save(path, true, temp => File.WriteAllText(temp, count.ToString()));
                    return count == 3;
                }
                finally { mutex.ReleaseMutex(); }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                System.Diagnostics.Trace.TraceWarning("Cannot record interactive launch: {0}", ex.GetType().Name);
                return false;
            }
        }

        private static void InitializeManagers()
        {
            try
            {
                TileProperties.Initialize();
            }
            catch (Exception ex) when (!Global.Instance.InConsole)
            {
                MessageBox.Show("Failed to initialize tile properties: " + ex.Message);
            }

            try
            {
                ResourceManager.Instance.Initialize();
            }
            catch (Exception ex) when (!Global.Instance.InConsole)
            {
                MessageBox.Show("Failed to initialize resources: " + ex.Message);
            }

            try
            {
                SettingsManager.Instance.Initialize();
            }
            catch (Exception ex) when (!Global.Instance.InConsole)
            {
                MessageBox.Show("Failed to initialize settings: " + ex.Message);
            }
        }

        private static int RunCommandLine(string[] args)
        {
            bool help = false;
            string worldPath = null, mapPath = null, configName = null;
            var options = new OptionSet {
                { "w|world=", "The path to the {WORLD} to map.", v => worldPath = v },
                { "o|output=", "The path to the {OUTPUT} file where the map PNG will be written.", v => mapPath = v },
                { "h|?|help", "Show this message and exit.", v => help = v != null },
                { "c|config=", "The named UserSettings to use for this run.", v => configName = v }
            };
            var extra = options.Parse(args);
            if (extra.Count != 0)
                throw new ArgumentException("Unexpected argument: " + extra[0]);
            if (help)
            {
                Console.WriteLine("Generates a PNG from a Terraria World file (*.wld).");
                Console.WriteLine("Usage: MoreTerraNoGui.bat --world <path> --output <path> [--config <name>]");
                options.WriteOptionDescriptions(Console.Out);
                Console.WriteLine(@"Example: MoreTerraNoGui.bat -w ""C:\Terraria Worlds\world1.wld"" -o ""C:\Terraria Maps\World 1.png""");
                return 0;
            }
            if (string.IsNullOrWhiteSpace(worldPath) || string.IsNullOrWhiteSpace(mapPath))
                throw new ArgumentException("Both --world and --output are required. See --help for usage.");
            if (!File.Exists(worldPath))
                throw new FileNotFoundException("The World file could not be found: " + worldPath);
            if (string.Equals(Path.GetFullPath(worldPath), Path.GetFullPath(mapPath), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The output path must be different from the world file.");

            string error = Global.Instance.Initialize();
            if (error != string.Empty)
                throw new InvalidDataException(error);
            InitializeManagers();
            var settings = SettingsManager.Instance;
            if (configName != null)
            {
                settings.CurrentSettingsName = configName;
                if (settings.SettingsName(settings.CurrentSettings) != configName)
                    throw new ArgumentException("Unknown configuration: " + configName);
            }
            ResourceManager.Instance.Custom = settings.CustomMarkers;

            Console.WriteLine("Generating map from:" + Environment.NewLine + " " + worldPath);
            var mapper = new WorldMapper();
            mapper.Initialize();
            Console.WriteLine("Reading World file...");
            mapper.OpenWorld();
            mapper.ProcessWorld(worldPath, null);
            Console.WriteLine("World file closed. Generating PNG...");
            using var image = mapper.CreatePreviewPNG(mapPath, null);
            Console.WriteLine("Done! Saved to: " + Environment.NewLine + " " + mapPath);
            return 0;
        }
    }
}
