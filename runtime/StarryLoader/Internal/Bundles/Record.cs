namespace StarryLoader.Internal.Bundles;

/// <summary>An object from a bundle, or a part of one, by the names Unity gives its fields.</summary>
internal sealed class Record
{
    private readonly Dictionary<string, object> _fields = new();

    public object this[string name]
    {
        get => _fields.TryGetValue(name, out var value) ? value : throw new InvalidDataException($"The bundle has no field {name}.");
        set => _fields[name] = value;
    }

    public bool Has(string name) => _fields.ContainsKey(name);

    public long Long(string name) => this[name] is bool flag ? flag ? 1 : 0 : (long)this[name];

    public int Int(string name) => (int)Long(name);

    public float Float(string name) => (float)this[name];

    public string Text(string name) => (string)this[name];

    public byte[] Bytes(string name) => (byte[])this[name];

    public Record Child(string name) => (Record)this[name];

    public IEnumerable<Record> Children(string name) => ((List<object>)this[name]).Cast<Record>();

    /// <summary>The id of the object that a field points to. 0 for nothing, or for something outside of the bundle.</summary>
    public long Pointer(string name) => Child(name).Target;

    public long Target => Long("m_FileID") == 0 ? Long("m_PathID") : 0;

    /// <summary>Vectors, rotations and colours.</summary>
    public float[] Floats(string name, params string[] parts) => parts.Select(Child(name).Float).ToArray();
}
