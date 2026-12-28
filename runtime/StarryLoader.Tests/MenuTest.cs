using System.Text.Json.Nodes;
using StarryLoader.Internal;
using Xunit;

namespace StarryLoader.Tests;

public sealed class MenuTest : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("starry").FullName;
    private JsonNode? _shown;

    public MenuTest()
    {
        StarryEnvironment.BaseDirectory = _directory;
        StarryPreferences.Load(PreferencesPath);
        ModManager.Current = new ModManager();
        ModManager.Current.Load(typeof(TestMod).Assembly);
        Menu.Show = content => _shown = JsonNode.Parse(content);
    }

    private string PreferencesPath => Path.Combine(_directory, "Preferences.json");

    private static string Id => typeof(TestMod).Assembly.GetName().Name!;

    private JsonNode Mod => _shown!["mods"]![0]!;

    public void Dispose()
    {
        ModManager.Current = null;
        Menu.Show = _ => { };
        Directory.Delete(_directory, recursive: true);
    }

    private static void Send(string message)
    {
        Menu.Receive(message);
        Menu.ProcessMessages();
    }

    private static Entry<T> CreateEntry<T>(T value)
    {
        Entry<T>? entry = null;
        ModManager.Current!.Run("Test", _ => entry = StarryPreferences.CreateCategory("test").CreateEntry("entry", value));
        return entry!;
    }

    private static void Set(string value) =>
        Send(new JsonObject { ["action"] = "set", ["category"] = "test", ["entry"] = "entry", ["value"] = value }.ToJsonString());

    [Fact]
    public void ShowsAModWithItsOwnSettings()
    {
        CreateEntry(DayOfWeek.Friday);
        Send("""{"action":"refresh"}""");

        Assert.Equal("Test Mod", (string)Mod["name"]!);
        var setting = Assert.Single(Mod["settings"]!.AsArray())!;
        Assert.Equal("choice", (string)setting["kind"]!);
        Assert.Equal("Friday", (string)setting["value"]!);
        Assert.Empty(_shown!["settings"]!.AsArray());
    }

    [Fact]
    public void ChangesAndSavesASetting()
    {
        var entry = CreateEntry(1.5f);
        Set("2.25");

        Assert.Equal(2.25f, entry.Value);
        Assert.Contains("2.25", File.ReadAllText(PreferencesPath));
    }

    [Theory]
    [InlineData("")]
    [InlineData("many")]
    [InlineData("99999999999")]
    public void ShowsTheOldValueAgainWhenTheNewOneIsNoNumber(string text)
    {
        var entry = CreateEntry(3);
        Set(text);

        Assert.Equal(3, entry.Value);
        Assert.Equal("3", (string)Mod["settings"]![0]!["value"]!);
    }

    [Fact]
    public void SurvivesAModThatFailsOnAChange()
    {
        CreateEntry(true).OnEntryValueChanged += (_, _) => throw new InvalidOperationException();
        Set("False");
        Send("""{"action":"refresh"}""");

        Assert.NotNull(_shown);
    }

    [Fact]
    public void TurnsAModOffAndRemembersIt()
    {
        Send($$"""{"action":"enable","mod":"{{Id}}","on":false}""");

        Assert.False(ModManager.Current!.Mods[0].IsRunning);
        Assert.False((bool)Mod["enabled"]!);
        Assert.True(ModList.Disabled.Contains(Id));

        Send($$"""{"action":"enable","mod":"{{Id}}","on":true}""");
        Assert.Contains("Restart", (string)Mod["status"]!);
    }

    [Fact]
    public void ListsModsThatAreOffWithoutLoadingThem()
    {
        var mods = Directory.CreateDirectory(Path.Combine(_directory, "Mods")).FullName;
        File.Copy(typeof(TestMod).Assembly.Location, Path.Combine(mods, "Renamed.dll"));
        ModList.Disabled.Set(Id, true);
        ModManager.Current = new ModManager();
        ModManager.Current.LoadAll(mods);
        Send("""{"action":"refresh"}""");

        Assert.Empty(ModManager.Current.Mods);
        Assert.Equal("Test Mod", (string)Mod["name"]!);
        Assert.Equal("1.2.3 by Tester", (string)Mod["detail"]!);
        Assert.False((bool)Mod["enabled"]!);
    }

    [Fact]
    public void ShowsTheLimitWhenAValueIsTooHigh()
    {
        CreateEntry(3).Validator = new ValueRange<int>(1, 10);
        Set("50");

        Assert.Equal("10", (string)Mod["settings"]![0]!["value"]!);
    }

    [Fact]
    public void LeavesOutHiddenSettings()
    {
        CreateEntry(3).IsHidden = true;
        Send("""{"action":"refresh"}""");

        Assert.Empty(Mod["settings"]!.AsArray());
    }
}
