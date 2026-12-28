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

        var gameAssemblies = Path.Combine(dataDirectory, "interop");
        if (!Directory.Exists(gameAssemblies))
        {
            StarryLogger.Write(LogLevel.Error, "StarryLoader", $"no game assemblies in {gameAssemblies}, starting without mods");
            return;
        }
        Interop.Start(gameAssemblies);
        ModAssemblies.AddFolder(StarryEnvironment.UserLibsDirectory);
        ModAssemblies.AddFolder(StarryEnvironment.ModsDirectory);
        StarryPreferences.Load(Path.Combine(StarryEnvironment.UserDataDirectory, "Preferences.json"));

        ModManager.Current = new ModManager();
        SafePatcher.ReportErrors();
        UnityEvents.Install();
        ModManager.Current.LoadAll(StarryEnvironment.ModsDirectory);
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
        };
        StarryLogger.Write(LogLevel.Info, "StarryLoader", $"version {StarryEnvironment.LoaderVersion}");
    }
}
