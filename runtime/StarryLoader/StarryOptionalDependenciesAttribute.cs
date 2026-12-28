namespace StarryLoader;

/// <summary>The mods that have to load before this one, if the player has them.</summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class StarryOptionalDependenciesAttribute : Attribute
{
    /// <param name="assemblyNames">Their assembly names, which are usually their file names without <c>.dll</c>.</param>
    public StarryOptionalDependenciesAttribute(params string[] assemblyNames) => AssemblyNames = assemblyNames;

    public string[] AssemblyNames { get; }
}
