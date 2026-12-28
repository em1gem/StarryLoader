using System.Reflection;
using Mono.Cecil;
using Xunit;
using StarryLoader.Internal;

namespace StarryLoader.Tests;

public sealed class ModManagerTest : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("starry").FullName;
    private readonly List<string> _log = new();
    private readonly ModManager _manager = new();

    public ModManagerTest()
    {
        StarryEnvironment.BaseDirectory = _directory;
        StarryLogger.Output = (level, line) => _log.Add($"{level} {line}");
    }

    public void Dispose()
    {
        StarryLogger.Output = (_, _) => { };
        Directory.Delete(_directory, recursive: true);
    }

    private TestMod LoadTestMod()
    {
        _manager.Load(typeof(TestMod).Assembly);
        return (TestMod)_manager.Mods[0].Mod;
    }

    private void Update() => _manager.Run("OnUpdate", mod => mod.OnUpdate());

    [Fact]
    public void LoadsAModAndTellsItWhoItIs()
    {
        var mod = LoadTestMod();

        Assert.Same(mod, _manager.FindMod<TestMod>());
        Assert.Equal("Test Mod", mod.Info.Name);
        Assert.Contains("Info [StarryLoader] loaded Test Mod 1.2.3 by Tester", _log);
    }

    [Fact]
    public void RefusesTheSameModTwice()
    {
        LoadTestMod();

        Assert.Throws<ModException>(() => LoadTestMod());
        Assert.Single(_manager.Mods);
    }

    [Fact]
    public void RefusesALibraryWithoutStarryInfo()
    {
        var error = Assert.Throws<ModException>(() => _manager.Load(typeof(FactAttribute).Assembly));

        Assert.Contains("UserLibs", error.Message);
    }

    [Fact]
    public void ExplainsThatMelonLoaderModsCannotRun()
    {
        using var definition = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition("PcMod", new Version(1, 0)), "PcMod", ModuleKind.Dll);
        definition.MainModule.AssemblyReferences.Add(new AssemblyNameReference("MelonLoader", new Version(0, 7)));
        using var stream = new MemoryStream();
        definition.Write(stream);

        var error = Assert.Throws<ModException>(() => _manager.Load(Assembly.Load(stream.ToArray())));

        Assert.Contains("MelonLoader mod for the PC game", error.Message);
    }

    [Fact]
    public void KeepsAModThatFailsOnce()
    {
        var mod = LoadTestMod();
        mod.Broken = true;
        Update();
        mod.Broken = false;
        Update();

        Assert.Equal(2, mod.Updates);
        Assert.True(_manager.Mods[0].IsRunning);
        Assert.Contains(_log, line => line.StartsWith("Error [Test Mod] OnUpdate failed: System.InvalidOperationException: broken update"));
    }

    [Fact]
    public void DisablesAModThatKeepsFailing()
    {
        var mod = LoadTestMod();
        mod.Broken = true;
        for (var i = 0; i < 20; i++)
        {
            Update();
        }

        Assert.Equal(10, mod.Updates);
        Assert.Single(_log, line => line.Contains("Test Mod is disabled until the game restarts"));
    }

    [Fact]
    public void DisablesAModThatCannotStartRightAway()
    {
        LoadTestMod();
        _manager.Run("OnInitializeMod", _ => throw new InvalidOperationException(), mustSucceed: true);

        Assert.False(_manager.Mods[0].IsRunning);
    }

    [Fact]
    public void CleansUpADisabledModOnce()
    {
        var mod = LoadTestMod();
        _manager.CleanUpDisabled();
        Assert.False(mod.Deinitialized);

        _manager.Mods[0].ReportError("stop", disable: true);
        _manager.CleanUpDisabled();
        Assert.True(mod.Deinitialized);
    }

    [Fact]
    public void CountsPatchErrorsAgainstTheirMod()
    {
        var mod = LoadTestMod();
        for (var i = 0; i < 10; i++)
        {
            _manager.ReportPatchError(mod.HarmonyInstance.Id, "patch failed");
        }

        Assert.False(_manager.Mods[0].IsRunning);
    }

    [Fact]
    public void FindsOtherModsAndLetsAModTurnItselfOff()
    {
        ModManager.Current = _manager;
        try
        {
            var mod = LoadTestMod();
            Assert.Same(mod, StarryMod.FindMod("Test Mod", "Tester"));
            Assert.Null(StarryMod.FindMod("Test Mod", "Somebody"));

            mod.Unregister("not today");
            Assert.Empty(StarryMod.RegisteredMods);
            Assert.Equal("Turned itself off: not today", (string)Menu.Describe()["mods"]![0]!["status"]!);
        }
        finally
        {
            ModManager.Current = null;
        }
    }
}
