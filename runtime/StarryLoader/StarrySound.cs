using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using StarryLoader.Internal;
using StarryLoader.Internal.Bundles;

namespace StarryLoader;

/// <summary>
/// A short sound that a mod brings along. The mobile game can't make AudioClips, so Android plays it: the same everywhere
/// in the level, and without the game's own volume settings. Everything here belongs on Unity's main thread.
/// </summary>
public sealed class StarrySound
{
    private static int _lastId;

    private readonly int _id;

    private StarrySound(int id) => _id = id;

    /// <summary>Loads a WAV, OGG or MP3 file of up to about five seconds. It can be played a moment later.</summary>
    public static StarrySound Load(byte[] data)
    {
        var id = Interlocked.Increment(ref _lastId);
        // Android wants a file, and deletes it once it has read it.
        var file = Path.Combine(StarryEnvironment.BaseDirectory, $"sound-{id}.tmp");
        File.WriteAllBytes(file, data);
        Send(new JsonObject { ["id"] = id, ["file"] = file });
        return new StarrySound(id);
    }

    /// <summary>Loads a sound that is embedded in the mod's DLL as a resource.</summary>
    /// <param name="name">The file's name, such as <c>shot.wav</c>.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static StarrySound LoadResource(string name) => Load(BundleContent.ReadResource(Assembly.GetCallingAssembly(), name));

    /// <param name="volume">From 0 to 1.</param>
    /// <param name="pitch">From 0.5 to 2. Higher is also faster.</param>
    public void Play(float volume = 1, float pitch = 1) =>
        Send(new JsonObject { ["id"] = _id, ["volume"] = Math.Clamp(volume, 0, 1), ["pitch"] = Math.Clamp(pitch, 0.5f, 2) });

    private static void Send(JsonObject message) => Menu.Show(new JsonObject { ["sound"] = message }.ToJsonString());
}
