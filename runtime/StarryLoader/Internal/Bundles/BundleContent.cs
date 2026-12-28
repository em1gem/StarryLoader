using System.Collections.Concurrent;
using System.Reflection;

namespace StarryLoader.Internal.Bundles;

/// <summary>Everything in a bundle that can be prepared without the engine.</summary>
internal sealed class BundleContent
{
    public const int GameObject = 1, Material = 21, Texture = 28, Mesh = 43, Shader = 48;
    private const int AssetBundle = 142;

    private readonly SerializedFile _file;
    private readonly ConcurrentDictionary<long, object> _prepared = new();
    private readonly ConcurrentDictionary<long, string> _problems = new();
    private readonly List<(string Path, long Id)> _paths;

    public BundleContent(byte[] data)
    {
        try
        {
            var archive = new BundleArchive(data);
            _file = new SerializedFile(archive.Main);
            _paths = _file.Ids(AssetBundle).SelectMany(id => _file.Read(id).Children("m_Container"))
                .Select(entry => (entry.Text("first"), entry.Child("second").Pointer("asset"))).ToList();
            Parallel.ForEach(_file.Ids(Mesh), id => Prepare(id, record => new MeshData(record, archive)));
            Parallel.ForEach(_file.Ids(Texture), id => Prepare(id, record => new TextureData(record, archive)));
        }
        catch (Exception exception) when (exception is not (NotSupportedException or InvalidDataException))
        {
            throw new InvalidDataException("The bundle is damaged.", exception);
        }
    }

    /// <param name="typeName">A type of the engine.</param>
    public static int ClassOf(string typeName) => typeName switch
    {
        "GameObject" => GameObject,
        "Material" => Material,
        "Texture2D" or "Texture" => Texture,
        "Mesh" => Mesh,
        _ => throw new NotSupportedException($"StarryLoader can't load {typeName} from bundles, only GameObject, Mesh, Texture2D and Material."),
    };

    public static byte[] ReadResource(Assembly assembly, string name)
    {
        var names = assembly.GetManifestResourceNames();
        var match = names.FirstOrDefault(candidate => candidate == name)
            ?? names.FirstOrDefault(candidate => candidate.EndsWith("." + name, StringComparison.Ordinal))
            ?? throw new KeyNotFoundException($"The mod has no embedded resource {name}. It has: {string.Join(", ", names)}");
        using var stream = assembly.GetManifestResourceStream(match)!;
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    public int ClassOf(long id) => _file.ClassOf(id);

    public Record Read(long id) => _file.Read(id);

    /// <returns>The mesh or texture, or null with the reason why it can't be used.</returns>
    public T? Prepared<T>(long id, out string? problem) where T : class
    {
        _problems.TryGetValue(id, out problem);
        return _prepared.TryGetValue(id, out var data) ? (T)data : null;
    }

    public long Find(string name, int classId)
    {
        bool Matches(string candidate) => string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase);

        var files = _paths.Where(entry => _file.ClassOf(entry.Id) == classId).ToList();
        foreach (var (path, id) in files)
        {
            if (Matches(path) || Matches(Path.GetFileName(path)) || Matches(Path.GetFileNameWithoutExtension(path)))
            {
                return id;
            }
        }

        var parts = _file.Ids(classId).Select(id => (Name: _file.Read(id).Text("m_Name"), Id: id)).ToList();
        var part = parts.FirstOrDefault(entry => Matches(entry.Name));
        if (part.Id != 0)
        {
            return part.Id;
        }

        // Prefabs contain far too many objects to list them all.
        var known = files.Count > 0 ? files.Select(entry => entry.Path) : parts.Select(entry => entry.Name).Distinct().Take(20);
        throw new KeyNotFoundException($"The bundle has no \"{name}\" of this type. It has: {string.Join(", ", known)}");
    }

    private void Prepare(long id, Func<Record, object> read)
    {
        try
        {
            _prepared[id] = read(_file.Read(id));
        }
        catch (NotSupportedException exception)
        {
            // One texture that phones can't show is no reason to do without the rest.
            _problems[id] = exception.Message;
        }
    }
}
