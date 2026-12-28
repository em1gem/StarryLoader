using System.Buffers.Binary;

namespace StarryLoader.Internal.Bundles;

/// <summary>A model, laid out the way Unity's own arrays are.</summary>
internal sealed class MeshData
{
    private const int Position = 0, Normal = 1, Tangent = 2, Color = 3, FirstUv = 4, BoneWeight = 12, BoneIndex = 13;
    private static readonly int[] FormatSizes = { 4, 2, 1, 1, 2, 2, 1, 1, 2, 2, 4, 4 };

    private readonly Channel[] _channels;
    private readonly ArraySegment<byte> _vertices;

    public MeshData(Record mesh, BundleArchive archive)
    {
        Name = mesh.Text("m_Name");
        if (mesh.Int("m_MeshCompression") != 0)
        {
            throw new NotSupportedException("Mesh Compression isn't supported. Turn it off in the model's import settings.");
        }

        var vertexData = mesh.Child("m_VertexData");
        VertexCount = vertexData.Int("m_VertexCount");
        _vertices = vertexData.Bytes("m_DataSize");
        var stream = mesh.Child("m_StreamData");
        if (stream.Text("path") != "")
        {
            _vertices = archive.Slice(stream.Text("path"), stream.Long("offset"), stream.Long("size"));
        }

        _channels = Channels(vertexData);
        Positions = Floats(Position, 3);
        Normals = Floats(Normal, 3);
        Tangents = Floats(Tangent, 4);
        Colors = Floats(Color, 4);
        Uvs = Enumerable.Range(FirstUv, 4).Select(channel => Floats(channel, 2)).ToArray();
        BindPoses = mesh.Children("m_BindPose").SelectMany(Matrix).ToArray();
        (BoneWeights, BoneIndices) = Bones(BindPoses.Length / 16);
        SubMeshes = ReadSubMeshes(mesh);
        _vertices = default;
    }

    public string Name { get; }

    public int VertexCount { get; }

    public float[] Positions { get; }

    /// <summary>Empty if the model has none. The same goes for the ones below.</summary>
    public float[] Normals { get; }

    public float[] Tangents { get; }

    public float[] Colors { get; }

    public float[][] Uvs { get; }

    /// <summary>Four for each vertex.</summary>
    public float[] BoneWeights { get; }

    /// <inheritdoc cref="BoneWeights"/>
    public int[] BoneIndices { get; }

    /// <summary>Sixteen numbers for each bone, column by column.</summary>
    public float[] BindPoses { get; }

    public (int[] Indices, int Topology)[] SubMeshes { get; }

    private static IEnumerable<float> Matrix(Record matrix) =>
        from column in Enumerable.Range(0, 4)
        from row in Enumerable.Range(0, 4)
        select matrix.Float($"e{row}{column}");

    private Channel[] Channels(Record vertexData)
    {
        var channels = vertexData.Children("m_Channels").Select(channel => new Channel
        {
            Stream = channel.Int("stream"),
            Offset = channel.Int("offset"),
            Format = channel.Int("format"),
            Size = channel.Int("dimension") & 15,
        }).ToArray();
        var start = 0;
        foreach (var stream in channels.Where(channel => channel.Size > 0).GroupBy(channel => channel.Stream).OrderBy(stream => stream.Key))
        {
            var stride = stream.Sum(channel => channel.Size * FormatSizes[channel.Format]);
            foreach (var channel in stream)
            {
                channel.Offset += start;
                channel.Stride = stride;
            }

            start = start + stride * VertexCount + 15 & ~15;
        }

        return channels;
    }

    private float[] Floats(int index, int size)
    {
        if (index >= _channels.Length || _channels[index].Size == 0)
        {
            return Array.Empty<float>();
        }

        var channel = _channels[index];
        var result = new float[checked(VertexCount * size)];
        for (var vertex = 0; vertex < VertexCount; vertex++)
        {
            for (var part = 0; part < Math.Min(size, channel.Size); part++)
            {
                result[vertex * size + part] = Number(channel, vertex, part);
            }
        }

        return result;
    }

    private float Number(Channel channel, int vertex, int part)
    {
        var at = _vertices.AsSpan(channel.Offset + vertex * channel.Stride + part * FormatSizes[channel.Format]);
        return channel.Format switch
        {
            0 => BinaryPrimitives.ReadSingleLittleEndian(at),
            1 => (float)BinaryPrimitives.ReadHalfLittleEndian(at),
            2 => at[0] / 255f,
            3 => Math.Max((sbyte)at[0] / 127f, -1),
            4 => BinaryPrimitives.ReadUInt16LittleEndian(at) / 65535f,
            5 => Math.Max(BinaryPrimitives.ReadInt16LittleEndian(at) / 32767f, -1),
            6 => at[0],
            7 => (sbyte)at[0],
            8 => BinaryPrimitives.ReadUInt16LittleEndian(at),
            9 => BinaryPrimitives.ReadInt16LittleEndian(at),
            _ => BinaryPrimitives.ReadInt32LittleEndian(at),
        };
    }

    private (float[] Weights, int[] Indices) Bones(int boneCount)
    {
        var indices = Floats(BoneIndex, 4).Select(index => (int)index).ToArray();
        // Unity reads bones without checking, so a wrong number would crash the game.
        if (indices.Any(index => index < 0 || index >= boneCount))
        {
            throw new InvalidDataException($"The model {Name} uses bones that it doesn't have.");
        }

        var weights = Floats(BoneWeight, 4);
        if (weights.Length == 0)
        {
            // With one bone for each vertex, the weights are left out.
            weights = Enumerable.Range(0, indices.Length).Select(i => i % 4 == 0 ? 1f : 0f).ToArray();
        }

        return (weights, indices);
    }

    private (int[] Indices, int Topology)[] ReadSubMeshes(Record mesh)
    {
        var data = mesh.Bytes("m_IndexBuffer");
        var wide = mesh.Int("m_IndexFormat") == 1;
        return mesh.Children("m_SubMeshes").Select(subMesh =>
        {
            int first = subMesh.Int("firstByte"), baseVertex = subMesh.Int("baseVertex");
            var indices = new int[subMesh.Int("indexCount")];
            for (var i = 0; i < indices.Length; i++)
            {
                indices[i] = baseVertex + (wide
                    ? BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(first + i * 4))
                    : BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(first + i * 2)));
                if (indices[i] < 0 || indices[i] >= VertexCount)
                {
                    throw new InvalidDataException($"The model {Name} uses corners that it doesn't have.");
                }
            }

            return (indices, subMesh.Int("topology"));
        }).ToArray();
    }

    private sealed class Channel
    {
        public int Stream { get; init; }

        public int Offset { get; set; }

        public int Format { get; init; }

        public int Size { get; init; }

        public int Stride { get; set; }
    }
}
