using System.Text.Json.Nodes;
using StarryLoader.Internal;
using Xunit;

namespace StarryLoader.Tests;

public sealed class StarrySoundTest : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("starry").FullName;
    private readonly List<JsonNode> _sent = new();

    public StarrySoundTest()
    {
        StarryEnvironment.BaseDirectory = _directory;
        Menu.Show = content => _sent.Add(JsonNode.Parse(content)!["sound"]!);
    }

    public void Dispose()
    {
        Menu.Show = _ => { };
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void HandsTheFileToAndroidAndPlaysIt()
    {
        var sound = StarrySound.Load(new byte[] { 1, 2, 3 });
        sound.Play(volume: 7, pitch: 0);

        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes((string)_sent[0]["file"]!));
        Assert.Equal((int)_sent[0]["id"]!, (int)_sent[1]["id"]!);
        Assert.Equal(1, (float)_sent[1]["volume"]!);
        Assert.Equal(0.5f, (float)_sent[1]["pitch"]!);
    }

    [Fact]
    public void GivesEverySoundItsOwnNumber()
    {
        StarrySound.Load(new byte[1]);
        StarrySound.Load(new byte[1]);

        Assert.NotEqual((int)_sent[0]["id"]!, (int)_sent[1]["id"]!);
    }
}
