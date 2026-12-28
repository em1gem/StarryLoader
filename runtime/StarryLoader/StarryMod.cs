using HarmonyLib;

namespace StarryLoader;

/// <summary>The base class of every mod. All callbacks run on Unity's main thread.</summary>
public abstract class StarryMod
{
    public StarryInfoAttribute Info { get; internal set; } = null!;

    public StarryLogger.Instance LoggerInstance { get; internal set; } = null!;

    /// <summary>
    /// For patches made in code. Classes with <c>[HarmonyPatch]</c> are applied automatically when the mod loads.
    /// </summary>
    public Harmony HarmonyInstance { get; internal set; } = null!;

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

    /// <summary>The player left the game. Save here: Android may end the game while it is in the background.</summary>
    public virtual void OnPause()
    {
    }

    /// <summary>The player came back to the game.</summary>
    public virtual void OnResume()
    {
    }
}
