namespace StarryLoader;

/// <summary>The oldest StarryLoader that the mod works with, such as <c>"0.2.0"</c>.</summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class StarryLoaderVersionAttribute : Attribute
{
    public StarryLoaderVersionAttribute(string minimum) => Minimum = minimum;

    public string Minimum { get; }
}
