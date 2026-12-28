using System.Globalization;

namespace StarryLoader.Internal;

internal enum StartMode
{
    Normal,

    /// <summary>The game crashed twice in a row while starting, so mods stay off until the player turns them on again.</summary>
    WithoutMods,

    /// <summary>It kept crashing without mods, so StarryLoader leaves the game alone.</summary>
    Off,
}

/// <summary>Counts starts that never finished. A crash ends the process, so the count is written before anything can fail.</summary>
internal sealed class StartupGuard
{
    private const int CrashesUntilNoMods = 2;
    private const int CrashesUntilOff = 4;

    private readonly string _path;
    private bool _finished;

    public StartupGuard(string path)
    {
        _path = path;
        var crashes = File.Exists(path) && int.TryParse(File.ReadAllText(path), out var count) ? count : 0;
        Mode = crashes switch
        {
            >= CrashesUntilOff => StartMode.Off,
            >= CrashesUntilNoMods => StartMode.WithoutMods,
            _ => StartMode.Normal,
        };
        Write(crashes + 1);
    }

    public StartMode Mode { get; }

    public void Finish()
    {
        if (_finished)
        {
            return;
        }
        _finished = true;
        Write(Mode == StartMode.Normal ? 0 : CrashesUntilNoMods);
    }

    /// <summary>Lets mods start again the next time the game opens.</summary>
    public void Reset()
    {
        _finished = true;
        Write(0);
    }

    private void Write(int crashes) => File.WriteAllText(_path, crashes.ToString(CultureInfo.InvariantCulture));
}
