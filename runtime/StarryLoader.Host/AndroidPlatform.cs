using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Mono.Cecil.Cil;
using MonoMod.Core;
using MonoMod.Core.Platforms;
using MonoMod.Core.Utils;
using DetourConfig = MonoMod.RuntimeDetour.DetourConfig;
using DetourContext = MonoMod.RuntimeDetour.DetourContext;
using MonoMod.Utils;

namespace StarryLoader.Host;

/// <summary>
/// MonoMod has no Android support and throws as soon as Harmony asks it which platform this is. This answers that
/// question with a platform that has no features. Game functions don't need any, because <see cref="NativeHook"/> hooks them.
/// </summary>
internal sealed class AndroidPlatform : ISystem, IArchitecture, IRuntime
{
    public static void Register()
    {
        var platform = new AndroidPlatform();
        PlatformTriple.SetPlatformTriple(new PlatformTriple(platform, platform, platform));
        DetourContext.SetGlobalContext(new NoDetours());
    }

    /// <summary>
    /// Refuses a mod's own MonoMod hooks before they exist. If one fails later, .NET tries to undo it when it cleans up,
    /// that fails too, and the game closes.
    /// </summary>
    private sealed class NoDetours : DetourContext
    {
        protected override bool TryGetConfig(out DetourConfig? config)
        {
            config = null;
            return false;
        }

        protected override bool TryGetFactory([MaybeNullWhen(false)] out IDetourFactory detourFactory) => throw Unsupported;
    }

    private static NotSupportedException Unsupported =>
        new("Patching .NET methods isn't supported on Android. Only the game's own functions can be patched.");

    OSKind ISystem.Target => OSKind.Android;
    SystemFeature ISystem.Features => SystemFeature.None;
    Abi? ISystem.DefaultAbi => null;
    IMemoryAllocator ISystem.MemoryAllocator => throw Unsupported;
    INativeExceptionHelper? ISystem.NativeExceptionHelper => null;
    IEnumerable<LoadedModule> ISystem.EnumerateLoadedModules() => throw Unsupported;
    IEnumerable<string?> ISystem.EnumerateLoadedModuleFiles() => throw Unsupported;
    nint ISystem.GetSizeOfReadableMemory(nint start, nint guess) => throw Unsupported;
    void ISystem.PatchData(PatchTargetKind targetKind, nint patchTarget, ReadOnlySpan<byte> data, Span<byte> backup) =>
        throw Unsupported;
    nint ISystem.GetNativeJitHookConfig(int runtimeMajMin) => throw Unsupported;

    ArchitectureKind IArchitecture.Target => ArchitectureKind.Arm64;
    ArchitectureFeature IArchitecture.Features => ArchitectureFeature.None;
    BytePatternCollection IArchitecture.KnownMethodThunks => throw Unsupported;
    IAltEntryFactory IArchitecture.AltEntryFactory => throw Unsupported;
    NativeDetourInfo IArchitecture.ComputeDetourInfo(nint from, nint target, int maxSizeHint) => throw Unsupported;
    int IArchitecture.GetDetourBytes(NativeDetourInfo info, Span<byte> buffer, out IDisposable? allocationHandle) =>
        throw Unsupported;
    NativeDetourInfo IArchitecture.ComputeRetargetInfo(NativeDetourInfo detour, nint target, int maxSizeHint) =>
        throw Unsupported;
    int IArchitecture.GetRetargetBytes(NativeDetourInfo original, NativeDetourInfo retarget, Span<byte> buffer,
        out IDisposable? allocationHandle, out bool needsRepatch, out bool disposeOldAlloc) => throw Unsupported;
    ReadOnlyMemory<IAllocatedMemory> IArchitecture.CreateNativeVtableProxyStubs(nint vtableBase, int vtableSize) =>
        throw Unsupported;
    IAllocatedMemory IArchitecture.CreateSpecialEntryStub(nint target, nint argument) => throw Unsupported;

    RuntimeKind IRuntime.Target => RuntimeKind.CoreCLR;
    RuntimeFeature IRuntime.Features => RuntimeFeature.None;
    Abi IRuntime.Abi => default;
    event OnMethodCompiledCallback? IRuntime.OnMethodCompiled { add => throw Unsupported; remove => throw Unsupported; }
    MethodBase IRuntime.GetIdentifiable(MethodBase method) => method;
    RuntimeMethodHandle IRuntime.GetMethodHandle(MethodBase method) => throw Unsupported;
    void IRuntime.DisableInlining(MethodBase method) => throw Unsupported;
    IDisposable? IRuntime.PinMethodIfNeeded(MethodBase method) => throw Unsupported;
    nint IRuntime.GetMethodEntryPoint(MethodBase method) => throw Unsupported;
    void IRuntime.Compile(MethodBase method) => throw Unsupported;
    bool IRuntime.RequiresGenericContext(MethodBase method) => throw Unsupported;
}
