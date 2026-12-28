using Mono.Cecil;

namespace StarryLoader.Internal;

/// <summary>What a mod says about itself, read from its file, because loading it would let it run code.</summary>
internal sealed class ModHeader
{
    /// <summary>The assembly's name, which stays the same when the file is renamed.</summary>
    public string Id { get; init; } = "";

    public string Name { get; init; } = "";

    public string Version { get; init; } = "";

    public string Author { get; init; } = "";

    public int Priority { get; init; }

    public IReadOnlyList<string> Dependencies { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> OptionalDependencies { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> IncompatibleMods { get; init; } = Array.Empty<string>();

    /// <summary>Empty if the mod works with every version.</summary>
    public IReadOnlyList<string> GameVersions { get; init; } = Array.Empty<string>();

    public string? MinimumLoader { get; init; }

    public static ModHeader Read(string path)
    {
        using var assembly = AssemblyDefinition.ReadAssembly(path);
        var id = assembly.Name.Name;
        var info = Arguments<StarryInfoAttribute>(assembly);
        return new ModHeader
        {
            Id = id,
            Name = info == null ? id : (string)info[1].Value,
            Version = info == null ? "" : (string)info[2].Value,
            Author = info == null ? "" : (string)info[3].Value,
            Priority = Arguments<StarryPriorityAttribute>(assembly) is { } priority ? (int)priority[0].Value : 0,
            Dependencies = Texts<StarryDependenciesAttribute>(assembly),
            OptionalDependencies = Texts<StarryOptionalDependenciesAttribute>(assembly),
            IncompatibleMods = Texts<StarryIncompatibleModsAttribute>(assembly),
            GameVersions = Texts<StarryGameVersionAttribute>(assembly),
            MinimumLoader = Arguments<StarryLoaderVersionAttribute>(assembly)?[0].Value as string,
        };
    }

    private static IList<CustomAttributeArgument>? Arguments<T>(AssemblyDefinition assembly) where T : Attribute =>
        assembly.CustomAttributes.FirstOrDefault(a => a.AttributeType.FullName == typeof(T).FullName)?.ConstructorArguments;

    private static string[] Texts<T>(AssemblyDefinition assembly) where T : Attribute =>
        Arguments<T>(assembly)?[0].Value is CustomAttributeArgument[] values
            ? Array.ConvertAll(values, value => (string)value.Value)
            : Array.Empty<string>();
}
