using System.Reflection;
using StarryLoader.Internal.Bundles;
using Xunit;
using static StarryLoader.Tests.BundleWriter;

namespace StarryLoader.Tests;

public sealed class BundleTest
{
    private const int Dxt1 = 10, Dxt5 = 12, Rgba32 = 4, Bc7 = 25;

    private static readonly Field Channel = Struct("ChannelInfo", "data", Byte("stream"), Byte("offset"), Byte("format"), Byte("dimension"));

    private static Field Byte(string name, int value = 0) => new("UInt8", name, (byte)value);

    private static (int, Field[]) Files(params (string Path, long Id)[] files)
    {
        Field Entry(string path, long id) => Struct("pair", "data", Text("first", path), Struct("AssetInfo", "second", Pointer("asset", id)));
        return (142, new[] { Text("m_Name", ""), Array("m_Container", Entry("", 0), files.Select(file => Entry(file.Path, file.Id)).ToArray()) });
    }

    private static (int, Field[]) Texture(string name, int format, int size, int mips, byte[] data, int usage = 0, Field? stream = null) => (28, new[]
    {
        Text("m_Name", name), Int("m_Width", size), Int("m_Height", size), Int("m_TextureFormat", format), Int("m_MipCount", mips),
        // Followed by a byte, so that alignment matters.
        new Field("bool", "m_IsReadable", true) { Flags = AlignAfter },
        Struct("GLTextureSettings", "m_TextureSettings", Int("m_FilterMode", 1), Int("m_WrapU", 1)),
        Int("m_LightmapFormat", usage), Int("m_ColorSpace", 1), new Field("TypelessData", "image data", data), stream ?? Stream(),
    });

    /// <summary>A triangle on two bones, with 16-bit indices and a base vertex.</summary>
    private static (int, Field[]) Mesh(int compression = 0, int bone = 1, int lastIndex = 2)
    {
        var vertices = new List<byte>();
        for (var i = 0; i < 4; i++)
        {
            foreach (var number in new float[] { i, i * 10, i * 100 })
            {
                vertices.AddRange(BitConverter.GetBytes(number));
            }

            vertices.AddRange(BitConverter.GetBytes((Half)0.5f));
            vertices.AddRange(BitConverter.GetBytes((Half)i));
        }

        // The second stream: one weight and one bone each.
        for (var i = 0; i < 4; i++)
        {
            vertices.AddRange(new byte[] { 255, 0, 0, 0 });
            vertices.AddRange(BitConverter.GetBytes(bone));
        }

        var channels = Enumerable.Repeat(Channel, 14).ToArray();
        channels[0] = Struct("ChannelInfo", "data", Byte("stream"), Byte("offset"), Byte("format"), Byte("dimension", 3));
        channels[4] = Struct("ChannelInfo", "data", Byte("stream"), Byte("offset", 12), Byte("format", 1), Byte("dimension", 2));
        channels[12] = Struct("ChannelInfo", "data", Byte("stream", 1), Byte("offset"), Byte("format", 2), Byte("dimension", 4));
        channels[13] = Struct("ChannelInfo", "data", Byte("stream", 1), Byte("offset", 4), Byte("format", 11), Byte("dimension", 1));
        Field SubMesh(int count) => Struct("SubMesh", "data", new Field("unsigned int", "firstByte", 2), new Field("unsigned int", "indexCount", count),
            Int("topology", 0), new Field("unsigned int", "baseVertex", 1));
        var matrix = Struct("Matrix4x4f", "data", Enumerable.Range(0, 16).Select(i => Float($"e{i / 4}{i % 4}", i)).ToArray());
        return (43, new[]
        {
            Text("m_Name", "triangle"), Array("m_SubMeshes", SubMesh(0), SubMesh(3)), Array("m_BindPose", matrix, matrix, matrix),
            Byte("m_MeshCompression", compression) with { Flags = AlignAfter }, Int("m_IndexFormat", 0),
            Bytes("m_IndexBuffer", new byte[] { 9, 9, 0, 0, 1, 0, (byte)lastIndex, 0 }),
            Struct("VertexData", "m_VertexData", new Field("unsigned int", "m_VertexCount", 4), Array("m_Channels", Channel, channels),
                new Field("TypelessData", "m_DataSize", vertices.ToArray())),
            Stream(),
        });
    }

    private static readonly byte[] RedBlock = { 0x00, 0xf8, 0x1f, 0x00, 0, 0, 0, 0x55 };

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void ReadsAModel(int compression)
    {
        var content = new BundleContent(Bundle(System.Array.Empty<byte>(), compression, Mesh()));

        var mesh = content.Prepared<MeshData>(1, out _)!;

        Assert.Equal("triangle", mesh.Name);
        Assert.Equal(new float[] { 0, 0, 0, 1, 10, 100, 2, 20, 200, 3, 30, 300 }, mesh.Positions);
        Assert.Equal(new[] { 0.5f, 0, 0.5f, 1, 0.5f, 2, 0.5f, 3 }, mesh.Uvs[0]);
        Assert.Empty(mesh.Normals);
        Assert.Equal(new float[] { 1, 0, 0, 0 }, mesh.BoneWeights[..4]);
        Assert.Equal(new[] { 1, 0, 0, 0 }, mesh.BoneIndices[..4]);
        Assert.Equal(new float[] { 0, 4, 8, 12, 1, 5, 9, 13 }, mesh.BindPoses[..8]);
        var (indices, topology) = Assert.Single(mesh.SubMeshes);
        Assert.Equal(new[] { 1, 2, 3 }, indices);
        Assert.Equal(0, topology);
    }

    [Fact]
    public void RefusesModelsThatWouldCrashTheEngine()
    {
        Assert.ThrowsAny<Exception>(() => new BundleContent(Bundle(System.Array.Empty<byte>(), 0, Mesh(bone: 2))));
        Assert.ThrowsAny<Exception>(() => new BundleContent(Bundle(System.Array.Empty<byte>(), 0, Mesh(lastIndex: 3))));
    }

    [Fact]
    public void KeepsGoingWithoutWhatItCannotRead()
    {
        var content = new BundleContent(Bundle(System.Array.Empty<byte>(), 0, Mesh(compression: 1), Texture("new", Bc7, 4, 1, new byte[16]), Mesh()));

        Assert.Null(content.Prepared<MeshData>(1, out var meshProblem));
        Assert.Contains("Mesh Compression", meshProblem);
        Assert.Null(content.Prepared<TextureData>(2, out var textureProblem));
        Assert.Contains("for Android", textureProblem);
        Assert.NotNull(content.Prepared<MeshData>(3, out _));
    }

    [Fact]
    public void DecodesPcTextures()
    {
        var content = new BundleContent(Bundle(RedBlock, 0, Texture("red", Dxt1, 4, 1, System.Array.Empty<byte>(), stream: Stream("archive:/CAB-test/CAB-test.resS", 0, 8))));

        var texture = content.Prepared<TextureData>(1, out _)!;

        Assert.Equal((4, 4, 1, Rgba32), (texture.Width, texture.Height, texture.MipCount, texture.Format));
        Assert.Equal(new byte[] { 255, 0, 0, 255 }, texture.Data[..4]);
        Assert.Equal(new byte[] { 0, 0, 255, 255 }, texture.Data[^4..]);
        Assert.Equal((1, 1, false), (texture.FilterMode, texture.WrapMode, texture.IsLinear));
    }

    [Fact]
    public void WritesNormalMapsOutInFull()
    {
        // Alpha 255 and green 0x20 of 0x3f: a normal that points along X.
        var block = new byte[] { 255, 255, 0, 0, 0, 0, 0, 0, 0x00, 0x04, 0x00, 0x04, 0, 0, 0, 0 };
        var content = new BundleContent(Bundle(System.Array.Empty<byte>(), 0, Texture("bumps", Dxt5, 4, 1, block, usage: 3), Texture("plain", Dxt5, 4, 1, block)));

        var normal = content.Prepared<TextureData>(1, out _)!.Data;
        Assert.Equal((255, 255), (normal[0], normal[3]));
        Assert.InRange(normal[1], 127, 131);
        Assert.InRange(normal[2], 126, 131);
        Assert.Equal((0, 255), (content.Prepared<TextureData>(2, out _)!.Data[0], content.Prepared<TextureData>(2, out _)!.Data[3]));
    }

    [Fact]
    public void ShrinksLargePcTextures()
    {
        const int size = 2048;
        var blocks = Enumerable.Range(0, 12).Sum(level => Math.Max(1, (size >> level) / 4) * Math.Max(1, (size >> level) / 4));
        var data = Enumerable.Repeat(RedBlock, blocks).SelectMany(block => block).ToArray();
        // Only the finest level is another colour.
        System.Array.Clear(data, 0, size / 4 * (size / 4) * 8);

        var texture = new BundleContent(Bundle(System.Array.Empty<byte>(), 0, Texture("large", Dxt1, size, 12, data))).Prepared<TextureData>(1, out _)!;

        Assert.Equal((1024, 1024, 11), (texture.Width, texture.Height, texture.MipCount));
        Assert.Equal(new byte[] { 255, 0, 0, 255 }, texture.Data[..4]);
        Assert.Equal(Enumerable.Range(0, 11).Sum(level => (1024 >> level) * (1024 >> level) * 4), texture.Data.Length);
    }

    [Fact]
    public void FindsAssetsLikeUnityDoes()
    {
        var pixel = new byte[4];
        var content = new BundleContent(Bundle(System.Array.Empty<byte>(), 0, Texture("inner", Rgba32, 1, 1, pixel), Texture("part", Rgba32, 1, 1, pixel), Mesh(),
            Files(("assets/things/Thing.png", 1), ("assets/things/Thing.fbx", 3))));

        Assert.Equal(1, content.Find("thing", BundleContent.Texture));
        Assert.Equal(1, content.Find("Thing.png", BundleContent.Texture));
        Assert.Equal(1, content.Find("assets/things/thing.png", BundleContent.Texture));
        Assert.Equal(3, content.Find("Thing", BundleContent.Mesh));
        Assert.Equal(2, content.Find("Part", BundleContent.Texture));
        var error = Assert.Throws<KeyNotFoundException>(() => content.Find("Other", BundleContent.Mesh));
        Assert.Contains("Thing.fbx", error.Message);
        Assert.Throws<NotSupportedException>(() => BundleContent.ClassOf("AudioClip"));
    }

    [Fact]
    public void UnpacksLz4Matches()
    {
        // "abc", then seven bytes from three back, then the end: "abcabcabca" and "!".
        var data = new byte[] { 0x33, (byte)'a', (byte)'b', (byte)'c', 3, 0, 0x10, (byte)'!' };
        var unpack = typeof(BundleArchive).GetMethod("Lz4", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Unpack>();
        Assert.Equal("abcabcabca!"u8.ToArray(), unpack(data, 11));
    }

    private delegate byte[] Unpack(ReadOnlySpan<byte> input, int size);

    [Fact]
    public void UnpacksLzma()
    {
        using var stream = typeof(BundleTest).Assembly.GetManifestResourceStream("StarryLoader.Tests.packed.lzma")!;
        var packed = new byte[stream.Length];
        stream.ReadExactly(packed);

        // The rule that packed.lzma was made with, by Python's lzma module.
        var expected = new List<byte>();
        long random = 1;
        for (var i = 0; i < 20000; i++)
        {
            random = random * 1103515245 + 12345 & 0x7fffffff;
            expected.Add(i % 7 == 0 ? (byte)(random >> 16) : i % 3 != 0 ? (byte)(i / 50) : expected[^Math.Min(expected.Count, 300)]);
        }

        Assert.Equal(expected.ToArray(), Lzma.Decompress(packed, 0, expected.Count));
    }

    [Fact]
    public void RefusesOtherFiles()
    {
        Assert.Throws<InvalidDataException>(() => new BundleContent("Just some text, not a bundle."u8.ToArray()));
        Assert.Throws<InvalidDataException>(() => new BundleContent(System.Array.Empty<byte>()));
    }

    [Fact]
    public void SaysWhenABundleIsDamaged()
    {
        var bundle = Bundle(RedBlock, 0, Mesh(), Texture("red", Dxt1, 4, 1, RedBlock), Files(("assets/red.png", 2)));
        var random = new Random(1);
        for (var i = 0; i < 5000; i++)
        {
            var damaged = bundle.ToArray();
            for (var change = random.Next(1, 4); change > 0; change--)
            {
                damaged[random.Next(damaged.Length)] = (byte)random.Next(256);
            }

            if (i % 4 == 0)
            {
                damaged = damaged[..random.Next(damaged.Length)];
            }

            try
            {
                _ = new BundleContent(damaged);
            }
            catch (Exception exception) when (exception is InvalidDataException or NotSupportedException)
            {
            }
        }
    }

    [Fact]
    public void ReadsEmbeddedResources()
    {
        var assembly = typeof(BundleTest).Assembly;
        Assert.Equal(BundleContent.ReadResource(assembly, "StarryLoader.Tests.packed.lzma"), BundleContent.ReadResource(assembly, "packed.lzma"));
        Assert.Contains("packed.lzma", Assert.Throws<KeyNotFoundException>(() => BundleContent.ReadResource(assembly, "other")).Message);
    }
}
