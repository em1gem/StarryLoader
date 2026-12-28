using System.Reflection;
using System.Runtime.Loader;
using HarmonyLib;

namespace StarryLoader.Internal;

/// <summary>Loads mods and passes the game's events on to them.</summary>
internal sealed class ModManager
{
    private readonly List<LoadedMod> _mods = new();
    private readonly HashSet<LoadedMod> _cleanedUp = new();
    private readonly List<InstalledMod> _installed = new();
    private readonly List<ModHeader> _headers = new();

    public static ModManager? Current { get; set; }

    public IReadOnlyList<LoadedMod> Mods => _mods;

    /// <summary>Every mod in the folder, including those that are off or can't be loaded.</summary>
    public IReadOnlyList<InstalledMod> Installed => _installed;

    /// <summary>Loads every mod in a folder and applies its patches. A mod that can't load doesn't stop the others.</summary>
    /// <param name="directory">The Mods folder.</param>
    /// <param name="withMods">False to only list the mods, without running any of their code.</param>
    public void LoadAll(string directory, bool withMods = true)
    {
        if (withMods)
        {
            ModList.Failed.Clear();
        }
        foreach (var mod in LoadOrder.Sort(ReadHeaders(directory)))
        {
            if (ModList.Disabled.Contains(mod.Id) || !withMods)
            {
                _installed.Add(new InstalledMod(mod.Id, mod.Name, mod.Version, mod.Author) { Enabled = !ModList.Disabled.Contains(mod.Id) });
                continue;
            }
            try
            {
                CheckRequirements(mod);
                Load(AssemblyLoadContext.Default.LoadFromAssemblyName(new AssemblyName(mod.Id)));
                _headers.Add(mod);
            }
            catch (Exception e)
            {
                Log(LogLevel.Error, $"{mod.Name} can't be loaded: {Explain(e)}");
                ModList.Failed.Set(mod.Id, true);
                _installed.Add(new InstalledMod(mod.Id, mod.Name, mod.Version, mod.Author)
                {
                    Problem = $"Can't be loaded: {(IsExplained(e) ? e.Message : "see the log.")}",
                });
            }
        }
        Log(LogLevel.Info, _mods.Count == 1 ? "1 mod loaded" : $"{_mods.Count} mods loaded");
    }

    public void Load(Assembly assembly)
    {
        if (FindMod(assembly) != null)
        {
            throw new ModException("another file in Mods contains the same mod. Delete one of them.");
        }
        if (assembly.GetReferencedAssemblies().Any(reference => reference.Name == "MelonLoader"))
        {
            throw new ModException("it is a MelonLoader mod for the PC game. Ask its author for a StarryLoader version.");
        }
        var info = assembly.GetCustomAttribute<StarryInfoAttribute>()
            ?? throw new ModException("it has no [assembly: StarryInfo(...)]. If it is a library, put it in UserLibs.");
        if (!typeof(StarryMod).IsAssignableFrom(info.ModType) || info.ModType.IsAbstract)
        {
            throw new ModException($"{info.ModType} in its StarryInfo isn't a class that extends StarryMod.");
        }
        var mod = new LoadedMod((StarryMod)Activator.CreateInstance(info.ModType)!, info, assembly);
        _mods.Add(mod);
        _installed.Add(new InstalledMod(assembly.GetName().Name!, info.Name, info.Version, info.Author) { Loaded = mod });
        Log(LogLevel.Info, $"loaded {info.Name} {info.Version} by {info.Author}");
        mod.Run(nameof(StarryMod.OnEarlyInitializeMod), static mod => mod.OnEarlyInitializeMod(), mustSucceed: true);
        if (mod.IsRunning && !assembly.IsDefined(typeof(HarmonyDontPatchAllAttribute)))
        {
            ApplyPatches(mod);
        }
    }

    /// <summary>Remembers the player's choice. Mods stop right away, but only start with the game.</summary>
    public void SetEnabled(string id, bool enabled)
    {
        if (_installed.Find(mod => mod.Id == id) is not { } mod || mod.Enabled == enabled)
        {
            return;
        }
        mod.Enabled = enabled;
        ModList.Disabled.Set(id, !enabled);
        if (!enabled)
        {
            mod.Loaded?.Stop();
        }
        Log(LogLevel.Info, $"{mod.Name} was turned {(enabled ? "on" : "off")}");
    }

    public LoadedMod? FindMod(Assembly assembly) => _mods.Find(mod => mod.Assembly == assembly);

    /// <summary>The mod that made a call, also if a library of its own did it.</summary>
    public static LoadedMod? OwnerOf(Assembly caller) => Current?.FindMod(caller) ?? LoadedMod.Current;

    public LoadedMod? FindMod(string harmonyId) => _mods.Find(mod => mod.Mod.HarmonyInstance.Id == harmonyId);

    public T? FindMod<T>() where T : StarryMod => _mods.Select(mod => mod.Mod).OfType<T>().FirstOrDefault();

    /// <summary>Handles an exception from a patch. The game function it belongs to has gone on without it.</summary>
    public void ReportPatchError(string harmonyId, string message)
    {
        if (FindMod(harmonyId) is { } mod)
        {
            mod.ReportError(message);
        }
        else
        {
            Log(LogLevel.Error, message);
        }
    }

    /// <summary>Runs one callback of every running mod, in loading order.</summary>
    public void Run(string callback, Action<StarryMod> action, bool mustSucceed = false)
    {
        foreach (var mod in _mods)
        {
            mod.Run(callback, action, mustSucceed);
        }
    }

    /// <summary>
    /// Removes the patches of mods that were disabled. Must run outside patched functions, because it takes away the
    /// code that they are running.
    /// </summary>
    public void CleanUpDisabled()
    {
        foreach (var mod in _mods)
        {
            if (mod.IsRunning || !_cleanedUp.Add(mod))
            {
                continue;
            }
            RemovePatches(mod.Mod.HarmonyInstance);
            ScreenButtons.RemoveOf(mod);
            NativeHooks.DetachOf(mod);
            mod.CleanUps.ForEach(cleanUp => cleanUp());
            try
            {
                mod.Mod.OnDeinitializeMod();
            }
            catch (Exception e)
            {
                mod.Mod.LoggerInstance.Error("OnDeinitializeMod failed", e);
            }
        }
    }

    private static void RemovePatches(Harmony harmony)
    {
        foreach (var function in harmony.GetPatchedMethods().ToList())
        {
            try
            {
                harmony.Unpatch(function, HarmonyPatchType.All, harmony.Id);
            }
            catch (NotSupportedException)
            {
                // Harmony also lists the patches that were refused. Those never changed anything.
            }
        }
    }

    // A patch whose function is gone, for example after a game update, shouldn't take the mod's other patches with it.
    private static void ApplyPatches(LoadedMod mod)
    {
        foreach (var type in mod.Assembly.GetTypes())
        {
            try
            {
                mod.Mod.HarmonyInstance.CreateClassProcessor(type).Patch();
            }
            catch (Exception e)
            {
                mod.Mod.LoggerInstance.Error($"The patch {type.FullName} was not applied: {Explain(e.InnerException ?? e)}");
            }
        }
    }

    private static List<ModHeader> ReadHeaders(string directory)
    {
        var headers = new List<ModHeader>();
        foreach (var path in Directory.GetFiles(directory, "*.dll"))
        {
            try
            {
                headers.Add(ModHeader.Read(path));
            }
            catch (BadImageFormatException)
            {
                // Already reported when the folder was searched.
            }
        }
        return headers;
    }

    private void CheckRequirements(ModHeader mod)
    {
        if (mod.MinimumLoader is { } minimum && Version.Parse(minimum) > Version.Parse(StarryEnvironment.LoaderVersion))
        {
            throw new ModException($"it needs StarryLoader {minimum} or newer. Update the StarryLoader app, then update this copy in it.");
        }
        if (mod.GameVersions.Count > 0 && !mod.GameVersions.Contains(StarryEnvironment.GameVersion))
        {
            throw new ModException($"it is made for game version {string.Join(" or ", mod.GameVersions)}, and this is {StarryEnvironment.GameVersion}.");
        }
        foreach (var needed in mod.Dependencies)
        {
            if (_headers.Exists(other => other.Id == needed) || File.Exists(Path.Combine(StarryEnvironment.UserLibsDirectory, needed + ".dll")))
            {
                continue;
            }
            throw new ModException(_installed.Find(other => other.Id == needed) switch
            {
                null => $"it needs {needed}, which isn't installed.",
                { Enabled: false } other => $"it needs {other.Name}, which is turned off.",
                var other => $"it needs {other.Name}, which could not be loaded.",
            });
        }
        if (_headers.Find(other => mod.IncompatibleMods.Contains(other.Id) || other.IncompatibleMods.Contains(mod.Id)) is { } conflict)
        {
            throw new ModException($"it can't run together with {conflict.Name}. Turn one of them off.");
        }
    }

    private static string Explain(Exception e) => IsExplained(e) ? e.Message : e.ToString();

    private static bool IsExplained(Exception e) => e is ModException or NotSupportedException or ArgumentException;

    private static void Log(LogLevel level, string message) => StarryLogger.Write(level, "StarryLoader", message);
}
