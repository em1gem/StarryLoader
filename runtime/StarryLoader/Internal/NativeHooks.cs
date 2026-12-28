namespace StarryLoader.Internal;

internal interface INativeHook
{
    void Detach();
}

/// <summary>Keeps attached hooks alive, and knows whose they are.</summary>
internal static class NativeHooks
{
    private static readonly Dictionary<INativeHook, LoadedMod?> Owners = new();

    public static void Add(INativeHook hook, LoadedMod? owner) => Owners.Add(hook, owner);

    public static void Remove(INativeHook hook) => Owners.Remove(hook);

    public static void DetachOf(LoadedMod mod)
    {
        foreach (var hook in Owners.Where(pair => pair.Value == mod).Select(pair => pair.Key).ToList())
        {
            hook.Detach();
        }
    }
}
