using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.Startup;
using StarryLoader.Internal;

namespace StarryLoader;

/// <summary>
/// Replaces a native function, for what Harmony can't patch. An exception that leaves the replacement ends the game, so it
/// needs its own try/catch.
/// </summary>
/// <typeparam name="T">A delegate type with the native function's signature.</typeparam>
public sealed class NativeHook<T> : INativeHook where T : Delegate
{
    private IDetour? _hook;
    private T? _trampoline;

    /// <param name="target">The address of the function. Only one hook or Harmony patch fits on it.</param>
    /// <param name="detour">Runs instead of the function.</param>
    public NativeHook(IntPtr target, T detour)
    {
        if (target == IntPtr.Zero)
        {
            throw new ArgumentException("There is no function at address 0.", nameof(target));
        }
        Target = target;
        Detour = detour;
    }

    public IntPtr Target { get; }

    public T Detour { get; }

    public bool IsHooked => _hook != null;

    /// <summary>The original function.</summary>
    public T Trampoline => _trampoline ?? throw new InvalidOperationException("The hook isn't attached.");

    /// <summary>Starts replacing the function. The hook is detached by itself when the mod is disabled.</summary>
    public void Attach()
    {
        if (_hook != null)
        {
            return;
        }
        var hook = Il2CppInteropRuntime.Instance.DetourProvider.Create(Target, Detour);
        _trampoline = hook.GenerateTrampoline<T>();
        hook.Apply();
        _hook = hook;
        NativeHooks.Add(this, ModManager.Current?.FindMod(Detour.Method.Module.Assembly));
    }

    public void Detach()
    {
        _hook?.Dispose();
        _hook = null;
        _trampoline = null;
        NativeHooks.Remove(this);
    }
}
