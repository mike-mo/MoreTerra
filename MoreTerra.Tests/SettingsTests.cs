using System.Xml.Linq;
using MoreTerra.Structures;

namespace MoreTerra.Tests;

public sealed class SettingsTests : AppTest
{
    [Fact]
    public void InteractiveLaunchesStartFreshEvenWithSettingsAndStopCountingAtThree()
    {
        Settings.SaveSettings(Path.Combine(Temp.FullName, "UserSettings.xml"));
        Assert.False(Program.RecordInteractiveLaunch(Temp.FullName));
        Assert.False(Program.RecordInteractiveLaunch(Temp.FullName));
        Assert.True(Program.RecordInteractiveLaunch(Temp.FullName));
        Assert.True(Program.RecordInteractiveLaunch(Temp.FullName));
        Assert.Equal("3", File.ReadAllText(Path.Combine(Temp.FullName, "InteractiveLaunches.txt")));
        Assert.False(Program.RecordInteractiveLaunch(Temp.CreateSubdirectory("other").FullName));
    }

    [Fact]
    public async Task ConcurrentStartsHideTheLinkForExactlyTwoProcesses()
    {
        var starts = Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
            Program.RecordInteractiveLaunch(Temp.FullName)));
        var decisions = await Task.WhenAll(starts);
        Assert.Equal(2, decisions.Count(visible => !visible));
        Assert.True(Program.RecordInteractiveLaunch(Temp.FullName));
    }

    [Fact]
    public void CopiedPresetRetainsOptionsAndDoesNotEditTheOriginal()
    {
        Settings.CropImageUsing = 2;
        Settings.DrawWires = false;
        Settings.FilterChests = true;
        Settings.FilterItem("Life Crystal", true);
        Assert.True(Settings.AddNewSettings("My preset"));
        Settings.CurrentSettingsName = "My preset";
        Settings.MarkerVisible("Heart", false);
        Settings.FilterItem("Gold Ore", true);
        string path = Path.Combine(Temp.FullName, "settings.xml");
        Settings.SaveSettings(path);
        Settings.CurrentSettings = 0;
        Settings.DeleteSettings(1);
        Settings.FilterItemStates.Clear();
        Settings.Initialize(path);

        Assert.Equal("My preset", Settings.CurrentSettingsName);
        Assert.Equal(2, Settings.CropImageUsing);
        Assert.False(Settings.DrawWires);
        Assert.True(Settings.FilterChests);
        Assert.Equal(["Life Crystal", "Gold Ore"], Settings.FilterItemStates);
        Assert.False(Settings.DrawMarker(MarkerType.Heart));
        Settings.CurrentSettingsName = "Default";
        Assert.True(Settings.DrawMarker(MarkerType.Heart));
        Assert.Equal(["Life Crystal"], Settings.FilterItemStates);
    }

    [Fact]
    public void RepairsBareAmpersandsWithoutDoubleEscapingExistingEntities()
    {
        string path = Path.Combine(Temp.FullName, "settings.xml");
        File.WriteAllText(path, """
            <UserSettings version="1">
              <Settings name="Default">
                <item name="InputWorldDirectory" value="C:\A & B\C &amp; D\&#69;&#x46;" />
              </Settings>
            </UserSettings>
            """);

        const string expected = @"C:\A & B\C & D\EF";
        Settings.Initialize(path);
        Assert.Equal(expected, Settings.InputWorldDirectory);
        Settings.SaveSettings();
        var saved = XDocument.Load(path).Root!.Element("Settings")!.Elements("item");
        var directory = Assert.Single(saved, item => (string?)item.Attribute("name") == "InputWorldDirectory");
        Assert.Equal(expected, (string?)directory.Attribute("value"));
    }

    [Fact]
    public void FailedBackupPreventsOverwriteEvenAfterTheLockIsReleased()
    {
        string path = Path.Combine(Temp.FullName, "settings.xml");
        File.WriteAllText(path, "<broken");
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var error = Assert.Throws<InvalidDataException>(() => Settings.Initialize(path));
            Assert.Contains("will not overwrite", error.Message);
        }

        Settings.SaveSettings();
        Assert.Equal("<broken", File.ReadAllText(path));
    }

    [Theory]
    [InlineData("<UserSettings version=\"99\"/>", true)]
    [InlineData("<broken", false)]
    public void PreservesUnreadableSettings(string original, bool newer)
    {
        string path = Path.Combine(Temp.FullName, "settings.xml");
        File.WriteAllText(path, original);
        Assert.Throws<InvalidDataException>(() => Settings.Initialize(path));
        Settings.SaveSettings();
        string preserved = newer ? path : Assert.Single(Directory.GetFiles(Temp.FullName, "*.unreadable-*"));
        Assert.Equal(original, File.ReadAllText(preserved));
        if (!newer) Assert.Contains("<UserSettings", File.ReadAllText(path));
    }
}
