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
    private static GameObject _object = null!;
    private static bool _needsGui;
    private static bool _hasGui;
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
            StarryEvents.OnSceneWasInitialized.Run(scene.Index, scene.Name);
        }
        Mods.Run(nameof(StarryMod.OnUpdate), static mod => mod.OnUpdate());
        StarryEvents.OnUpdate.Run();
        // Unity does extra work every frame for a component with OnGUI, so it only exists once something needs it.
        if (!_hasGui && (_needsGui || StarryEvents.OnGUI.HasSubscribers))
        {
            _hasGui = true;
            _object.AddComponent<GuiComponent>();
        }
        ScreenButtons.ShowChanges();
    }

    public static void FixedUpdate()
    {
        Mods.Run(nameof(StarryMod.OnFixedUpdate), static mod => mod.OnFixedUpdate());
        StarryEvents.OnFixedUpdate.Run();
    }

    public static void LateUpdate()
    {
        Mods.Run(nameof(StarryMod.OnLateUpdate), static mod => mod.OnLateUpdate());
        StarryEvents.OnLateUpdate.Run();
    }

    public static void Gui()
    {
        Mods.Run(nameof(StarryMod.OnGUI), static mod => mod.OnGUI());
        StarryEvents.OnGUI.Run();
    }

    public static void Pause(bool paused)
    {
        if (paused)
        {
            // From here on, Android or the player can end the game without anything being wrong.
            Menu.Guard?.Finish();
            Mods.Run(nameof(StarryMod.OnPause), static mod => mod.OnPause());
            StarryEvents.OnPause.Run();
            StarryPreferences.Save();
        }
        else if (_paused) // Unity also reports this once when the game starts.
        {
            Mods.Run(nameof(StarryMod.OnResume), static mod => mod.OnResume());
            StarryEvents.OnResume.Run();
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
        _object = new GameObject("StarryLoader");
        UnityEngine.Object.DontDestroyOnLoad(_object);
        _component = _object.AddComponent<LoaderComponent>();
        _startedAt = Environment.TickCount64;
        StarryLogger.Write(LogLevel.Info, "StarryLoader", $"engine ready, game {StarryEnvironment.GameVersion}");

        foreach (var mod in Mods.Mods)
        {
            mod.Run("Registering its types", _ => RegisterTypes(mod.Assembly), mustSucceed: true);
        }
        Mods.Run(nameof(StarryMod.OnInitializeMod), static mod => mod.OnInitializeMod(), mustSucceed: true);
        _needsGui = Mods.Mods.Any(mod => Overrides(mod.Mod, nameof(StarryMod.OnGUI)));
    }

    private static void SceneLoaded(Scene scene)
    {
        var (index, name) = (scene.buildIndex, scene.name);
        LoadedScenes.Enqueue((index, name));
        Mods.Run(nameof(StarryMod.OnSceneWasLoaded), mod => mod.OnSceneWasLoaded(index, name));
        StarryEvents.OnSceneWasLoaded.Run(index, name);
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
        StarryEvents.OnSceneWasUnloaded.Run(index, name);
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
