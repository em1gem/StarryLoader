using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.Injection;

namespace StarryLoader.Host;

/// <summary>Lets Il2CppInterop and Harmony hook game functions through the native bootstrap.</summary>
internal sealed class NativeHookProvider : IDetourProvider
{
    public IDetour Create<TDelegate>(nint original, TDelegate target) where TDelegate : Delegate =>
        new NativeHook(original, target);
}

internal sealed partial class NativeHook : IDetour
{
    private readonly Delegate _replacement;
    private bool _applied;

    public NativeHook(nint target, Delegate replacement)
    {
        Arm64Code.EnsureHookable(target);
        Target = target;
        _replacement = replacement;
        Detour = Marshal.GetFunctionPointerForDelegate(replacement);
    }

    public nint Target { get; }

    public nint Detour { get; }

    public nint OriginalTrampoline { get; private set; }

    public void Apply()
    {
        if (_applied)
        {
            return;
        }
        var error = Hook(Target, Detour, out var original);
        if (error != 0)
        {
            throw new InvalidOperationException($"Could not hook the function at 0x{Target:X}, error {error}.");
        }
        OriginalTrampoline = original;
        _applied = true;
    }

    /// <summary>Applies the hook, because the way back to the original only exists once it is in place.</summary>
    public T GenerateTrampoline<T>() where T : Delegate
    {
        Apply();
        return Marshal.GetDelegateForFunctionPointer<T>(OriginalTrampoline);
    }

    public void Dispose()
    {
        if (!_applied)
        {
            return;
        }
        Unhook(Target);
        _applied = false;
        GC.KeepAlive(_replacement);
    }

    [LibraryImport("libstarry.so", EntryPoint = "starry_hook")]
    private static partial int Hook(nint target, nint replacement, out nint original);

    [LibraryImport("libstarry.so", EntryPoint = "starry_unhook")]
    private static partial int Unhook(nint target);
}
