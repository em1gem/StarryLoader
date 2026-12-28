using System.Reflection;
using System.Runtime.Loader;

namespace StarryLoader.Internal;

/// <summary>Finds the assemblies in the player's folders when a mod asks for them.</summary>
internal static class ModAssemblies
{
    public static void AddFolder(string directory)
    {
        var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Directory.GetFiles(directory, "*.dll"))
        {
            try
            {
                paths.TryAdd(AssemblyName.GetAssemblyName(path).Name!, path);
            }
            catch (BadImageFormatException)
            {
                StarryLogger.Write(LogLevel.Warning, "StarryLoader", $"{Path.GetFileName(path)} isn't a .NET library.");
            }
        }
        // Loaded from a copy in memory, so the file can be replaced while the game runs.
        AssemblyLoadContext.Default.Resolving += (context, name) =>
            paths.TryGetValue(name.Name!, out var path) ? context.LoadFromStream(new MemoryStream(File.ReadAllBytes(path))) : null;
    }
}
