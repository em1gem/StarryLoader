using System.Runtime.InteropServices;

namespace StarryLoader.Host;

public static class EntryPoint
{
    /// <summary>Called by the native bootstrap on Unity's main thread, once the game engine has started.</summary>
    /// <returns>0 on success. Exceptions must not reach native code, where they would end the game.</returns>
    [UnmanagedCallersOnly]
    public static int Start()
    {
        try
        {
            AndroidLog.Info($"[managed] {RuntimeInformation.FrameworkDescription} on {RuntimeInformation.RuntimeIdentifier}");
            return 0;
        }
        catch (Exception e)
        {
            AndroidLog.Error($"[managed] start failed: {e}");
            return 1;
        }
    }
}
