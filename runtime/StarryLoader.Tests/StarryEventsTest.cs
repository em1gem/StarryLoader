using StarryLoader.Internal;
using Xunit;

namespace StarryLoader.Tests;

public sealed class StarryEventsTest : IDisposable
{
    private readonly StarryEvent _event = new("OnTest");
    private readonly List<string> _calls = new();

    public void Dispose() => ModManager.Current = null;

    [Fact]
    public void RunsLowerPrioritiesFirst()
    {
        _event.Subscribe(() => _calls.Add("last"), 5);
        _event.Subscribe(() => _calls.Add("first"), -5);
        _event.Subscribe(() => _calls.Add("middle"));
        _event.Run();

        Assert.Equal(new[] { "first", "middle", "last" }, _calls);
    }

    [Fact]
    public void LetsAMethodUnsubscribeWhileItRuns()
    {
        void Once()
        {
            _calls.Add("once");
            _event.Unsubscribe(Once);
        }

        _event.Subscribe(Once);
        _event.Subscribe(() => _calls.Add("always"));
        _event.Run();
        _event.Run();

        Assert.Equal(new[] { "once", "always", "always" }, _calls);
    }

    [Fact]
    public void PassesTheScene()
    {
        var scenes = new StarryEvent<int, string>("OnSceneTest");
        scenes.Subscribe((index, name) => _calls.Add($"{index} {name}"));
        scenes.Run(3, "Level1");

        Assert.Equal(new[] { "3 Level1" }, _calls);
    }

    [Fact]
    public void DropsALibraryThatFails()
    {
        _event.Subscribe(() => throw new InvalidOperationException());
        _event.Run();

        Assert.False(_event.HasSubscribers);
    }

    [Fact]
    public void StopsTogetherWithItsMod()
    {
        ModManager.Current = new ModManager();
        ModManager.Current.Load(typeof(TestMod).Assembly);
        _event.Subscribe(() => _calls.Add("run"));
        _event.Run();
        ModManager.Current.Mods[0].Stop();
        _event.Run();

        Assert.Equal(new[] { "run" }, _calls);
    }
}
