using Xunit;

namespace StarryLoader.Tests;

public sealed class StarryPreferencesTest : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("starry").FullName;

    private string FilePath => Path.Combine(_directory, "UserData", "Preferences.json");

    public StarryPreferencesTest() => StarryPreferences.Load(FilePath);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void KeepsValuesBetweenRuns()
    {
        StarryPreferences.CreateCategory("mod").CreateEntry("speed", 1.5f).Value = 3.25f;
        StarryPreferences.Save();
        StarryPreferences.Load(FilePath);

        Assert.Equal(3.25f, StarryPreferences.CreateCategory("mod").CreateEntry("speed", 1.5f).Value);
    }

    [Fact]
    public void KeepsSettingsOfModsThatAreNotLoaded()
    {
        StarryPreferences.CreateCategory("other").CreateEntry("name", "a").Value = "b";
        StarryPreferences.Save();
        StarryPreferences.Load(FilePath);
        StarryPreferences.CreateCategory("mod").CreateEntry("on", true);
        StarryPreferences.Save();
        StarryPreferences.Load(FilePath);

        Assert.Equal("b", StarryPreferences.CreateCategory("other").CreateEntry("name", "a").Value);
    }

    [Fact]
    public void UsesTheDefaultWhenTheSavedTypeIsDifferent()
    {
        StarryPreferences.CreateCategory("mod").CreateEntry("value", "text");
        StarryPreferences.Save();
        StarryPreferences.Load(FilePath);

        Assert.Equal(7, StarryPreferences.CreateCategory("mod").CreateEntry("value", 7).Value);
    }

    [Fact]
    public void KeepsABrokenFileAside()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{ not json");
        StarryPreferences.Load(FilePath);

        Assert.Equal("{ not json", File.ReadAllText(FilePath + ".broken"));
    }

    [Fact]
    public void TellsAboutChangesOnlyWhenTheValueChanges()
    {
        var entry = StarryPreferences.CreateCategory("mod").CreateEntry("count", 1);
        var changes = new List<(int, int)>();
        entry.OnEntryValueChanged += (old, value) => changes.Add((old, value));
        entry.Value = 1;
        entry.Value = 2;

        Assert.Equal(new[] { (1, 2) }, changes);
    }
}
