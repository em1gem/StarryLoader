using System.Reflection;
using System.Runtime.CompilerServices;
using StarryLoader.Internal.Bundles;
using Object = UnityEngine.Object;

namespace StarryLoader;

/// <summary>
/// An AssetBundle. The mobile game has no code of its own left to open them, so StarryLoader reads the file and rebuilds the
/// objects: models, textures, materials and prefabs made of those. Shaders come from the game. Everything else is left out
/// with a warning in the log.
/// </summary>
public sealed class StarryBundle
{
    private readonly BundleContent _content;
    private readonly BundleBuilder _builder;

    private StarryBundle(byte[] data, StarryLogger.Instance logger)
    {
        _content = new BundleContent(data);
        _builder = new BundleBuilder(_content, logger);
    }

    /// <summary>Reads a bundle. This is the slow part, and it can run on any thread: <c>Task.Run(() => StarryBundle.Load(data))</c>.</summary>
    /// <exception cref="InvalidDataException">The bundle is damaged.</exception>
    /// <exception cref="NotSupportedException">The bundle is too old, or was built without type information.</exception>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static StarryBundle Load(byte[] data) =>
        new(data, StarryLogger.For(Assembly.GetCallingAssembly()));

    /// <summary>Reads a bundle that is an embedded resource of the mod.</summary>
    /// <param name="name">The file name. The folder and project name in front of it can be left out.</param>
    /// <inheritdoc cref="Load(byte[])"/>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static StarryBundle LoadResource(string name)
    {
        var assembly = Assembly.GetCallingAssembly();
        return new StarryBundle(BundleContent.ReadResource(assembly, name), StarryLogger.For(assembly));
    }

    /// <summary>Finds a <c>GameObject</c>, <c>Mesh</c>, <c>Texture2D</c> or <c>Material</c>. Call this on Unity's main thread.
    /// Asking again returns the same object. As with any prefab, use <c>Object.Instantiate</c> on a <c>GameObject</c>.</summary>
    /// <param name="name">As in Unity: the file's name or path, in any case. Parts that have no file of their own can be
    /// found by their name.</param>
    /// <exception cref="KeyNotFoundException">There is no such asset. The message lists the ones that exist.</exception>
    /// <exception cref="NotSupportedException">StarryLoader can't load this type of asset, or this one's format.</exception>
    public T Load<T>(string name) where T : Object
    {
        var classId = BundleContent.ClassOf(typeof(T).Name);
        return (T)_builder.Get(_content.Find(name, classId), classId);
    }
}
