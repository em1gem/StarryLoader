using System.Buffers.Binary;
using System.Text;

namespace StarryLoader.Internal.Bundles;

/// <summary>The file with a bundle's objects. It describes the layout of each type itself, so nothing here depends on
/// the Unity version that wrote it.</summary>
internal sealed class SerializedFile
{
    private const int SupportedFormat = 22;
    private const int MonoBehaviour = 114;
    private const int AlignAfter = 0x4000;

    private readonly ArraySegment<byte> _data;
    private readonly Dictionary<long, (int ClassId, TypeNode Type, int Offset)> _objects = new();

    public SerializedFile(ArraySegment<byte> data)
    {
        _data = data;
        var format = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(8));
        if (format != SupportedFormat)
        {
            throw new NotSupportedException($"The bundle has file format {format}. Build it with Unity 2020 or newer.");
        }

        var objectData = checked((int)BinaryPrimitives.ReadInt64BigEndian(data.AsSpan(32)));
        var position = 48;
        TextAt(ref position);
        position += 4;
        if (data[position++] == 0)
        {
            throw new NotSupportedException("The bundle was built without type information (DisableWriteTypeTree).");
        }

        var types = new (int ClassId, TypeNode Type)[Count(ref position)];
        for (var i = 0; i < types.Length; i++)
        {
            types[i] = ReadType(ref position);
        }

        for (var i = Count(ref position); i > 0; i--)
        {
            position = position + 3 & ~3;
            var id = Int64(position);
            var offset = checked((int)(objectData + Int64(position + 8)));
            var (classId, type) = types[Int32(position + 20)];
            _objects[id] = (classId, type, offset);
            position += 24;
        }
    }

    public IEnumerable<long> Ids(int classId) => _objects.Where(entry => entry.Value.ClassId == classId).Select(entry => entry.Key);

    /// <returns>Unity's number for the type, or 0 if there is no such object.</returns>
    public int ClassOf(long id) => _objects.TryGetValue(id, out var entry) ? entry.ClassId : 0;

    public Record Read(long id)
    {
        if (!_objects.TryGetValue(id, out var entry))
        {
            throw new InvalidDataException($"The bundle has no object {id}.");
        }

        var position = entry.Offset;
        return (Record)ReadValue(entry.Type, ref position, entry.Offset);
    }

    private (int ClassId, TypeNode Type) ReadType(ref int position)
    {
        var classId = Int32(position);
        // The id, two fields for scripts, and hashes. Scripts have one more hash.
        position += 7 + (classId == MonoBehaviour ? 32 : 16);
        int count = Int32(position), textSize = Int32(position + 4);
        position += 8;
        var text = position + count * 32;
        var parents = new List<TypeNode>();
        for (var i = 0; i < count; i++, position += 32)
        {
            var node = new TypeNode(Name(position + 4, text), Name(position + 8, text), Int32(position + 20));
            int level = _data[position + 2];
            parents.RemoveRange(level, parents.Count - level);
            if (level > 0)
            {
                parents[^1].Children.Add(node);
            }

            parents.Add(node);
        }

        position = text + textSize;
        var dependencies = Count(ref position);
        position += 4 * dependencies;
        return (classId, parents[0]);
    }

    private string Name(int position, int text)
    {
        var offset = Int32(position);
        if (offset < 0)
        {
            return CommonNames.At(offset & int.MaxValue);
        }

        offset += text;
        return TextAt(ref offset);
    }

    private object ReadValue(TypeNode node, ref int position, int start)
    {
        var align = (node.Flags & AlignAfter) != 0;
        var value = ReadUnaligned(node, ref position, start, ref align);
        if (align)
        {
            position = start + (position - start + 3 & ~3);
        }

        return value;
    }

    private object ReadUnaligned(TypeNode node, ref int position, int start, ref bool align)
    {
        switch (node.Type)
        {
            case "bool":
                return _data[position++] != 0;
            case "UInt8" or "char":
                return (long)_data[position++];
            case "SInt8":
                return (long)(sbyte)_data[position++];
            case "SInt16" or "short":
                return (long)BinaryPrimitives.ReadInt16LittleEndian(Take(ref position, 2));
            case "UInt16" or "unsigned short":
                return (long)BinaryPrimitives.ReadUInt16LittleEndian(Take(ref position, 2));
            case "SInt32" or "int" or "Type*":
                return (long)BinaryPrimitives.ReadInt32LittleEndian(Take(ref position, 4));
            case "UInt32" or "unsigned int":
                return (long)BinaryPrimitives.ReadUInt32LittleEndian(Take(ref position, 4));
            case "SInt64" or "UInt64" or "long long" or "unsigned long long" or "FileSize":
                return BinaryPrimitives.ReadInt64LittleEndian(Take(ref position, 8));
            case "float":
                return BinaryPrimitives.ReadSingleLittleEndian(Take(ref position, 4));
            case "double":
                return BinaryPrimitives.ReadDoubleLittleEndian(Take(ref position, 8));
            case "string":
                align = true;
                return Encoding.UTF8.GetString(Take(ref position, Count(ref position)));
            case "TypelessData":
                align = true;
                return Take(ref position, Count(ref position)).ToArray();
        }

        var array = node.Type == "Array" ? node : node.Children is [{ Type: "Array" } only] ? only : null;
        if (array != null)
        {
            align |= (array.Flags & AlignAfter) != 0;
            return ReadArray(array.Children[1], ref position, start);
        }

        var record = new Record();
        foreach (var child in node.Children)
        {
            record[child.Name] = ReadValue(child, ref position, start);
        }

        return record;
    }

    private object ReadArray(TypeNode item, ref int position, int start)
    {
        var count = Count(ref position);
        if (item.Type is "UInt8" or "char")
        {
            return Take(ref position, count).ToArray();
        }

        var items = new List<object>(count);
        for (var i = 0; i < count; i++)
        {
            items.Add(ReadValue(item, ref position, start));
        }

        return items;
    }

    private int Count(ref int position)
    {
        var count = Int32(position);
        position += 4;
        return count >= 0 && count <= _data.Count - position
            ? count
            : throw new InvalidDataException("A list is longer than the bundle.");
    }

    private ReadOnlySpan<byte> Take(ref int position, int length)
    {
        position += length;
        return _data.AsSpan(position - length, length);
    }

    private int Int32(int position) => BinaryPrimitives.ReadInt32LittleEndian(_data.AsSpan(position));

    private long Int64(int position) => BinaryPrimitives.ReadInt64LittleEndian(_data.AsSpan(position));

    private string TextAt(ref int position)
    {
        var length = _data.AsSpan(position).IndexOf((byte)0);
        var text = Encoding.UTF8.GetString(_data.AsSpan(position, length));
        position += length + 1;
        return text;
    }

    private sealed class TypeNode
    {
        public TypeNode(string type, string name, int flags)
        {
            Type = type;
            Name = name;
            Flags = flags;
        }

        public string Type { get; }

        public string Name { get; }

        public int Flags { get; }

        public List<TypeNode> Children { get; } = new();
    }
}
