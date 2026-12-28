using System.Diagnostics;

namespace MoreTerra.Tests;

public sealed class CommandLineTests : AppTest
{
    private async Task<(int Code, string Output, string Error)> Run(bool batch, string arguments)
    {
        string wrapper = Path.Combine(AppContext.BaseDirectory, "MoreTerraNoGui.bat");
        var start = new ProcessStartInfo
        {
            FileName = batch ? Path.Combine(Environment.SystemDirectory, "cmd.exe")
                             : Path.Combine(AppContext.BaseDirectory, "MoreTerra.exe"),
            Arguments = batch ? $"/d /s /c \"\"{wrapper}\" {arguments}\"" : arguments,
            WorkingDirectory = Temp.FullName,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        start.Environment["MORETERRA_DATA_DIRECTORY"] = Temp.FullName;
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
            return (process.ExitCode, await output.WaitAsync(timeout.Token), await error.WaitAsync(timeout.Token));
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            throw new TimeoutException($"CLI blocked: {arguments}");
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task UsesAllThreeOptionsWithSpaces(bool batch, bool configFirst)
    {
        WorldFixture.Write(WorldPath);
        Assert.True(Settings.AddNewSettings("Server map"));
        Settings.CurrentSettingsName = "Server map";
        Settings.CropImageUsing = 1;
        Settings.CustomMarkers = true;
        string resources = Temp.CreateSubdirectory("Resources").FullName;
        using (var heart = new Bitmap(16, 16))
        {
            heart.SetPixel(8, 8, Color.Lime);
            heart.Save(Path.Combine(resources, "Heart.png"), System.Drawing.Imaging.ImageFormat.Png);
        }
        Settings.CurrentSettings = 0;
        Settings.SaveSettings(Path.Combine(Temp.FullName, "UserSettings.xml"));
        string paths = $"--world \"{WorldPath}\" --output \"{MapPath}\"";
        const string config = "--config \"Server map\"";
        var result = await Run(batch, configFirst ? $"{config} {paths}" : $"{paths} {config}");
        Assert.True(result.Code == 0, result.Error);
        Assert.Empty(result.Error);
        Assert.Contains("Done! Saved", result.Output);
        Assert.False(File.Exists(Path.Combine(Temp.FullName, "InteractiveLaunches.txt")));
        using var png = new Bitmap(MapPath);
        Assert.Equal(new Size(431, 371 + 34), png.Size);
        Assert.Equal(0x152232, png.GetPixel(0, 371).ToArgb() & 0xffffff);
        Assert.Equal(0x976B4B, png.GetPixel(0, 0).ToArgb() & 0xffffff);
        Assert.Equal(Color.Lime.ToArgb(), png.GetPixel(37, 97).ToArgb());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HelpSucceedsWithoutAMap(bool batch)
    {
        var result = await Run(batch, "--help");
        Assert.Equal(0, result.Code);
        Assert.Empty(result.Error);
        Assert.Contains("--world", result.Output);
        Assert.Contains("--config", result.Output);
        Assert.False(File.Exists(MapPath));
        Assert.False(File.Exists(Path.Combine(Temp.FullName, "InteractiveLaunches.txt")));
    }

    [Fact]
    public async Task RefusesToWriteOverTheSourceWorld()
    {
        WorldFixture.Write(WorldPath);
        byte[] original = File.ReadAllBytes(WorldPath);
        var result = await Run(false, $"--world \"{WorldPath}\" --output \".\\test world.wld\"");
        Assert.Equal(original, File.ReadAllBytes(WorldPath));
        Assert.NotEqual(0, result.Code);
        Assert.Contains("Error:", result.Error);
    }

    [Fact]
    public async Task EmptyBatchCommandReportsMissingArguments()
    {
        var result = await Run(true, "");
        Assert.NotEqual(0, result.Code);
        Assert.Contains("Error:", result.Error);
        Assert.Contains("--help", result.Error);
    }

    [Fact]
    public async Task BatchBacksUpBrokenSettingsAndLeavesThePreviousMapUntilRetry()
    {
        WorldFixture.Write(WorldPath);
        string settingsPath = Path.Combine(Temp.FullName, "UserSettings.xml");
        byte[] broken = "<UserSettings version=\"1\"><Settings"u8.ToArray();
        File.WriteAllBytes(settingsPath, broken);
        File.WriteAllText(MapPath, "previous map");
        string args = $"-w \"{WorldPath}\" -o \"{MapPath}\"";

        var failed = await Run(true, args);
        Assert.NotEqual(0, failed.Code);
        string backup = Assert.Single(Directory.GetFiles(Temp.FullName, "UserSettings.xml.unreadable-*"));
        Assert.Contains(backup, failed.Error);
        Assert.Equal(broken, File.ReadAllBytes(backup));
        Assert.Equal("previous map", File.ReadAllText(MapPath));

        var retry = await Run(true, args);
        Assert.True(retry.Code == 0, retry.Error);
        using var image = new Bitmap(MapPath);
        Assert.Equal(System.Drawing.Imaging.ImageFormat.Png.Guid, image.RawFormat.Guid);
    }

    [Theory]
    [InlineData("missing file", false)]
    [InlineData("missing world", true)]
    [InlineData("missing output", false)]
    [InlineData("missing value", false)]
    [InlineData("unknown option", true)]
    [InlineData("missing config", false)]
    [InlineData("invalid world", true)]
    [InlineData("failed save", false)]
    [InlineData("newer settings", false)]
    public async Task ReportsFailureWithoutAMap(string scenario, bool batch)
    {
        if (scenario != "missing file") WorldFixture.Write(WorldPath);
        if (scenario == "invalid world") File.WriteAllBytes(WorldPath, [1, 2]);
        if (scenario == "newer settings")
            File.WriteAllText(Path.Combine(Temp.FullName, "UserSettings.xml"), "<UserSettings version=\"99\"/>");
        string output = scenario == "failed save" ? Path.Combine(Temp.FullName, "missing", "map.png") : MapPath;
        string args = scenario == "missing world" ? "" : $"--world \"{WorldPath}\"";
        if (scenario != "missing output") args += $" --output \"{output}\"";
        args += scenario switch
        {
            "missing value" => " --config",
            "unknown option" => " --oops",
            "missing config" => " --config missing",
            _ => ""
        };

        var result = await Run(batch, args);
        Assert.NotEqual(0, result.Code);
        Assert.Contains("Error:", result.Error);
        Assert.DoesNotContain("Done! Saved", result.Output);
        Assert.False(File.Exists(output));
    }
}
