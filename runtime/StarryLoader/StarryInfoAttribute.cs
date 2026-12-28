namespace StarryLoader;

/// <summary>Tells StarryLoader which class is the mod. Every mod needs one, above its namespace.</summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class StarryInfoAttribute : Attribute
{
    public StarryInfoAttribute(Type modType, string name, string version, string author)
    {
        ModType = modType;
        Name = name;
        Version = version;
        Author = author;
    }

    public Type ModType { get; }

    public string Name { get; }

    public string Version { get; }

    public string Author { get; }

    /// <summary>True if the mod should stay off after the player adds it, until they turn it on.</summary>
    public bool OffByDefault { get; set; }
}
