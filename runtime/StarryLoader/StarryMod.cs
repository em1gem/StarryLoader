using HarmonyLib;
using StarryLoader.Internal;

namespace StarryLoader;

/// <summary>The base class of every mod. All callbacks run on Unity's main thread.</summary>
public abstract class StarryMod
{
    /// <summary>Every running mod, in loading order.</summary>
    public static IReadOnlyList<StarryMod> RegisteredMods =>
        ModManager.Current?.Mods.Where(mod => mod.IsRunning).Select(mod => mod.Mod).ToArray() ?? Array.Empty<StarryMod>();

    public StarryInfoAttribute Info { get; internal set; } = null!;

    public StarryLogger.Instance LoggerInstance { get; internal set; } = null!;

    /// <summary>
    /// For patches made in code. Classes with <c>[HarmonyPatch]</c> are applied automatically when the mod loads.
    /// </summary>
    public Harmony HarmonyInstance { get; internal set; } = null!;

    /// <returns>The running mod with this name, or null.</returns>
    public static StarryMod? FindMod(string name, string? author = null) =>
        RegisteredMods.FirstOrDefault(mod => mod.Info.Name == name && (author == null || mod.Info.Author == author));

    /// <summary>Turns the mod off until the game restarts, for example when it finds that it can't work here.</summary>
    /// <param name="reason">Shown to the player.</param>
    public void Unregister(string reason) => ModManager.Current?.Mods.FirstOrDefault(mod => mod.Mod == this)?.Unregister(reason);

    /// <summary>
    /// Runs right after the mod's file is loaded, before its patches are applied and before the mods after it load. The
    /// engine isn't ready yet, so use this only for what has to come first.
    /// </summary>
    public virtual void OnEarlyInitializeMod()
    {
    }

    /// <summary>The engine is ready and the game's first scene is about to start.</summary>
    public virtual void OnInitializeMod()
    {
    }

    /// <summary>Every mod's <see cref="OnInitializeMod"/> has run.</summary>
    public virtual void OnLateInitializeMod()
    {
    }

    /// <summary>The game is closing or the mod was disabled. Android can also end the game without calling this.</summary>
    public virtual void OnDeinitializeMod()
    {
    }

    public virtual void OnUpdate()
    {
    }

    public virtual void OnFixedUpdate()
    {
    }

    public virtual void OnLateUpdate()
    {
    }

    /// <summary>Can run several times per frame.</summary>
    public virtual void OnGUI()
    {
    }

    public virtual void OnSceneWasLoaded(int buildIndex, string sceneName)
    {
    }

    /// <summary>Runs one frame after <see cref="OnSceneWasLoaded"/>, when the scene's objects have started.</summary>
    public virtual void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
    }

    public virtual void OnSceneWasUnloaded(int buildIndex, string sceneName)
    {
    }

    /// <summary>All settings were saved, for example because the player changed one in the mod menu.</summary>
    public virtual void OnPreferencesSaved()
    {
    }

    /// <summary>The player left the game. Save here: Android may end the game while it is in the background.</summary>
    public virtual void OnPause()
    {
    }

    /// <summary>The player came back to the game.</summary>
    public virtual void OnResume()
    {
    }
}
