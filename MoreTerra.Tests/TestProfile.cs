using MoreTerra.Structures;

namespace MoreTerra.Tests;

[CollectionDefinition("MoreTerra")]
public sealed class AppCollection : ICollectionFixture<TestProfile>;

// All three managers are process-wide. Never initialize them against the user's profile.
public sealed class TestProfile : IDisposable
{
    private const string Variable = "MORETERRA_DATA_DIRECTORY";
    private readonly string? previous = Environment.GetEnvironmentVariable(Variable);
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("MoreTerra profile ");

    public TestProfile()
    {
        Environment.SetEnvironmentVariable(Variable, directory.FullName);
        Initialize(directory.FullName);
    }

    private static void Initialize(string root)
    {
        Assert.Equal(root, Global.ApplicationRootDirectory);
        Assert.Empty(Global.Instance.Initialize());
        TileProperties.Initialize();
        ResourceManager.Instance.Initialize();
        SettingsManager.Instance.Initialize();
        SettingsManager.Instance.SaveSettings();
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(Variable, previous);
        directory.Delete(true);
    }
}

[Collection("MoreTerra")]
public abstract class AppTest : IDisposable
{
    protected readonly DirectoryInfo Temp = Directory.CreateTempSubdirectory("MoreTerra tests ");
    protected string WorldPath => Path.Combine(Temp.FullName, "Test World.wld");
    protected string MapPath => Path.Combine(Temp.FullName, "Test Map.png");
    protected static SettingsManager Settings => SettingsManager.Instance;

    public void Dispose()
    {
        Settings.CurrentSettings = 0;
        while (Settings.SettingsCount > 1)
            Settings.DeleteSettings(Settings.SettingsCount - 1);
        Settings.FilterItemStates.Clear();
        Settings.Initialize(Global.ApplicationUserSettingsFile);
        Temp.Delete(true);
    }
}
