using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using StarryLoader.Internal;

namespace StarryLoader;

/// <summary>
/// Runs coroutines written in C#. They can yield null, another coroutine method, or anything Unity accepts, such as
/// <c>new WaitForSeconds(1f)</c>.
/// </summary>
public static class StarryCoroutines
{
    /// <summary>Starts a coroutine. It survives scene changes, and ends if its mod is disabled.</summary>
    /// <returns>A token for <see cref="Stop"/>.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static object Start(IEnumerator routine)
    {
        var owner = ModManager.Current?.FindMod(Assembly.GetCallingAssembly());
        return UnityEvents.Component.StartRoutine(routine, owner);
    }

    public static void Stop(object coroutineToken) => UnityEvents.Component.StopRoutine(coroutineToken);
}
