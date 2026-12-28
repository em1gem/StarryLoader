namespace StarryLoader;

/// <summary>
/// Makes a class known to the game before <see cref="StarryMod.OnInitializeMod"/>, so it can be added to game objects.
/// The class needs a constructor that takes an <see cref="IntPtr"/> and passes it to its base class.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegisterTypeInIl2CppAttribute : Attribute
{
}
