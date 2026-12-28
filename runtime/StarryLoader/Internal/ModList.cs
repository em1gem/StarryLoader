namespace StarryLoader.Internal;

/// <summary>
/// A file with one mod per line, by assembly name. The StarryLoader app uses the same files, so this never keeps a copy.
/// </summary>
internal sealed class ModList
{
    private static readonly object Lock = new();
    private readonly string _path;

    private ModList(string name) => _path = Path.Combine(StarryEnvironment.BaseDirectory, name);

    /// <summary>The mods that the player turned off.</summary>
    public static ModList Disabled => new("disabled-mods");

    /// <summary>The mods that errors stopped since the game last loaded them.</summary>
    public static ModList Failed => new("failed-mods");

    public bool Contains(string id) => Read().Contains(id);

    public void Set(string id, bool listed)
    {
        lock (Lock)
        {
            var ids = Read();
            if (listed ? ids.Add(id) : ids.Remove(id))
            {
                File.WriteAllLines(_path, ids);
            }
        }
    }

    public void Clear() => File.Delete(_path);

    private HashSet<string> Read() => File.Exists(_path) ? new HashSet<string>(File.ReadAllLines(_path)) : new HashSet<string>();
}
