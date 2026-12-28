using StarryLoader.Internal;
using Xunit;

namespace StarryLoader.Tests;

public sealed class StartupGuardTest : IDisposable
{
    private readonly string _path = Path.GetTempFileName();

    public void Dispose() => File.Delete(_path);

    private StartupGuard Start() => new(_path);

    [Fact]
    public void TurnsModsOffAfterTwoCrashes()
    {
        Assert.Equal(StartMode.Normal, Start().Mode);
        Assert.Equal(StartMode.Normal, Start().Mode);
        Assert.Equal(StartMode.WithoutMods, Start().Mode);
    }

    [Fact]
    public void ForgetsACrashAfterAGoodStart()
    {
        Start();
        Start().Finish();
        Start();

        Assert.Equal(StartMode.Normal, Start().Mode);
    }

    [Fact]
    public void KeepsModsOffUntilThePlayerTurnsThemOn()
    {
        Start();
        Start();
        Start().Finish();
        var guard = Start();
        Assert.Equal(StartMode.WithoutMods, guard.Mode);

        guard.Reset();
        guard.Finish();
        Assert.Equal(StartMode.Normal, Start().Mode);
    }

    [Fact]
    public void GivesUpWhenItKeepsCrashingWithoutMods()
    {
        for (var i = 0; i < 4; i++)
        {
            Start();
        }

        Assert.Equal(StartMode.Off, Start().Mode);
    }
}
