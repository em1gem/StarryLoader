namespace StarryLoader;

/// <summary>
/// The callbacks of <see cref="StarryMod"/> as events, for code that isn't in the mod's main class or that only needs them
/// for a while. They run after the mods' own callbacks.
/// </summary>
public static class StarryEvents
{
    public static StarryEvent OnUpdate { get; } = new(nameof(OnUpdate));

    public static StarryEvent OnFixedUpdate { get; } = new(nameof(OnFixedUpdate));

    public static StarryEvent OnLateUpdate { get; } = new(nameof(OnLateUpdate));

    /// <summary>Can run several times per frame.</summary>
    public static StarryEvent OnGUI { get; } = new(nameof(OnGUI));

    /// <summary>Receives the scene's build index and name.</summary>
    public static StarryEvent<int, string> OnSceneWasLoaded { get; } = new(nameof(OnSceneWasLoaded));

    /// <summary>Receives the scene's build index and name.</summary>
    public static StarryEvent<int, string> OnSceneWasInitialized { get; } = new(nameof(OnSceneWasInitialized));

    /// <summary>Receives the scene's build index and name.</summary>
    public static StarryEvent<int, string> OnSceneWasUnloaded { get; } = new(nameof(OnSceneWasUnloaded));

    public static StarryEvent OnPause { get; } = new(nameof(OnPause));

    public static StarryEvent OnResume { get; } = new(nameof(OnResume));
}
