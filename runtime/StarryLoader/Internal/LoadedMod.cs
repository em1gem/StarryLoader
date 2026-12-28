using System.Reflection;
using HarmonyLib;

namespace StarryLoader.Internal;

internal sealed class LoadedMod
{
    // One bad frame, for example during a scene change, shouldn't cost the player the mod.
    private const int MaxErrors = 10;

    [ThreadStatic]
    private static LoadedMod? _current;

    private int _errors;

    public LoadedMod(StarryMod mod, StarryInfoAttribute info, Assembly assembly)
    {
        Mod = mod;
        Info = info;
        Assembly = assembly;
        mod.Info = info;
        mod.LoggerInstance = new StarryLogger.Instance(info.Name);
        mod.HarmonyInstance = new Harmony($"{assembly.GetName().Name}:{info.Name}");
    }

    /// <summary>The mod whose callback is running on this thread.</summary>
    public static LoadedMod? Current => _current;

    public StarryMod Mod { get; }

    public StarryInfoAttribute Info { get; }

    public Assembly Assembly { get; }

    /// <summary>False once the mod is disabled, or about to be.</summary>
    public bool IsRunning { get; private set; } = true;

    /// <summary>True if errors ended the mod, not the player.</summary>
    public bool HasFailed { get; private set; }

    /// <summary>Why the mod turned itself off, if it did.</summary>
    public string? StopReason { get; private set; }

    /// <summary>What to undo once the mod is disabled.</summary>
    public List<Action> CleanUps { get; } = new();

    /// <summary>Runs one callback. Exceptions are logged and never reach the game.</summary>
    public void Run(string callback, Action<StarryMod> action, bool mustSucceed = false)
    {
        if (!IsRunning)
        {
            return;
        }
        var outer = _current;
        _current = this;
        try
        {
            action(Mod);
        }
        catch (Exception e)
        {
            ReportError($"{callback} failed: {e}", mustSucceed);
        }
        finally
        {
            _current = outer;
        }
    }

    /// <summary>Stops the mod because the player turned it off.</summary>
    public void Stop() => IsRunning = false;

    /// <summary>Stops the mod because it asked for that.</summary>
    public void Unregister(string reason)
    {
        if (!IsRunning)
        {
            return;
        }
        IsRunning = false;
        StopReason = reason;
        StarryLogger.Write(LogLevel.Info, "StarryLoader", $"{Info.Name} turned itself off: {reason}");
    }

    public void ReportError(string message, bool disable = false)
    {
        Mod.LoggerInstance.Error(message);
        if (!IsRunning || (Interlocked.Increment(ref _errors) < MaxErrors && !disable))
        {
            return;
        }
        IsRunning = false;
        HasFailed = true;
        ModList.Failed.Set(Assembly.GetName().Name!, true);
        StarryLogger.Write(LogLevel.Error, "StarryLoader",
            $"{Info.Name} is disabled until the game restarts, because {(disable ? "it could not start" : "it keeps failing")}.");
    }
}
