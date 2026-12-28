namespace StarryLoader;

/// <summary>The only game versions that the mod works with, such as <c>"2.713"</c>. Without this, it loads with any.</summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class StarryGameVersionAttribute : Attribute
{
    public StarryGameVersionAttribute(params string[] versions) => Versions = versions;

    public string[] Versions { get; }
}
