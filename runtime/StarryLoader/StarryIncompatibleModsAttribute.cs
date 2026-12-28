namespace StarryLoader;

/// <summary>The mods that can't run together with this one. Whichever loads second is refused.</summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class StarryIncompatibleModsAttribute : Attribute
{
    /// <param name="assemblyNames">Their assembly names, which are usually their file names without <c>.dll</c>.</param>
    public StarryIncompatibleModsAttribute(params string[] assemblyNames) => AssemblyNames = assemblyNames;

    public string[] AssemblyNames { get; }
}
