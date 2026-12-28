using System.Runtime.InteropServices;
using StarryLoader.Internal;

namespace StarryLoader.Host;

public static class EntryPoint
{
    /// <summary>Called by the native bootstrap on Unity's main thread, once the game engine has started.</summary>
    /// <returns>0 on success. Exceptions must not reach native code, where they would end the game.</returns>
    [UnmanagedCallersOnly]
    public static int Start()
    {
        try
        {
            AndroidLog.Info($"[managed] {RuntimeInformation.FrameworkDescription} on {RuntimeInformation.RuntimeIdentifier}");
            StartMods((string)AppContext.GetData("StarryLoader.DataDirectory")!);
            return 0;
        }
        catch (Exception e)
        {
            AndroidLog.Error($"[managed] start failed: {e}");
            return 1;
        }
    }

    private static void StartMods(string dataDirectory)
    {
        OpenLog(dataDirectory);
        StarryEnvironment.BaseDirectory = dataDirectory;
        Directory.CreateDirectory(StarryEnvironment.ModsDirectory);
        Directory.CreateDirectory(StarryEnvironment.UserLibsDirectory);
        Directory.CreateDirectory(StarryEnvironment.UserDataDirectory);

        var guard = new StartupGuard(Path.Combine(dataDirectory, "startup-crashes"));
        Menu.Guard = guard;
        MenuBridge.Connect();
        if (guard.Mode == StartMode.Off)
        {
            LeaveGameAlone("StarryLoader is off, because the game crashed without mods too.");
            return;
        }

        var gameAssemblies = Path.Combine(dataDirectory, "interop");
        if (!Directory.Exists(gameAssemblies))
        {
            guard.Finish();
            LeaveGameAlone("Mods are off. Open the StarryLoader app and update this copy.");
            return;
        }
        Interop.Start(gameAssemblies);
        ModAssemblies.AddFolder(StarryEnvironment.UserLibsDirectory);
        ModAssemblies.AddFolder(StarryEnvironment.ModsDirectory);
        StarryPreferences.Load(Path.Combine(StarryEnvironment.UserDataDirectory, "Preferences.json"));

        ModManager.Current = new ModManager();
        SafePatcher.ReportErrors();
        UnityEvents.Install();
        ModManager.Current.LoadAll(StarryEnvironment.ModsDirectory, CanRunMods(guard.Mode));
    }

    private static bool CanRunMods(StartMode mode)
    {
        if (!Leaderboards.Block())
        {
            Warn("Mods are off, because online scores could not be blocked.");
            return false;
        }
        var once = Path.Combine(StarryEnvironment.BaseDirectory, "without-mods-once");
        if (File.Exists(once))
        {
            File.Delete(once);
            Warn("Started without mods.");
            return false;
        }
        if (mode == StartMode.WithoutMods)
        {
            Warn("Mods are off, because the game crashed twice while starting.");
            return false;
        }
        return true;
    }

    private static void LeaveGameAlone(string reason)
    {
        Warn(reason);
        Menu.HasNoFrames = true;
    }

    private static void Warn(string message)
    {
        Menu.Notice = message;
        Menu.ModsAreBlocked = true;
        StarryLogger.Write(LogLevel.Warning, "StarryLoader", message);
    }

    private static void OpenLog(string directory)
    {
        var file = new LogFile(directory);
        StarryLogger.Output = (level, line) =>
        {
            Action<string> write = level switch
            {
                LogLevel.Info => AndroidLog.Info,
                LogLevel.Warning => AndroidLog.Warning,
                _ => AndroidLog.Error,
            };
            write(line);
            file.Write(level, line);
            LogHistory.Add(level, line);
        };
        StarryLogger.Write(LogLevel.Info, "StarryLoader", $"version {StarryEnvironment.LoaderVersion}");
    }
}
