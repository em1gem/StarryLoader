using StarryLoader.Internal;

namespace StarryLoader;

/// <summary>Reaches a mod from anywhere in its code, for example from a patch: <c>Starry&lt;Main&gt;.Logger.Msg("hi")</c>.</summary>
/// <typeparam name="T">The mod's main class.</typeparam>
public static class Starry<T> where T : StarryMod
{
    public static T Instance => ModManager.Current?.FindMod<T>()
        ?? throw new InvalidOperationException($"{typeof(T)} isn't a loaded mod.");

    public static StarryLogger.Instance Logger => Instance.LoggerInstance;
}
