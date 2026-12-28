using System.Reflection;
using System.Runtime.Loader;
using HarmonyLib;
using Mono.Cecil;

namespace StarryLoader.Internal;

/// <summary>Loads mods and passes the game's events on to them.</summary>
internal sealed class ModManager
{
    private readonly List<LoadedMod> _mods = new();
    private readonly HashSet<LoadedMod> _cleanedUp = new();
    private readonly List<InstalledMod> _installed = new();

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
        foreach (var path in Directory.GetFiles(directory, "*.dll").OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var name = AssemblyName.GetAssemblyName(path);
                if (ModList.Disabled.Contains(name.Name!) || !withMods)
                {
                    _installed.Add(ReadInfo(path, name.Name!));
                    continue;
                }
                Load(AssemblyLoadContext.Default.LoadFromAssemblyName(name));
            }
            catch (BadImageFormatException)
            {
                // Already reported when the folder was searched.
            }
            catch (Exception e)
            {
                var file = Path.GetFileName(path);
                Log(LogLevel.Error, $"{file} can't be loaded: {Explain(e)}");
                ModList.Failed.Set(Path.GetFileNameWithoutExtension(path), true);
                _installed.Add(new InstalledMod(Path.GetFileNameWithoutExtension(path), file)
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
        ApplyPatches(mod);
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

    /// <summary>Reads a mod's name from its file, because loading it would let it run code.</summary>
    private InstalledMod ReadInfo(string path, string id)
    {
        using var assembly = AssemblyDefinition.ReadAssembly(path);
        var info = assembly.CustomAttributes.FirstOrDefault(a => a.AttributeType.FullName == typeof(StarryInfoAttribute).FullName);
        string Argument(int index) => info?.ConstructorArguments[index].Value as string ?? "";
        return new InstalledMod(id, info == null ? id : Argument(1), Argument(2), Argument(3)) { Enabled = !ModList.Disabled.Contains(id) };
    }

    private static string Explain(Exception e) => IsExplained(e) ? e.Message : e.ToString();

    private static bool IsExplained(Exception e) => e is ModException or NotSupportedException or ArgumentException;

    private static void Log(LogLevel level, string message) => StarryLogger.Write(level, "StarryLoader", message);
}
