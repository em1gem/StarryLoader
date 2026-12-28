using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StarryLoader.Internal;

/// <summary>Turns the engine's events into mod callbacks.</summary>
internal static class UnityEvents
{
    // Long enough to reach the menu, where most mods do their first work.
    private const int SafeAfterMilliseconds = 15_000;

    private static readonly Queue<(int Index, string Name)> LoadedScenes = new();
    private static readonly RegisterTypeOptions Quiet = new() { LogSuccess = false };
    private static LoaderComponent? _component;
    private static bool _lateInitialized;
    private static bool _paused;
    private static long _startedAt;

    public static LoaderComponent Component =>
        _component ?? throw new InvalidOperationException("The engine isn't ready before OnInitializeMod.");

    private static ModManager Mods => ModManager.Current!;

    /// <summary>Waits for the engine's first scene. Game objects can't be created before that.</summary>
    public static void Install()
    {
        var harmony = new Harmony("StarryLoader");
        Patch(nameof(SceneManager.Internal_ActiveSceneChanged), prefix: nameof(EnsureStarted));
        Patch(nameof(SceneManager.Internal_SceneLoaded), prefix: nameof(EnsureStarted), postfix: nameof(SceneLoaded));
        Patch(nameof(SceneManager.Internal_SceneUnloaded), postfix: nameof(SceneUnloaded));

        void Patch(string target, string? prefix = null, string? postfix = null) =>
            harmony.Patch(AccessTools.Method(typeof(SceneManager), target), Own(prefix), Own(postfix));

        static HarmonyMethod? Own(string? name) => name == null ? null : new HarmonyMethod(typeof(UnityEvents), name);
    }

    public static void Update()
    {
        Menu.ProcessMessages();
        Mods.CleanUpDisabled();
        if (Environment.TickCount64 - _startedAt > SafeAfterMilliseconds)
        {
            Menu.Guard?.Finish();
        }
        if (!_lateInitialized)
        {
            _lateInitialized = true;
            Mods.Run(nameof(StarryMod.OnLateInitializeMod), static mod => mod.OnLateInitializeMod(), mustSucceed: true);
        }
        while (LoadedScenes.TryDequeue(out var scene))
        {
            Mods.Run(nameof(StarryMod.OnSceneWasInitialized), mod => mod.OnSceneWasInitialized(scene.Index, scene.Name));
        }
        Mods.Run(nameof(StarryMod.OnUpdate), static mod => mod.OnUpdate());
        ScreenButtons.ShowChanges();
    }

    public static void FixedUpdate() => Mods.Run(nameof(StarryMod.OnFixedUpdate), static mod => mod.OnFixedUpdate());

    public static void LateUpdate() => Mods.Run(nameof(StarryMod.OnLateUpdate), static mod => mod.OnLateUpdate());

    public static void Gui() => Mods.Run(nameof(StarryMod.OnGUI), static mod => mod.OnGUI());

    public static void Pause(bool paused)
    {
        if (paused)
        {
            // From here on, Android or the player can end the game without anything being wrong.
            Menu.Guard?.Finish();
            Mods.Run(nameof(StarryMod.OnPause), static mod => mod.OnPause());
            StarryPreferences.Save();
        }
        else if (_paused) // Unity also reports this once when the game starts.
        {
            Mods.Run(nameof(StarryMod.OnResume), static mod => mod.OnResume());
        }
        _paused = paused;
    }

    public static void Quit()
    {
        Mods.Run(nameof(StarryMod.OnDeinitializeMod), static mod => mod.OnDeinitializeMod());
        StarryPreferences.Save();
    }

    private static void EnsureStarted()
    {
        if (_component != null)
        {
            return;
        }
        ClassInjector.RegisterTypeInIl2Cpp<RoutineWrapper>(new RegisterTypeOptions
        {
            Interfaces = new[] { typeof(Il2CppSystem.Collections.IEnumerator) },
            LogSuccess = false,
        });
        ClassInjector.RegisterTypeInIl2Cpp<LoaderComponent>(Quiet);
        ClassInjector.RegisterTypeInIl2Cpp<GuiComponent>(Quiet);
        var gameObject = new GameObject("StarryLoader");
        UnityEngine.Object.DontDestroyOnLoad(gameObject);
        _component = gameObject.AddComponent<LoaderComponent>();
        _startedAt = Environment.TickCount64;
        StarryLogger.Write(LogLevel.Info, "StarryLoader", $"engine ready, game {StarryEnvironment.GameVersion}");

        foreach (var mod in Mods.Mods)
        {
            mod.Run("Registering its types", _ => RegisterTypes(mod.Assembly), mustSucceed: true);
        }
        Mods.Run(nameof(StarryMod.OnInitializeMod), static mod => mod.OnInitializeMod(), mustSucceed: true);
        // Unity does extra work every frame for each component with OnGUI.
        if (Mods.Mods.Any(mod => Overrides(mod.Mod, nameof(StarryMod.OnGUI))))
        {
            gameObject.AddComponent<GuiComponent>();
        }
    }

    private static void SceneLoaded(Scene scene)
    {
        var (index, name) = (scene.buildIndex, scene.name);
        LoadedScenes.Enqueue((index, name));
        Mods.Run(nameof(StarryMod.OnSceneWasLoaded), mod => mod.OnSceneWasLoaded(index, name));
    }

    private static void SceneUnloaded(Scene scene)
    {
        var (index, name) = (scene.buildIndex, scene.name);
        if (index < 0 && string.IsNullOrEmpty(name))
        {
            // The empty scene that the engine starts with.
            return;
        }
        Mods.Run(nameof(StarryMod.OnSceneWasUnloaded), mod => mod.OnSceneWasUnloaded(index, name));
    }

    // Registering a type also registers its base types, so the order doesn't matter.
    private static void RegisterTypes(Assembly assembly)
    {
        foreach (var type in assembly.GetTypes())
        {
            if (type.IsDefined(typeof(RegisterTypeInIl2CppAttribute), false) && !ClassInjector.IsTypeRegisteredInIl2Cpp(type))
            {
                ClassInjector.RegisterTypeInIl2Cpp(type, Quiet);
            }
        }
    }

    private static bool Overrides(StarryMod mod, string callback) =>
        mod.GetType().GetMethod(callback, Type.EmptyTypes)!.DeclaringType != typeof(StarryMod);
}
