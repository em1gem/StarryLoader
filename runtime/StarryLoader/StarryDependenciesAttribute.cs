namespace StarryLoader;

/// <summary>
/// The mods, or libraries in <c>UserLibs</c>, that this mod can't run without. They load first. If one is missing, this mod
/// isn't loaded and the player is told why.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class StarryDependenciesAttribute : Attribute
{
    /// <param name="assemblyNames">Their assembly names, which are usually their file names without <c>.dll</c>.</param>
    public StarryDependenciesAttribute(params string[] assemblyNames) => AssemblyNames = assemblyNames;

    public string[] AssemblyNames { get; }
}
