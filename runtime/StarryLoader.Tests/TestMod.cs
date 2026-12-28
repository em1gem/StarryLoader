using Xunit;

using StarryLoader;
using StarryLoader.Tests;

[assembly: StarryInfo(typeof(TestMod), "Test Mod", "1.2.3", "Tester")]
// The log, the settings and the loaded mods are shared by the whole process.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace StarryLoader.Tests;

public sealed class TestMod : StarryMod
{
    public int Updates { get; private set; }

    public bool Broken { get; set; }

    public bool Deinitialized { get; private set; }

    public override void OnUpdate()
    {
        Updates++;
        if (Broken)
        {
            throw new InvalidOperationException("broken update");
        }
    }

    public override void OnDeinitializeMod() => Deinitialized = true;
}
