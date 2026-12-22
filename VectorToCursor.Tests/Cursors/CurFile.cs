using System.Buffers.Binary;
using SkiaSharp;
using VectorToCursor.Cursors;
using VectorToCursor.Domain;

namespace VectorToCursor.Tests.Cursors;

/// <summary>A cursor file read back for assertions; reading fails on any violation of its structure.</summary>
internal sealed class CurFile
{
    private const int DirectoryHeaderSize = 6;
    private const int DirectoryEntrySize = 16;
    private const int CursorResourceType = 2;
    private const int BitmapInfoHeaderSize = 40;

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private CurFile(IReadOnlyList<CurImage> images) => Images = images;

    public IReadOnlyList<CurImage> Images { get; }

    public static CurFile Parse(byte[] bytes)
    {
        Assert.Equal(0, ReadUInt16(bytes, 0));
        Assert.Equal(CursorResourceType, ReadUInt16(bytes, 2));
        int count = ReadUInt16(bytes, 4);

        List<CurImage> images = [];
        int expectedOffset = DirectoryHeaderSize + count * DirectoryEntrySize;
        for (int index = 0; index < count; index++)
        {
            int entry = DirectoryHeaderSize + index * DirectoryEntrySize;
            int size = bytes[entry] == 0 ? 256 : bytes[entry];
            Assert.Equal(bytes[entry], bytes[entry + 1]);
            int length = ReadInt32(bytes, entry + 8);
            Assert.Equal(expectedOffset, ReadInt32(bytes, entry + 12));

            byte[] content = bytes[expectedOffset..(expectedOffset + length)];
            bool isPng = content.AsSpan().StartsWith(PngSignature);
            SquareImage pixels = isPng ? DecodePng(content) : DecodeBmp(content);
            Assert.Equal(size, pixels.Size);
            images.Add(new CurImage(new PixelHotspot(ReadUInt16(bytes, entry + 4), ReadUInt16(bytes, entry + 6)), isPng ? CursorImageFormat.Png : CursorImageFormat.Bmp, pixels));
            expectedOffset += length;
        }
        Assert.Equal(bytes.Length, expectedOffset);
        return new CurFile(images);
    }

    private static SquareImage DecodePng(byte[] content)
    {
        using SKBitmap bitmap = SKBitmap.Decode(content, new SKImageInfo(ReadBigEndianInt32(content, 16), ReadBigEndianInt32(content, 20), SKColorType.Rgba8888, SKAlphaType.Unpremul));
        Assert.Equal(bitmap.Width, bitmap.Height);
        byte[] bytes = bitmap.Bytes;
        return TestImages.Create(bitmap.Width, (x, y) => ReadRgba(bytes, (y * bitmap.Width + x) * 4));
    }

    // 32-bit pixels in the order blue, green, red, alpha and a 1-bit mask of the transparent ones, both from bottom to top.
    private static SquareImage DecodeBmp(byte[] content)
    {
        int size = ReadInt32(content, 4);
        int maskOffset = BitmapInfoHeaderSize + size * size * 4;
        int maskRowLength = (size + 31) / 32 * 4;
        Assert.Equal(BitmapInfoHeaderSize, ReadInt32(content, 0));
        Assert.Equal(size * 2, ReadInt32(content, 8));
        Assert.Equal(1, ReadUInt16(content, 12));
        Assert.Equal(32, ReadUInt16(content, 14));
        Assert.Equal(0, ReadInt32(content, 16));
        Assert.Equal(content.Length - BitmapInfoHeaderSize, ReadInt32(content, 20));
        Assert.Equal(maskOffset + size * maskRowLength, content.Length);

        return TestImages.Create(size, (x, y) =>
        {
            int row = size - 1 - y;
            int pixel = BitmapInfoHeaderSize + (row * size + x) * 4;
            Rgba color = new(content[pixel + 2], content[pixel + 1], content[pixel], content[pixel + 3]);
            bool isMasked = (content[maskOffset + row * maskRowLength + x / 8] & (0x80 >> (x % 8))) != 0;
            Assert.Equal(color.A == 0, isMasked);
            return color;
        });
    }

    private static Rgba ReadRgba(byte[] bytes, int offset) => new(bytes[offset], bytes[offset + 1], bytes[offset + 2], bytes[offset + 3]);

    private static int ReadUInt16(byte[] bytes, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset));

    private static int ReadInt32(byte[] bytes, int offset) => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset));

    private static int ReadBigEndianInt32(byte[] bytes, int offset) => BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(offset));
}

internal sealed record CurImage(PixelHotspot Hotspot, CursorImageFormat Format, SquareImage Pixels)
{
    public int Size => Pixels.Size;
}
