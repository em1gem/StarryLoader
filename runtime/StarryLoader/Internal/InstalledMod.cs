namespace StarryLoader.Internal;

/// <summary>A file in the Mods folder, whether or not it was loaded.</summary>
internal sealed class InstalledMod
{
    public InstalledMod(string id, string name, string version = "", string author = "")
    {
        Id = id;
        Name = name;
        Version = version;
        Author = author;
    }

    /// <summary>The assembly's name, which stays the same when the file is renamed.</summary>
    public string Id { get; }

    public string Name { get; }

    public string Version { get; }

    public string Author { get; }

    /// <summary>What the player chose. It can differ from what is running until the game restarts.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Why the mod could not be loaded.</summary>
    public string? Problem { get; init; }

    public LoadedMod? Loaded { get; init; }
}
