using StarryLoader.Internal;
using Xunit;

namespace StarryLoader.Tests;

public sealed class LoadOrderTest : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("starry").FullName;
    private readonly List<string> _log = new();
    private readonly ModManager _manager = new();

    public LoadOrderTest()
    {
        StarryEnvironment.BaseDirectory = _directory;
        StarryLogger.Output = (_, line) => _log.Add(line);
        Directory.CreateDirectory(StarryEnvironment.ModsDirectory);
        Directory.CreateDirectory(StarryEnvironment.UserLibsDirectory);
    }

    public void Dispose()
    {
        StarryLogger.Output = (_, _) => { };
        Directory.Delete(_directory, recursive: true);
    }

    private static string Write(string name, params (Type, object)[] attributes)
    {
        var id = ModWriter.NewId(name);
        ModWriter.Write(StarryEnvironment.ModsDirectory, id, attributes);
        return id;
    }

    private string[] Load()
    {
        ModAssemblies.AddFolder(StarryEnvironment.ModsDirectory);
        _manager.LoadAll(StarryEnvironment.ModsDirectory);
        return _manager.Mods.Select(mod => mod.Info.Name).ToArray();
    }

    private string ProblemOf(string name) => _manager.Installed.Single(mod => mod.Name == name).Problem!;

    [Fact]
    public void LoadsByPriorityAndThenByName()
    {
        Write("B");
        Write("A");
        Write("Late", (typeof(StarryPriorityAttribute), 10));
        Write("Zero", (typeof(StarryPriorityAttribute), -10));

        Assert.Equal(new[] { "Zero", "A", "B", "Late" }, Load());
    }

    [Fact]
    public void LoadsWhatAModNeedsFirst()
    {
        var library = Write("Library", (typeof(StarryPriorityAttribute), 5));
        var extra = Write("X");
        Write("A", (typeof(StarryDependenciesAttribute), new[] { library }), (typeof(StarryOptionalDependenciesAttribute), new[] { extra, "Nothing" }));

        Assert.Equal(new[] { "Library", "X", "A" }, Load());
    }

    [Fact]
    public void RefusesAModWithoutWhatItNeeds()
    {
        Write("A", (typeof(StarryDependenciesAttribute), new[] { "Missing" }));
        Write("B");

        Assert.Equal(new[] { "B" }, Load());
        Assert.Equal("Can't be loaded: it needs Missing, which isn't installed.", ProblemOf("A"));
    }

    [Fact]
    public void RefusesAModWhoseDependencyIsTurnedOff()
    {
        var library = Write("Library");
        ModList.Disabled.Set(library, true);
        Write("A", (typeof(StarryDependenciesAttribute), new[] { library }));

        Assert.Empty(Load());
        Assert.Contains("needs Library, which is turned off", ProblemOf("A"));
    }

    [Fact]
    public void RefusesTheWholeChainWhenItsStartCannotLoad()
    {
        var first = Write("First", (typeof(StarryDependenciesAttribute), new[] { "Missing" }));
        Write("Second", (typeof(StarryDependenciesAttribute), new[] { first }));

        Assert.Empty(Load());
        Assert.Contains("needs First, which could not be loaded", ProblemOf("Second"));
    }

    [Fact]
    public void AcceptsALibraryInUserLibs()
    {
        File.WriteAllText(Path.Combine(StarryEnvironment.UserLibsDirectory, "Library.dll"), "");
        Write("A", (typeof(StarryDependenciesAttribute), new[] { "Library" }));

        Assert.Equal(new[] { "A" }, Load());
    }

    [Fact]
    public void SurvivesModsThatNeedEachOther()
    {
        var (a, b) = (ModWriter.NewId("A"), ModWriter.NewId("B"));
        ModWriter.Write(StarryEnvironment.ModsDirectory, a, (typeof(StarryOptionalDependenciesAttribute), new[] { b }));
        ModWriter.Write(StarryEnvironment.ModsDirectory, b, (typeof(StarryOptionalDependenciesAttribute), new[] { a }));

        Assert.Equal(2, Load().Length);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RefusesTheSecondOfTwoIncompatibleMods(bool firstKnows)
    {
        var (a, b) = (ModWriter.NewId("A"), ModWriter.NewId("B"));
        ModWriter.Write(StarryEnvironment.ModsDirectory, a, firstKnows ? new (Type, object)[] { (typeof(StarryIncompatibleModsAttribute), new[] { b }) } : Array.Empty<(Type, object)>());
        ModWriter.Write(StarryEnvironment.ModsDirectory, b, firstKnows ? Array.Empty<(Type, object)>() : new (Type, object)[] { (typeof(StarryIncompatibleModsAttribute), new[] { a }) });

        Assert.Equal(new[] { "A" }, Load());
        Assert.Contains("can't run together with A", ProblemOf("B"));
    }

    [Fact]
    public void RefusesAModForANewerLoader()
    {
        Write("Old", (typeof(StarryLoaderVersionAttribute), "0.1.0"));
        Write("New", (typeof(StarryLoaderVersionAttribute), "99.0.0"));

        Assert.Equal(new[] { "Old" }, Load());
        Assert.Contains("needs StarryLoader 99.0.0 or newer", ProblemOf("New"));
    }
}
