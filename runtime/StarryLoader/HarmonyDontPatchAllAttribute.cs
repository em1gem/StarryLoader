namespace StarryLoader;

/// <summary>
/// Leaves the mod's <c>[HarmonyPatch]</c> classes alone, for mods that apply them with
/// <see cref="StarryMod.HarmonyInstance"/> when they need them.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class HarmonyDontPatchAllAttribute : Attribute
{
}
