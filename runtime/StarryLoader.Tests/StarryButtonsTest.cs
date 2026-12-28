using System.Text.Json.Nodes;
using StarryLoader.Internal;
using Xunit;

namespace StarryLoader.Tests;

public sealed class StarryButtonsTest : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("starry").FullName;
    private readonly List<JsonArray> _shown = new();

    public StarryButtonsTest()
    {
        StarryEnvironment.BaseDirectory = _directory;
        ModManager.Current = new ModManager();
        ModManager.Current.Load(typeof(TestMod).Assembly);
        Menu.Show = content => _shown.Add(JsonNode.Parse(content)!["buttons"]!.AsArray());
    }

    public void Dispose()
    {
        ScreenButtons.Clear();
        ScreenButtons.HaveChanged = false;
        ModManager.Current = null;
        Menu.Show = _ => { };
        Directory.Delete(_directory, recursive: true);
    }

    private JsonNode Show()
    {
        ScreenButtons.ShowChanges();
        return Assert.Single(_shown[^1])!;
    }

    private void Touch(string change)
    {
        Menu.Receive(new JsonObject { ["action"] = "button", ["id"] = (int)Show()["id"]!, ["change"] = change }.ToJsonString());
        Menu.ProcessMessages();
    }

    [Fact]
    public void RunsATapAndTracksHolding()
    {
        var taps = 0;
        var button = StarryButtons.Add("Boost", () => taps++);

        Touch("down");
        Assert.True(button.IsHeld);
        Assert.Equal(0, taps);
        Touch("tap");
        Assert.False(button.IsHeld);
        Assert.Equal(1, taps);
        Touch("down");
        Touch("cancel");
        Assert.False(button.IsHeld);
        Assert.Equal(1, taps);
    }

    [Fact]
    public void TogglesAndTellsTheMod()
    {
        bool? told = null;
        var toggle = StarryButtons.AddToggle("Fly", false, on => told = on);

        Touch("tap");
        Assert.True(toggle.IsOn);
        Assert.True(told);
        Assert.True((bool)Show()["on"]!);
    }

    [Fact]
    public void KeepsItsPlaceWhenTheTextChanges()
    {
        var button = StarryButtons.Add("Speed 1");
        var key = (string)Show()["key"]!;
        button.Text = "Speed 2";

        Assert.Equal("Speed 2", (string)Show()["text"]!);
        Assert.Equal(key, (string)Show()["key"]!);
    }

    [Fact]
    public void SendsOnlyChanges()
    {
        var button = StarryButtons.Add("Boost");
        ScreenButtons.ShowChanges();
        button.Text = "Boost";
        ScreenButtons.ShowChanges();
        Assert.Single(_shown);

        button.Visible = false;
        ScreenButtons.ShowChanges();
        Assert.Empty(_shown[^1]);
    }

    [Fact]
    public void DisappearsWithItsMod()
    {
        StarryButtons.Add("Boost");
        ModManager.Current!.SetEnabled(typeof(TestMod).Assembly.GetName().Name!, false);
        ModManager.Current.CleanUpDisabled();
        ScreenButtons.ShowChanges();

        Assert.Empty(_shown[^1]);
    }

    [Fact]
    public void DisablesAModWhoseButtonKeepsFailing()
    {
        StarryButtons.Add("Broken", () => throw new InvalidOperationException());
        for (var i = 0; i < 10; i++)
        {
            Touch("tap");
        }

        Assert.True(ModManager.Current!.Mods[0].HasFailed);
    }
}
