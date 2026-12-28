using System.Buffers.Binary;
using System.Text;

namespace StarryLoader.Internal.Bundles;

/// <summary>The outer layer of an AssetBundle: a compressed archive with a few files in it.</summary>
internal sealed class BundleArchive
{
    private const int BlockInfoAtEnd = 0x80;
    private const int PaddingAfterBlockInfo = 0x200;
    private const long MaxSize = 512L << 20;

    private readonly byte[] _source;
    private readonly Dictionary<string, ArraySegment<byte>> _files = new();

    public BundleArchive(byte[] source)
    {
        _source = source;
        var header = new Cursor(source);
        if (source.Length < 8 || header.Text() != "UnityFS")
        {
            throw new InvalidDataException("This isn't an AssetBundle.");
        }

        var version = header.Int32();
        header.Text();
        header.Text();
        header.Int64();
        int packedSize = header.Int32(), size = header.Int32(), flags = header.Int32();
        if (version >= 7)
        {
            header.Align();
        }

        var infoAtEnd = (flags & BlockInfoAtEnd) != 0;
        var info = new Cursor(Decompress(infoAtEnd ? source.Length - packedSize : header.Position, packedSize, size, flags));
        header.Position += infoAtEnd ? 0 : packedSize;
        if ((flags & PaddingAfterBlockInfo) != 0)
        {
            header.Align();
        }

        Read(info, header.Position);
    }

    /// <summary>The file with the objects. The others only hold large data that it points to.</summary>
    public ArraySegment<byte> Main => _files.First(file => !file.Key.EndsWith(".resS") && !file.Key.EndsWith(".resource")).Value;

    /// <summary>Finds large data by the path that objects give for it: <c>archive:/(folder)/(file)</c>.</summary>
    public ArraySegment<byte> Slice(string path, long offset, long size) =>
        _files.TryGetValue(path[(path.LastIndexOf('/') + 1)..], out var file)
            ? file.Slice(checked((int)offset), checked((int)size))
            : throw new InvalidDataException($"The bundle has no file {path}.");

    private void Read(Cursor info, int position)
    {
        info.Position = 16;
        var blocks = new (int Size, int PackedSize, int Flags)[info.Count(10)];
        for (var i = 0; i < blocks.Length; i++)
        {
            blocks[i] = (info.Int32(), info.Int32(), info.Int16());
        }

        if (blocks.Any(block => block.Size < 0) || blocks.Sum(block => (long)block.Size) > MaxSize)
        {
            throw new InvalidDataException("The bundle is too large.");
        }

        var data = new byte[blocks.Sum(block => block.Size)];
        var written = 0;
        foreach (var block in blocks)
        {
            Decompress(position, block.PackedSize, block.Size, block.Flags).CopyTo(data, written);
            position += block.PackedSize;
            written += block.Size;
        }

        for (var i = info.Int32(); i > 0; i--)
        {
            int offset = checked((int)info.Int64()), size = checked((int)info.Int64());
            info.Int32();
            _files[info.Text()] = new ArraySegment<byte>(data, offset, size);
        }
    }

    private byte[] Decompress(int offset, int packedSize, int size, int flags)
    {
        if (size is < 0 or > (int)MaxSize)
        {
            throw new InvalidDataException("The bundle is too large.");
        }

        return (flags & 0x3f) switch
        {
            0 => _source.AsSpan(offset, size).ToArray(),
            1 => Lzma.Decompress(_source, offset, size),
            2 or 3 => Lz4(_source.AsSpan(offset, packedSize), size),
            var other => throw new NotSupportedException($"Compression type {other} isn't supported."),
        };
    }

    private static byte[] Lz4(ReadOnlySpan<byte> input, int size)
    {
        var output = new byte[size];
        int read = 0, written = 0;
        while (read < input.Length)
        {
            var token = input[read++];
            var literals = LongLength(input, ref read, token >> 4);
            input.Slice(read, literals).CopyTo(output.AsSpan(written));
            read += literals;
            written += literals;
            // The last part has no match.
            if (read >= input.Length)
            {
                break;
            }

            var distance = BinaryPrimitives.ReadUInt16LittleEndian(input[read..]);
            read += 2;
            for (var end = written + LongLength(input, ref read, token & 15) + 4; written < end; written++)
            {
                output[written] = output[written - distance];
            }
        }

        return output;
    }

    private static int LongLength(ReadOnlySpan<byte> input, ref int read, int length)
    {
        if (length == 15)
        {
            byte more;
            do
            {
                more = input[read++];
                length += more;
            }
            while (more == 255);
        }

        return length;
    }

    /// <summary>Reads the archive's own fields, which are big-endian.</summary>
    private sealed class Cursor
    {
        private readonly byte[] _data;

        public Cursor(byte[] data) => _data = data;

        public int Position { get; set; }

        public int Int16() => BinaryPrimitives.ReadInt16BigEndian(Take(2));

        public int Int32() => BinaryPrimitives.ReadInt32BigEndian(Take(4));

        public long Int64() => BinaryPrimitives.ReadInt64BigEndian(Take(8));

        public int Count(int itemSize)
        {
            var count = Int32();
            return count >= 0 && count <= (_data.Length - Position) / itemSize
                ? count
                : throw new InvalidDataException("A list is longer than the bundle.");
        }

        public string Text()
        {
            var length = _data.AsSpan(Position).IndexOf((byte)0);
            var text = Encoding.UTF8.GetString(Take(length));
            Position++;
            return text;
        }

        public void Align() => Position = Position + 15 & ~15;

        private ReadOnlySpan<byte> Take(int length)
        {
            Position += length;
            return _data.AsSpan(Position - length, length);
        }
    }
}
