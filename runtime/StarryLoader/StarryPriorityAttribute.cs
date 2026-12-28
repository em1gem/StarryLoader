namespace StarryLoader;

/// <summary>Decides when the mod loads. Lower numbers come first; mods without this have 0.</summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class StarryPriorityAttribute : Attribute
{
    public StarryPriorityAttribute(int priority) => Priority = priority;

    public int Priority { get; }
}
