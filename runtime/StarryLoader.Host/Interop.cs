using System.Runtime.Loader;
using AssetRipper.Primitives;
using HarmonyLib;
using HarmonyLib.Public.Patching;
using Il2CppInterop.Common;
using Il2CppInterop.HarmonySupport;
using Il2CppInterop.Runtime.Startup;

namespace StarryLoader.Host;

/// <summary>Gives C# access to the game's own classes.</summary>
internal static class Interop
{
    // Every supported game build uses this version. The patcher refuses other builds.
    private static readonly UnityVersion GameUnityVersion = UnityVersion.Parse("6000.3.27f1");

    public static void Start(string assemblyDirectory)
    {
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            var path = Path.Combine(assemblyDirectory, name.Name + ".dll");
            return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
        };
        AndroidPlatform.Register();
        PatchManager.ResolvePatcher -= ManagedMethodPatcher.TryResolve;
        Il2CppInteropRuntime
            .Create(new RuntimeConfiguration { UnityVersion = GameUnityVersion, DetourProvider = new NativeHookProvider() })
            .AddLogger(new InteropLogger())
            .AddHarmonySupport()
            .Start();
        PatchManager.ResolvePatcher += RefuseOtherMethods;
        AndroidLog.Info("[interop] ready");
    }

    private static void RefuseOtherMethods(object? sender, PatchManager.PatcherResolverEventArgs args)
    {
        if (args.MethodPatcher == null)
        {
            throw new NotSupportedException(
                $"{args.Original.FullDescription()} can't be patched on Android. Only the game's own functions can.");
        }
    }
}
