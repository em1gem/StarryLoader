using System.Buffers.Binary;
using System.Text;

namespace StarryLoader.Tests;

/// <summary>Makes small AssetBundles for the tests.</summary>
internal static class BundleWriter
{
    public const int AlignAfter = 0x4000;

    /// <summary>One field with its type. <see cref="Children"/> are the parts, or the items of an array.</summary>
    public sealed record Field(string Type, string Name, object? Value = null, params Field[] Children)
    {
        public Field? Item { get; init; }

        public int Flags { get; init; }
    }

    public static Field Int(string name, int value) => new("int", name, value);

    public static Field Float(string name, float value) => new("float", name, value);

    public static Field Text(string name, string value) => new("string", name, value);

    public static Field Struct(string type, string name, params Field[] parts) => new(type, name, null, parts);

    /// <param name="item">What an item looks like, since an empty array has a type too.</param>
    public static Field Array(string name, Field item, params Field[] items) => new("vector", name, null, items) { Item = item };

    public static Field Bytes(string name, byte[] value) =>
        new("vector", name, value) { Item = new Field("UInt8", "data"), Flags = AlignAfter };

    public static Field Pointer(string name, long id) =>
        Struct("PPtr<Object>", name, Int("m_FileID", 0), new Field("SInt64", "m_PathID", id));

    public static Field Vector(string type, string name, string parts, params float[] values) =>
        Struct(type, name, parts.Select((part, i) => Float(part.ToString(), values[i])).ToArray());

    public static Field Stream(string path = "", int offset = 0, int size = 0) =>
        Struct("StreamingInfo", "m_StreamData", new Field("UInt64", "offset", (long)offset), new Field("unsigned int", "size", size), Text("path", path));

    /// <summary>A bundle whose objects have the ids 1, 2, 3 and so on.</summary>
    public static byte[] Bundle(byte[] resources, int compression, params (int ClassId, Field[] Fields)[] objects)
    {
        var main = SerializedFile(objects);
        var data = main.Concat(resources).ToArray();
        var packed = compression == 0 ? data : Lz4WithoutMatches(data);

        var info = new Writer();
        info.Bytes(new byte[16]);
        info.Big(1);
        info.Big(data.Length);
        info.Big(packed.Length);
        info.Bytes(new byte[] { 0, (byte)compression });
        info.Big(2);
        foreach (var (name, offset, size) in new[] { ("CAB-test", 0, main.Length), ("CAB-test.resS", main.Length, resources.Length) })
        {
            info.Big((long)offset);
            info.Big((long)size);
            info.Big(4);
            info.Text(name);
        }

        var file = new Writer();
        file.Text("UnityFS");
        file.Big(8);
        file.Text("5.x.x");
        file.Text("2022.3.60f1");
        file.Big(0L);
        file.Big(info.Length);
        file.Big(info.Length);
        file.Big(0);
        file.Align(16);
        file.Bytes(info.ToArray());
        file.Bytes(packed);
        return file.ToArray();
    }

    private static byte[] Lz4WithoutMatches(byte[] data)
    {
        var output = new Writer();
        output.Bytes(new byte[] { 0xf0 });
        var rest = data.Length - 15;
        for (; rest >= 255; rest -= 255)
        {
            output.Bytes(new byte[] { 255 });
        }

        output.Bytes(new[] { (byte)rest });
        output.Bytes(data);
        return output.ToArray();
    }

    private static byte[] SerializedFile((int ClassId, Field[] Fields)[] objects)
    {
        var data = new Writer();
        var types = new Writer();
        var table = new Writer();
        types.Little(objects.Length);
        for (var i = 0; i < objects.Length; i++)
        {
            var root = new Field("Base", "Base", null, objects[i].Fields);
            WriteType(types, objects[i].ClassId, root);
            data.Align(8);
            var start = data.Length;
            WriteValue(data, root);
            table.Little((long)i + 1);
            table.Little((long)start);
            table.Little(data.Length - start);
            table.Little(i);
        }

        var head = new Writer();
        head.Text("2022.3.60f1");
        head.Little(5);
        head.Bytes(new byte[] { 1 });
        head.Bytes(types.ToArray());
        head.Little(objects.Length);
        head.Align(4);
        head.Bytes(table.ToArray());

        var file = new Writer();
        file.Bytes(new byte[8]);
        file.Big(22);
        file.Bytes(new byte[20]);
        file.Big((long)(48 + head.Length + 15 & ~15));
        file.Bytes(new byte[8]);
        file.Bytes(head.ToArray());
        file.Align(16);
        file.Bytes(data.ToArray());
        return file.ToArray();
    }

    private static void WriteType(Writer output, int classId, Field root)
    {
        output.Little(classId);
        output.Bytes(new byte[3 + 16]);
        var nodes = new List<(int Level, string Type, string Name, int Flags)>();
        Collect(root, 0, nodes);
        var text = new Writer();
        var table = new Writer();
        foreach (var (level, type, name, flags) in nodes)
        {
            table.Bytes(new byte[] { 1, 0, (byte)level, 0 });
            table.Little(Name(text, type));
            table.Little(Name(text, name));
            table.Little(-1);
            table.Little(0);
            table.Little(flags);
            table.Little(0L);
        }

        output.Little(nodes.Count);
        output.Little(text.Length);
        output.Bytes(table.ToArray());
        output.Bytes(text.ToArray());
        output.Little(0);
    }

    private static int Name(Writer text, string name)
    {
        var common = Internal.Bundles.CommonNames.OffsetOf(name);
        if (common >= 0)
        {
            return common | int.MinValue;
        }

        var offset = text.Length;
        text.Text(name);
        return offset;
    }

    private static void Collect(Field field, int level, List<(int, string, string, int)> nodes)
    {
        nodes.Add((level, field.Type, field.Name, field.Flags));
        if (field.Item != null)
        {
            nodes.Add((level + 1, "Array", "Array", 0));
            nodes.Add((level + 2, "int", "size", 0));
            Collect(field.Item with { Name = "data" }, level + 2, nodes);
        }
        else
        {
            foreach (var child in field.Children)
            {
                Collect(child, level + 1, nodes);
            }
        }
    }

    private static void WriteValue(Writer output, Field field)
    {
        switch (field.Value)
        {
            case bool flag:
                output.Bytes(new[] { (byte)(flag ? 1 : 0) });
                break;
            case byte number:
                output.Bytes(new[] { number });
                break;
            case int number:
                output.Little(number);
                break;
            case long number:
                output.Little(number);
                break;
            case float number:
                output.Little(BitConverter.SingleToInt32Bits(number));
                break;
            case string text:
                output.Little(Encoding.UTF8.GetByteCount(text));
                output.Bytes(Encoding.UTF8.GetBytes(text));
                output.Align(4);
                break;
            case byte[] bytes:
                output.Little(bytes.Length);
                output.Bytes(bytes);
                break;
            default:
                if (field.Item != null)
                {
                    output.Little(field.Children.Length);
                }

                foreach (var child in field.Children)
                {
                    WriteValue(output, child);
                }

                break;
        }

        if ((field.Flags & AlignAfter) != 0 || field.Type == "TypelessData")
        {
            output.Align(4);
        }
    }

    private sealed class Writer
    {
        private readonly List<byte> _bytes = new();

        public int Length => _bytes.Count;

        public byte[] ToArray() => _bytes.ToArray();

        public void Bytes(byte[] bytes) => _bytes.AddRange(bytes);

        public void Text(string text) => Bytes(Encoding.UTF8.GetBytes(text + '\0'));

        public void Little(int value) => Bytes(BitConverter.GetBytes(value));

        public void Little(long value) => Bytes(BitConverter.GetBytes(value));

        public void Big(int value) => Bytes(BitConverter.GetBytes(value).Reverse().ToArray());

        public void Big(long value) => Bytes(BitConverter.GetBytes(value).Reverse().ToArray());

        public void Align(int size) => Bytes(new byte[(size - Length % size) % size]);
    }
}
