using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.IO;
using System.Text;
using System.Drawing;
using System.Globalization;
using MoreTerra.Structures;
using MoreTerra.Structures.TerraInfo;

namespace MoreTerra
{
    public sealed class SettingsManager
    {
        public class UserSettings
        {
            public string SettingsName;
            public string InputWorldDirectory;
            public string OutputPreviewDirectory;
            public bool IsChestFilterEnabled;
            public Boolean UseOfficialColors;
            public Boolean AreWiresDrawable;
            public bool AreWallsDrawable;
            public Boolean OpenImageAfterDraw;
            public Boolean ShowChestItems;
            public Boolean ShowNormalItems;
            public Boolean ShowChestTypes;
            public Boolean UseCustomMarkers;
            public Int32 ChestListSortType;
            public Int32 CropImageType;

            //            public SerializableDictionary<string, MarkerInfo> MarkerStates;
            public Dictionary<String, MarkerSettings> MarkerStates;

            // This contains the actual list we use to filter with.
            public List<String> ChestFilterItems;

            public UserSettings()
            {

            }

            public UserSettings(UserSettings copy, String newName)
            {
                SettingsName = newName;
                InputWorldDirectory = copy.InputWorldDirectory;
                OutputPreviewDirectory = copy.OutputPreviewDirectory;
                IsChestFilterEnabled = copy.IsChestFilterEnabled;
                UseOfficialColors = copy.UseOfficialColors;
                AreWallsDrawable = copy.AreWallsDrawable;
                AreWiresDrawable = copy.AreWiresDrawable;
                CropImageType = copy.CropImageType;
                OpenImageAfterDraw = copy.OpenImageAfterDraw;
                ShowChestTypes = copy.ShowChestTypes;
                UseCustomMarkers = copy.UseCustomMarkers;
                ChestListSortType = copy.ChestListSortType;
                ShowChestItems = copy.ShowChestItems;
                ShowNormalItems = copy.ShowNormalItems;

                MarkerStates = new Dictionary<String, MarkerSettings>();

                foreach (KeyValuePair<String, MarkerSettings> kvp in copy.MarkerStates)
                    MarkerStates.Add(kvp.Key, new MarkerSettings(kvp.Value));

                ChestFilterItems = new List<String>();

                foreach (String s in copy.ChestFilterItems)
                    ChestFilterItems.Add(s);
            }
        }

        private static SettingsManager instance = null;
        private static readonly object mutex = new object();
        private Dictionary<string, UserSettings> settingsList;
        private UserSettings settings;

        // These items get saved into the settings file.
        // These are our Global Settings.
        private const Int32 UserSettingsVersion = 1;
        private const int RecentWorldLimit = 10;
        internal sealed record SavedFile(string Path, bool Recent, bool Favorite = false, DateTime? Opened = null,
            string ImageName = null, int Width = 0, int Height = 0, DateTime? ImageModified = null);
        internal List<SavedFile> CatalogFiles { get; } = [];
        // Keep the original XML names so themes and favorites round-trip with earlier builds.
        private const string ThemeKey = "AtlasDark";
        private const string FavoriteKey = "AtlasFavorite";
        internal bool DarkTheme { get; set; }
        internal int LastMapFormat { get; set; }
        private Int32 curSettings;
        private Int32 HighestVersion;
        private String curSettingsName;
        private String settingsPath;
        // Set when an existing settings file can't be read, so it is never replaced by defaults.
        private Boolean settingsLoadFailed;

        #region Constructors
        private SettingsManager()
        {
            UserSettings us = new UserSettings();

            this.settingsList = new Dictionary<string, UserSettings>();//List<UserSettings>();
            this.settingsList.Add("Default", us);//.Add(us);
            curSettings = 0;

            this.HighestVersion = Global.CurrentVersion;

            SetDefaults(us);

            this.settings = us;
        }
        #endregion

        #region Initialization
        private void SetDefaults(UserSettings us)
        {
            // Initialize Marker States
            us.MarkerStates = new Dictionary<String, MarkerSettings>();

            foreach (KeyValuePair<Int32, MarkerInfo> kvp in Global.Instance.Info.Markers)
            {
                us.MarkerStates.Add(kvp.Value.name, new MarkerSettings());
            }

            // Initialize Item Filter
            us.ChestFilterItems = new List<String>();
            us.ChestFilterItems.Sort();

            us.SettingsName = "Default";
            us.IsChestFilterEnabled = false;
            us.UseOfficialColors = true;
            us.AreWallsDrawable = true;
            us.OpenImageAfterDraw = true;
            us.ShowChestTypes = false;
            us.UseCustomMarkers = false;
            us.ShowChestItems = true;
            us.ShowNormalItems = false;
            us.AreWiresDrawable = true;

            us.ChestListSortType = 0;
            us.CropImageType = 0;

            if (Global.HasDataDirectoryOverride)
            {
                us.InputWorldDirectory = us.OutputPreviewDirectory = String.Empty;
                return;
            }

            us.InputWorldDirectory = WorldDiscovery.LocalDirectory;
            if (!Directory.Exists(us.InputWorldDirectory))
            {
                us.InputWorldDirectory = string.Empty;
            }

            us.OutputPreviewDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (!Directory.Exists(us.OutputPreviewDirectory))
            {
                us.OutputPreviewDirectory = string.Empty;
            }
        }

        public static SettingsManager Instance
        {
            get
            {
                lock (mutex)
                {
                    if (instance == null)
                    {
                        instance = new SettingsManager();
                    }
                    return instance;
                }
            }
        }

        public void Initialize()
        {
            Initialize(Global.ApplicationUserSettingsFile);
        }

        public void Initialize(String path)
        {
            settingsPath = path;
            settingsLoadFailed = false;
            CatalogFiles.Clear();
            DarkTheme = false;
            LastMapFormat = 0;

            if (!File.Exists(path))
                return;

            try
            {
                LoadSettings(path);
            }
            catch (SettingsTooNewException ex)
            {
                // Written by a newer MoreTerra: keep it as is for that version and don't save over it.
                settingsLoadFailed = true;
                ResetToDefaults();
                throw new InvalidDataException(String.Format(
                    "Your settings file was saved by a newer MoreTerra ({0}). This version is using default settings " +
                    "for this session and will not change {1}.", ex.Message, path), ex);
            }
            catch (Exception ex)
            {
                // Unreadable: keep the original bytes under a backup name, then start fresh so
                // settings can be saved again instead of failing on every launch.
                ResetToDefaults();
                String backup = null;
                try
                {
                    backup = String.Format(CultureInfo.InvariantCulture, "{0}.unreadable-{1:yyyyMMdd-HHmmss}", path, DateTime.Now);
                    for (Int32 n = 2; File.Exists(backup); n++)
                        backup = String.Format(CultureInfo.InvariantCulture, "{0}.unreadable-{1:yyyyMMdd-HHmmss}-{2}", path, DateTime.Now, n);
                    File.Move(path, backup);
                }
                catch (Exception moveEx) when (moveEx is IOException || moveEx is UnauthorizedAccessException)
                {
                    backup = null;
                }

                if (backup == null)
                {
                    settingsLoadFailed = true;
                    throw new InvalidDataException(String.Format(
                        "Your settings file could not be read ({0}). MoreTerra is using default settings for this session " +
                        "and will not overwrite {1}. Fix or delete that file to save settings again.", ex.Message, path), ex);
                }

                throw new InvalidDataException(String.Format(
                    "Your settings file could not be read ({0}). It was kept as {1} and MoreTerra is starting with " +
                    "default settings.", ex.Message, backup), ex);
            }
        }

        private void ResetToDefaults()
        {
            CatalogFiles.Clear();
            DarkTheme = false;
            LastMapFormat = 0;
            UserSettings us = new UserSettings();

            this.settingsList = new Dictionary<string, UserSettings>();
            this.settingsList.Add("Default", us);
            curSettings = 0;
            this.HighestVersion = Global.CurrentVersion;
            SetDefaults(us);
            this.settings = us;
        }
        #endregion

        #region SettingsList Helper Functions
        public String SettingsName(Int32 name)
        {
            if ((name < 0) || (name >= settingsList.Count))
                return String.Empty;

            return settingsList.ElementAt(name).Value.SettingsName;
        }

        public Int32 SettingsCount
        {
            get
            {
                return settingsList.Count;
            }
        }

        public Int32 CurrentSettings
        {
            get
            {
                return curSettings;
            }
            set
            {
                if ((value < 0) || (value >= settingsList.Count))
                    return;

                curSettings = value;
                settings = settingsList.ElementAt(value).Value;//settingsList[value]
                curSettingsName = settings.SettingsName;
            }
        }

        public string CurrentSettingsName
        {
            get
            {
                return curSettingsName;
            }
            set
            {
                if (settingsList.ContainsKey(value))
                {
                    curSettings = settingsList.Keys.ToList().FindIndex(delegate(string Key)
                    {
                        return Key == value;
                    });
                    curSettingsName = value;
                    this.settings = settingsList[value];
                }
            }
        }

        // This does no range check as it is done in the Delete button event handler.
        public void DeleteSettings(Int32 toDelete)
        {
            KeyValuePair<string, UserSettings> setting = settingsList.ElementAt(toDelete);
            settingsList.Remove(setting.Key);//RemoveAt(toDelete);
            if (toDelete == curSettings)
            {
                curSettings = -1;
                settings = null;
            }
        }

        public Boolean AddNewSettings(String newName)
        {
            UserSettings us;

            if (newName == String.Empty)
                return false;

            if (settingsList.ContainsKey(newName))
            {
                return false;
            }

            us = new UserSettings(settings, newName);

            settingsList.Add(newName, us);

            return true;
        }
        #endregion

        #region Marker Helper Functions
        public bool DrawMarker(Int16 type)
        {
            if (type >= TileProperties.Unknown)
                return false;

            String index = Global.Instance.Info.Tiles[type].markerName;

            // convert to string index
            if (this.settings.MarkerStates.ContainsKey(index))
                return this.settings.MarkerStates[index].Drawing;

            return false;
        }

        public bool DrawMarker(ChestType type)
        {
            if (type == ChestType.Unknown)
                return false;

            String chestType = Global.Instance.Info.MarkerImageToName(Enum.GetName(typeof(ChestType), type));

            if (this.settings.MarkerStates.ContainsKey(chestType))
                return this.settings.MarkerStates[chestType].Drawing;

            return false;
        }

        public bool DrawMarker(MarkerType type)
        {
            if (type == MarkerType.Unknown)
                return false;

            String markerType = Global.Instance.Info.MarkerImageToName(Enum.GetName(typeof(MarkerType), type));

            if (this.settings.MarkerStates.ContainsKey(markerType))
                return this.settings.MarkerStates[markerType].Drawing;

            return false;
        }

        public bool DrawMarker(NPCType type)
        {
            String npcType = Global.Instance.Info.MarkerImageToName(Enum.GetName(typeof(NPCType), type));

            if (this.settings.MarkerStates.ContainsKey(npcType))
                return this.settings.MarkerStates[npcType].Drawing;

            return false;
        }

        public bool DrawMarker(string marker)
        {
            if (this.settings.MarkerStates.ContainsKey(marker))
                return this.settings.MarkerStates[marker].Drawing;

            return false;
        }

        public void MarkerVisible(string key, bool status)
        {
            this.settings.MarkerStates[key].Drawing = status;
        }
        #endregion

        #region Filter Helper Functions
        public void FilterItem(string itemName, bool status)
        {
            if (status == true)
                this.settings.ChestFilterItems.Add(itemName);
            else
                this.settings.ChestFilterItems.Remove(itemName);
        }
        #endregion

        #region GetSet Functions
        internal IReadOnlyList<string> RecentWorlds => CatalogFiles.Where(f => f.Recent && f.ImageName == null)
            .Select(f => f.Path).ToArray();

        internal SavedFile FindFile(string path) =>
            CatalogFiles.Find(f => String.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase));

        internal void RememberWorld(string path) => RememberFile(new SavedFile(path, true));

        internal void RememberFile(SavedFile file)
        {
            var previous = FindFile(file.Path);
            if (previous != null)
            {
                CatalogFiles.Remove(previous);
                file = file with { Favorite = previous.Favorite, Opened = file.Opened ?? previous.Opened };
            }
            CatalogFiles.Insert(0, file);
            var expired = CatalogFiles.Where(f => f.Recent).Skip(RecentWorldLimit).FirstOrDefault();
            if (expired != null)
            {
                CatalogFiles.Remove(expired);
                if (expired.Favorite)
                    CatalogFiles.Add(expired with { Recent = false });
            }
        }

        public string InputWorldDirectory
        {
            get
            {
                return this.settings.InputWorldDirectory;
            }
            set
            {
                this.settings.InputWorldDirectory = value;
            }
        }

        public string OutputPreviewDirectory
        {
            get
            {
                return this.settings.OutputPreviewDirectory;
            }
            set
            {
                this.settings.OutputPreviewDirectory = value;
            }
        }

        public Dictionary<string, MarkerSettings> MarkerStates
        {
            get
            {
                return this.settings.MarkerStates;
            }
        }

        public bool FilterChests
        {
            get
            {
                return this.settings.IsChestFilterEnabled;
            }
            set
            {
                this.settings.IsChestFilterEnabled = value;
            }
        }

        public Boolean OfficialColors
        {
            get
            {
                return this.settings.UseOfficialColors;
            }
            set
            {
                this.settings.UseOfficialColors = value;
            }
        }

        public Boolean DrawWires
        {
            get
            {
                return this.settings.AreWiresDrawable;
            }
            set
            {
                this.settings.AreWiresDrawable = value;
            }
        }

        public bool DrawWalls
        {
            get
            {
                return this.settings.AreWallsDrawable;
            }
            set
            {
                this.settings.AreWallsDrawable = value;
            }
        }

        public Boolean OpenImage
        {
            get
            {
                return this.settings.OpenImageAfterDraw;
            }
            set
            {
                this.settings.OpenImageAfterDraw = value;
            }
        }

        public Int32 SortChestsBy
        {
            get
            {
                return this.settings.ChestListSortType;
            }
            set
            {
                this.settings.ChestListSortType = value;
            }
        }

        public Int32 CropImageUsing
        {
            get
            {
                return this.settings.CropImageType;
            }
            set
            {
                this.settings.CropImageType = value;
            }
        }

        // This is the highest version we have opened and said "Don't show again" to.
        public Int32 TopVersion
        {
            get
            {
                return this.HighestVersion;
            }
            set
            {
                this.HighestVersion = value;
            }
        }

        public List<String> FilterItemStates
        {
            get
            {
                return this.settings.ChestFilterItems;
            }
        }

        public Boolean ShowChestTypes
        {
            get
            {
                return this.settings.ShowChestTypes;
            }
            set
            {
                this.settings.ShowChestTypes = value;
            }
        }

        public Boolean CustomMarkers
        {
            get
            {
                return settings.UseCustomMarkers;
            }
            set
            {
                settings.UseCustomMarkers = value;
            }
        }

        public Boolean ShowChestItems
        {
            get
            {
                return settings.ShowChestItems;
            }
            set
            {
                settings.ShowChestItems = value;
            }
        }

        public Boolean ShowNormalItems
        {
            get
            {
                return settings.ShowNormalItems;
            }
            set
            {
                settings.ShowNormalItems = value;
            }
        }
        #endregion

        #region Load/Save Functions
        private sealed class SettingsTooNewException : IOException
        {
            public SettingsTooNewException(String message) : base(message) { }
        }

        // Older MoreTerra versions wrote values into attributes without escaping, so a path or
        // item name with '&' (like "Moonman & Company") made the file invalid XML. Those bare
        // ampersands are escaped and the file is read again; anything else is left as an error.
        private static readonly System.Text.RegularExpressions.Regex BareAmpersand = new System.Text.RegularExpressions.Regex(
            "&(?!(?:amp|lt|gt|quot|apos|#[0-9]+|#x[0-9A-Fa-f]+);)");

        private static XmlDocument LoadSettingsXml(String path)
        {
            XmlDocument xmlDoc = new XmlDocument();
            try
            {
                xmlDoc.Load(path);
                return xmlDoc;
            }
            catch (XmlException)
            {
                String text = File.ReadAllText(path);
                String repaired = BareAmpersand.Replace(text, "&amp;");
                if (repaired == text)
                    throw;

                XmlDocument repairedDoc = new XmlDocument();
                repairedDoc.LoadXml(repaired);
                return repairedDoc;
            }
        }

        private void LoadSettings(String path)
        {
            curSettingsName = "Default";
            Int32 settingsNodeCount;
            UserSettings us;
            Int32 settingsVer;
            XmlNode baseNode;
            XmlNodeList settingsNodes;
            XmlNode parseNode;
            XmlNodeList parseNodeList;
            XmlDocument xmlDoc = LoadSettingsXml(path);

            baseNode = xmlDoc.DocumentElement;

            if (baseNode == null || baseNode.Name != "UserSettings")
                throw new InvalidDataException("the file has no UserSettings element");

            if (baseNode.Attributes["version"] == null)
                settingsVer = 0;
            else
                settingsVer = Int32.Parse(baseNode.Attributes["version"].Value, CultureInfo.InvariantCulture);

            if (settingsVer > UserSettingsVersion)
                throw new SettingsTooNewException(String.Format("settings version {0} is newer than this MoreTerra supports", settingsVer));
            if (settingsVer < 0)
                throw new InvalidDataException(String.Format("unknown settings version {0}", settingsVer));

            switch (settingsVer)
            {
                case 0:
                    break;
                case 1:
                    parseNode = baseNode.SelectSingleNode("GlobalSettings");

                    if (parseNode == null)
                        break;

                    parseNodeList = parseNode.SelectNodes("item");

                    foreach (XmlNode node in parseNodeList)
                    {
                        parseNode = node.Attributes["name"];

                        if (parseNode == null)
                            continue;

                        switch (parseNode.Value)
                        {
                            case "UseSettings":
                                parseNode = node.Attributes["value"];

                                if (parseNode != null)
                                    curSettingsName = parseNode.Value;
                                break;
                            case "HighestVersion":
                                parseNode = node.Attributes["value"];

                                if (parseNode != null)
                                    this.HighestVersion = Int32.Parse(parseNode.Value);
                                break;
                            case ThemeKey:
                                DarkTheme = Boolean.TryParse(node.Attributes["value"]?.Value, out bool dark) && dark;
                                break;
                            case "LastMapFormat":
                                if (int.TryParse(node.Attributes["value"]?.Value, NumberStyles.None,
                                    CultureInfo.InvariantCulture, out int format) && format is >= 0 and <= 2)
                                    LastMapFormat = format;
                                break;
                            case "RecentWorld":
                            case "RecentPng":
                            case FavoriteKey:
                                LoadFile((XmlElement)node, parseNode.Value);
                                break;
                            default:
                                break;
                        }
                    }
                    break;
                default:
                    break;
            }

            if (settingsVer > 0)
                settingsNodes = baseNode.SelectNodes("Settings");
            else
                settingsNodes = xmlDoc.SelectNodes("UserSettings");

            settingsNodeCount = 0;
            foreach (XmlNode settingsNode in settingsNodes)
            {
                String settingsName;

                parseNode = settingsNode.Attributes["name"];

                if (parseNode == null)
                    settingsName = "Default";
                else
                    settingsName = parseNode.Value;

                us = null;
                if (settingsList.ContainsKey(settingsName))
                {
                    us = settingsList[settingsName];
                }
                //foreach (UserSettings testUs in this.settingsList)
                //{
                //    if (testUs.SettingsName == settingsName)
                //        us = testUs;
                //}

                if (us == null)
                {
                    us = new UserSettings();
                    SetDefaults(us);
                    us.SettingsName = settingsName;

                    this.settingsList.Add(settingsName, us);
                }

                if (us.SettingsName == curSettingsName)
                {
                    this.settings = us;
                    curSettings = settingsNodeCount;
                }
                settingsNodeCount++;

                switch (settingsVer)
                {
                    case 0:
                        #region UserSettings version 0 Loader
                        foreach (XmlNode node in settingsNode)
                        {
                            switch (node.Name)
                            {
                                case "InputWorldDirectory":
                                    us.InputWorldDirectory = node.InnerText;
                                    break;
                                case "OutputPreviewDirectory":
                                    us.OutputPreviewDirectory = node.InnerText;
                                    break;
                                case "IsChestFilterEnabled":
                                    us.IsChestFilterEnabled = Boolean.Parse(node.InnerText);
                                    break;
                                case "IsWallsDrawable":
                                    us.AreWallsDrawable = Boolean.Parse(node.InnerText);
                                    break;
                                case "OpenImageAfterDraw":
                                    us.OpenImageAfterDraw = Boolean.Parse(node.InnerText);
                                    break;
                                case "ShowChestTypes":
                                    us.ShowChestTypes = Boolean.Parse(node.InnerText);
                                    break;
                                case "UseCustomMarkers":
                                    us.UseCustomMarkers = Boolean.Parse(node.InnerText);
                                    break;
                                case "ChestListSortType":
                                    us.ChestListSortType = Int32.Parse(node.InnerText);
                                    break;
                                case "HighestVersion":
                                    this.HighestVersion = Int32.Parse(node.InnerText);
                                    break;
                                case "SymbolStates":
                                    parseNodeList = node.SelectNodes("item");

                                    foreach (XmlNode n in parseNodeList)
                                    {
                                        String Key;
                                        Boolean Value;
                                        MarkerSettings mi;

                                        parseNode = n.SelectSingleNode("key").SelectSingleNode("string");
                                        Key = parseNode.InnerText;

                                        parseNode = n.SelectSingleNode("value").SelectSingleNode("boolean");
                                        Value = Boolean.Parse(parseNode.InnerText);

                                        if (us.MarkerStates.ContainsKey(Key))
                                            us.MarkerStates[Key].Drawing = Value;
                                        else
                                        {
                                            String newKey = Global.Instance.Info.MarkerImageToName(Key);

                                            if (!us.MarkerStates.ContainsKey(newKey))
                                                newKey = String.Empty;

                                            if (newKey == String.Empty)
                                            {
                                                mi = new MarkerSettings();
                                                mi.Drawing = Value;
                                                us.MarkerStates.Add(Key, mi);
                                            }
                                            else
                                            {
                                                us.MarkerStates[newKey].Drawing = Value;
                                            }
                                        }
                                    }
                                    break;
                                case "ChestFilterItems":
                                    parseNodeList = node.SelectNodes("item");

                                    foreach (XmlNode n in parseNodeList)
                                    {
                                        String Key;
                                        Boolean Value;

                                        parseNode = n.SelectSingleNode("key").SelectSingleNode("string");
                                        Key = parseNode.InnerText;

                                        parseNode = n.SelectSingleNode("value").SelectSingleNode("boolean");
                                        Value = Boolean.Parse(parseNode.InnerText);

                                        if (Value == true)
                                            us.ChestFilterItems.Add(Key);
                                    }
                                    break;
                                default:
                                    break;
                            }
                        }
                        #endregion
                        break;
                    case 1:
                        #region UserSettings version 1 Loader
                        foreach (XmlNode node in settingsNode)
                        {
                            parseNode = node.Attributes["name"];

                            if (parseNode == null)
                                continue;

                            switch (parseNode.Value)
                            {
                                case "InputWorldDirectory":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.InputWorldDirectory = parseNode.Value;
                                    break;
                                case "OutputPreviewDirectory":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.OutputPreviewDirectory = parseNode.Value;
                                    break;
                                case "IsChestFilterEnabled":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.IsChestFilterEnabled = Boolean.Parse(parseNode.Value);
                                    break;
                                case "UseOfficialColors":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.UseOfficialColors = Boolean.Parse(parseNode.Value);
                                    break;
                                case "AreWiresDrawable":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.AreWiresDrawable = Boolean.Parse(parseNode.Value);
                                    break;
                                case "AreWallsDrawable":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.AreWallsDrawable = Boolean.Parse(parseNode.Value);
                                    break;
                                case "OpenImageAfterDraw":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.OpenImageAfterDraw = Boolean.Parse(parseNode.Value);
                                    break;
                                case "ShowChestTypes":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.ShowChestTypes = Boolean.Parse(parseNode.Value);
                                    break;
                                case "UseCustomMarkers":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.UseCustomMarkers = Boolean.Parse(parseNode.Value);
                                    break;
                                case "ChestListSortType":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.ChestListSortType = Int32.Parse(parseNode.Value);
                                    break;
                                case "CropImageType":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.CropImageType = Int32.Parse(parseNode.Value);
                                    break;
                                case "ShowChestItems":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.ShowChestItems = Boolean.Parse(parseNode.Value);
                                    break;
                                case "ShowNormalItems":
                                    parseNode = node.Attributes["value"];

                                    if (parseNode != null)
                                        us.ShowNormalItems = Boolean.Parse(parseNode.Value);
                                    break;
                                case "MarkerStates":
                                    parseNodeList = node.SelectNodes("listitem");

                                    foreach (XmlNode n in parseNodeList)
                                    {
                                        String Name;
                                        MarkerSettings mi;

                                        parseNode = n.Attributes["name"];

                                        if (parseNode == null)
                                            break;

                                        Name = parseNode.Value;

                                        if (us.MarkerStates.TryGetValue(Name, out mi) == false)
                                            mi = new MarkerSettings();

                                        parseNode = n.Attributes["draw"];

                                        if (parseNode != null)
                                            mi.Drawing = Boolean.Parse(parseNode.Value);

                                        parseNode = n.Attributes["filter"];

                                        if (parseNode != null)
                                            mi.Filtering = Boolean.Parse(parseNode.Value);

                                        parseNode = n.Attributes["min"];

                                        if (parseNode != null)
                                            mi.Min = Int32.Parse(parseNode.Value);

                                        parseNode = n.Attributes["max"];

                                        if (parseNode != null)
                                            mi.Max = Int32.Parse(parseNode.Value);

                                        if (!us.MarkerStates.ContainsKey(Name))
                                            us.MarkerStates.Add(Name, mi);
                                    }
                                    break;
                                case "ChestFilterItems":
                                    parseNode = node.Attributes["filter"];

                                    if (parseNode == null)
                                        continue;

                                    String[] splitList = parseNode.Value.Split(';');

                                    foreach (String s in splitList)
                                    {
                                        us.ChestFilterItems.Add(s);
                                    }
                                    break;
                                default:
                                    break;
                            }
                        }
                        #endregion
                        break;
                    default:
                        return;
                }
            }

            parseNode = baseNode.SelectSingleNode("CustomColors");

            if (parseNode != null)
            {
                parseNode = parseNode.Attributes["list"];

                if (parseNode != null)
                {
                    String[] colorList = parseNode.Value.Split(';');
                    Color newColor;

                    for (Int32 sPos = 0; sPos < colorList.Length; sPos += 2)
                    {
                        if (Global.TryParseColor(colorList[sPos + 1], out newColor) == false)
                            continue;

                        if (Global.Instance.Info.Colors.ContainsKey(colorList[sPos]))
                            continue;


                        Global.Instance.Info.AddCustomColor(colorList[sPos], newColor);
                    }
                }
            }
        }

        private void LoadFile(XmlElement item, string kind)
        {
            string path = item.GetAttribute("value");
            if (!Path.IsPathFullyQualified(path))
                return;
            try { path = Path.GetFullPath(path); }
            catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException) { return; }

            bool recent = kind != FavoriteKey;
            if (FindFile(path) != null || (recent && CatalogFiles.Count(f => f.Recent) >= RecentWorldLimit))
                return;

            static DateTime? Timestamp(string text) =>
                DateTime.TryParseExact(text, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var timestamp)
                    ? timestamp.ToUniversalTime() : null;

            bool favorite = !recent || item.GetAttribute("favorite") == "true";
            var file = new SavedFile(path, recent, favorite, Timestamp(item.GetAttribute("opened")));
            if (kind != "RecentWorld" && path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                if (!item.HasAttribute("title") || !Int32.TryParse(item.GetAttribute("width"), out int width) ||
                    !Int32.TryParse(item.GetAttribute("height"), out int height) || width <= 0 || height <= 0 ||
                    Timestamp(item.GetAttribute("modified")) is not DateTime modified)
                    return;
                file = file with { ImageName = item.GetAttribute("title"), Width = width, Height = height, ImageModified = modified };
            }
            else if (kind == "RecentPng" || !WorldDiscovery.IsWorldFile(path, out _))
                return;
            CatalogFiles.Add(file);
        }

        private static void WriteFile(XmlWriter w, SavedFile file)
        {
            w.WriteStartElement("item");
            w.WriteAttributeString("name", !file.Recent ? FavoriteKey : file.ImageName == null ? "RecentWorld" : "RecentPng");
            w.WriteAttributeString("value", file.Path);
            if (file.Favorite)
                w.WriteAttributeString("favorite", "true");
            if (file.Opened.HasValue)
                w.WriteAttributeString("opened", file.Opened.Value.ToString("O", CultureInfo.InvariantCulture));
            if (file.ImageName != null)
            {
                w.WriteAttributeString("title", file.ImageName);
                w.WriteAttributeString("width", file.Width.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("height", file.Height.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("modified", file.ImageModified.Value.ToString("O", CultureInfo.InvariantCulture));
            }
            w.WriteEndElement();
        }

        public void SaveSettings()
        {
            // Never replace a settings file we couldn't read with defaults.
            if (settingsLoadFailed)
                return;

            SaveSettings(settingsPath ?? Global.ApplicationUserSettingsFile);
        }

        public void SaveSettings(String path)
        {
            XmlWriterSettings xmlSettings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                Encoding = new UTF8Encoding(false),
            };

            // Write a temp file first so a failed write can't leave a truncated settings file.
            String tempPath = path + ".tmp";
            using (XmlWriter w = XmlWriter.Create(tempPath, xmlSettings))
            {
                w.WriteStartDocument();
                w.WriteStartElement("UserSettings");
                w.WriteAttributeString("version", UserSettingsVersion.ToString(CultureInfo.InvariantCulture));

                w.WriteStartElement("GlobalSettings");
                WriteItem(w, "UseSettings", this.settings.SettingsName);
                WriteItem(w, "HighestVersion", this.HighestVersion.ToString(CultureInfo.InvariantCulture));
                WriteItem(w, ThemeKey, DarkTheme.ToString());
                WriteItem(w, "LastMapFormat", LastMapFormat.ToString(CultureInfo.InvariantCulture));
                foreach (var file in CatalogFiles)
                    WriteFile(w, file);
                w.WriteEndElement();

                foreach (UserSettings us in this.settingsList.Values)
                {
                    w.WriteStartElement("Settings");
                    w.WriteAttributeString("name", us.SettingsName);
                    WriteItem(w, "InputWorldDirectory", us.InputWorldDirectory);
                    WriteItem(w, "OutputPreviewDirectory", us.OutputPreviewDirectory);
                    WriteItem(w, "IsChestFilterEnabled", us.IsChestFilterEnabled.ToString());
                    WriteItem(w, "UseOfficialColors", us.UseOfficialColors.ToString());
                    WriteItem(w, "ShowChestItems", us.ShowChestItems.ToString());
                    WriteItem(w, "ShowNormalItems", us.ShowNormalItems.ToString());
                    WriteItem(w, "AreWiresDrawable", us.AreWiresDrawable.ToString());
                    WriteItem(w, "AreWallsDrawable", us.AreWallsDrawable.ToString());
                    WriteItem(w, "OpenImageAfterDraw", us.OpenImageAfterDraw.ToString());
                    WriteItem(w, "ShowChestTypes", us.ShowChestTypes.ToString());
                    WriteItem(w, "CropImageType", us.CropImageType.ToString(CultureInfo.InvariantCulture));
                    WriteItem(w, "UseCustomMarkers", us.UseCustomMarkers.ToString());
                    WriteItem(w, "ChestListSortType", us.ChestListSortType.ToString(CultureInfo.InvariantCulture));

                    w.WriteStartElement("item");
                    w.WriteAttributeString("name", "MarkerStates");
                    foreach (KeyValuePair<String, MarkerSettings> kvp in us.MarkerStates)
                    {
                        w.WriteStartElement("listitem");
                        w.WriteAttributeString("name", kvp.Key);
                        w.WriteAttributeString("draw", kvp.Value.Drawing.ToString());
                        w.WriteAttributeString("filter", kvp.Value.Filtering.ToString());
                        w.WriteAttributeString("min", kvp.Value.Min.ToString(CultureInfo.InvariantCulture));
                        w.WriteAttributeString("max", kvp.Value.Max.ToString(CultureInfo.InvariantCulture));
                        w.WriteEndElement();
                    }
                    w.WriteEndElement();

                    // Item names never contain ';', which separates the list.
                    if (us.ChestFilterItems.Count != 0)
                    {
                        w.WriteStartElement("item");
                        w.WriteAttributeString("name", "ChestFilterItems");
                        w.WriteAttributeString("filter", String.Join(";", us.ChestFilterItems));
                        w.WriteEndElement();
                    }

                    w.WriteEndElement();
                }

                List<String> colors = new List<String>();
                foreach (KeyValuePair<String, ColorInfo> kvp in Global.Instance.Info.Colors)
                {
                    if (kvp.Value.isCustom == true)
                    {
                        colors.Add(kvp.Key);
                        colors.Add(Global.ToColorString(kvp.Value.color));
                    }
                }

                if (colors.Count != 0)
                {
                    w.WriteStartElement("CustomColors");
                    w.WriteAttributeString("list", String.Join(";", colors));
                    w.WriteEndElement();
                }

                w.WriteEndElement();
                w.WriteEndDocument();
            }

            File.Move(tempPath, path, true);
        }

        private static void WriteItem(XmlWriter w, String name, String value)
        {
            w.WriteStartElement("item");
            w.WriteAttributeString("name", name);
            w.WriteAttributeString("value", value ?? String.Empty);
            w.WriteEndElement();
        }
        #endregion

        public void Shutdown()
        {
            SaveSettings();
        }


    }
}
