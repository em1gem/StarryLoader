using System.Buffers.Binary;

namespace StarryLoader.Internal.Bundles;

/// <summary>A texture in a format that phones can show.</summary>
internal sealed class TextureData
{
    /// <summary>Decoded textures take four to eight times the memory, so larger ones lose their finest level.</summary>
    public const int MaxDecodedSize = 1024;

    private const int Rgba32 = 4, Dxt1 = 10, Dxt5 = 12;
    private const int NormalMapInAlphaAndGreen = 3;

    // Alpha8, RGB24, RGBA32, ARGB32, RGB565, ETC, ETC2 (three kinds), ASTC (six block sizes), RG16 and R8.
    private static readonly HashSet<int> PhoneFormats = new() { 1, 3, 4, 5, 7, 34, 45, 46, 47, 48, 49, 50, 51, 52, 53, 62, 63 };

    public TextureData(Record texture, BundleArchive archive)
    {
        Name = texture.Text("m_Name");
        Width = texture.Int("m_Width");
        Height = texture.Int("m_Height");
        MipCount = texture.Int("m_MipCount");
        Format = texture.Int("m_TextureFormat");
        IsLinear = texture.Int("m_ColorSpace") == 0;
        var settings = texture.Child("m_TextureSettings");
        FilterMode = settings.Int("m_FilterMode");
        WrapMode = settings.Int("m_WrapU");

        var stream = texture.Child("m_StreamData");
        var data = stream.Text("path") == ""
            ? texture.Bytes("image data")
            : archive.Slice(stream.Text("path"), stream.Long("offset"), stream.Long("size"));
        if (Format is Dxt1 or Dxt5)
        {
            Data = Decode(data, texture.Int("m_LightmapFormat") == NormalMapInAlphaAndGreen);
        }
        else if (PhoneFormats.Contains(Format))
        {
            Data = data.ToArray();
        }
        else
        {
            throw new NotSupportedException($"Texture format {Format} doesn't work on phones. Build the bundle for Android.");
        }
    }

    public string Name { get; }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public int MipCount { get; private set; }

    /// <summary>Unity's number for it.</summary>
    public int Format { get; private set; }

    public bool IsLinear { get; }

    public int FilterMode { get; }

    public int WrapMode { get; }

    /// <summary>All levels, from the largest to the smallest.</summary>
    public byte[] Data { get; }

    private byte[] Decode(ReadOnlySpan<byte> data, bool isNormalMap)
    {
        var hasAlpha = Format == Dxt5;
        var blockSize = hasAlpha ? 16 : 8;
        while (MipCount > 1 && Math.Max(Width, Height) > MaxDecodedSize)
        {
            data = data[(Blocks(Width) * Blocks(Height) * blockSize)..];
            (Width, Height, MipCount) = (Math.Max(Width / 2, 1), Math.Max(Height / 2, 1), MipCount - 1);
        }

        Format = Rgba32;
        var levels = Enumerable.Range(0, MipCount).Select(level => (Width: Math.Max(Width >> level, 1), Height: Math.Max(Height >> level, 1))).ToArray();
        var output = new byte[levels.Sum(level => level.Width * level.Height * 4)];
        var written = 0;
        Span<byte> block = stackalloc byte[64];
        foreach (var (width, height) in levels)
        {
            for (var y = 0; y < height; y += 4)
            {
                for (var x = 0; x < width; x += 4)
                {
                    DecodeColors(data[(blockSize - 8)..], block, hasAlpha);
                    if (hasAlpha)
                    {
                        DecodeAlpha(data, block);
                    }

                    if (isNormalMap)
                    {
                        ToPlainNormals(block);
                    }

                    data = data[blockSize..];
                    for (var row = 0; row < Math.Min(4, height - y); row++)
                    {
                        block.Slice(row * 16, Math.Min(4, width - x) * 4).CopyTo(output.AsSpan(written + ((y + row) * width + x) * 4));
                    }
                }
            }

            written += width * height * 4;
        }

        return output;
    }

    private static int Blocks(int pixels) => (pixels + 3) / 4;

    private static void DecodeColors(ReadOnlySpan<byte> data, Span<byte> block, bool alwaysFourColors)
    {
        Span<byte> palette = stackalloc byte[16];
        int first = BinaryPrimitives.ReadUInt16LittleEndian(data), second = BinaryPrimitives.ReadUInt16LittleEndian(data[2..]);
        Unpack(first, palette);
        Unpack(second, palette[4..]);
        var fourColors = alwaysFourColors || first > second;
        for (var i = 0; i < 3; i++)
        {
            palette[8 + i] = (byte)(fourColors ? (2 * palette[i] + palette[4 + i]) / 3 : (palette[i] + palette[4 + i]) / 2);
            palette[12 + i] = (byte)(fourColors ? (palette[i] + 2 * palette[4 + i]) / 3 : 0);
        }

        palette[11] = 255;
        palette[15] = (byte)(fourColors ? 255 : 0);
        var choices = BinaryPrimitives.ReadUInt32LittleEndian(data[4..]);
        for (var pixel = 0; pixel < 16; pixel++, choices >>= 2)
        {
            palette.Slice((int)(choices & 3) * 4, 4).CopyTo(block[(pixel * 4)..]);
        }
    }

    private static void Unpack(int color, Span<byte> target)
    {
        target[0] = (byte)((color >> 11) * 255 / 31);
        target[1] = (byte)((color >> 5 & 63) * 255 / 63);
        target[2] = (byte)((color & 31) * 255 / 31);
        target[3] = 255;
    }

    private static void DecodeAlpha(ReadOnlySpan<byte> data, Span<byte> block)
    {
        int first = data[0], second = data[1];
        var choices = BinaryPrimitives.ReadUInt64LittleEndian(data) >> 16;
        for (var pixel = 0; pixel < 16; pixel++, choices >>= 3)
        {
            var choice = (int)(choices & 7);
            block[pixel * 4 + 3] = (byte)(choice switch
            {
                0 => first,
                1 => second,
                _ when first > second => ((8 - choice) * first + (choice - 1) * second) / 7,
                6 => 0,
                7 => 255,
                _ => ((6 - choice) * first + (choice - 1) * second) / 5,
            });
        }
    }

    /// <summary>PC bundles keep a normal map's X in alpha and leave out Z. Written out in full, every shader can read it.</summary>
    private static void ToPlainNormals(Span<byte> block)
    {
        for (var pixel = 0; pixel < 64; pixel += 4)
        {
            float x = block[pixel + 3] / 127.5f - 1, y = block[pixel + 1] / 127.5f - 1;
            block[pixel] = block[pixel + 3];
            block[pixel + 2] = (byte)((MathF.Sqrt(Math.Max(0, 1 - x * x - y * y)) + 1) * 127.5f);
            block[pixel + 3] = 255;
        }
    }
}
