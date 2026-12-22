using System.Buffers.Binary;
using VectorToCursor.Domain;

namespace VectorToCursor.Cursors;

/// <summary>
/// An image as cursor files store it in BMP form: a BITMAPINFOHEADER of twice the height, the 32-bit pixels, then a 1-bit
/// mask of the fully transparent ones. Rows run from bottom to top.
/// </summary>
internal static class BmpImage
{
    private const int HeaderSize = 40;
    private const int BytesPerPixel = 4;
    private const int BitsPerPixel = 32;
    private const int Planes = 1;
    private const int BitsPerByte = 8;
    private const int MaskRowAlignment = 4;

    public static int LengthFor(int size) => HeaderSize + PixelLengthFor(size) + MaskLengthFor(size);

    public static byte[] Encode(SquareImage image)
    {
        ArgumentNullException.ThrowIfNull(image);

        byte[] bitmap = new byte[LengthFor(image.Size)];
        WriteHeader(bitmap, image.Size);
        WritePixels(bitmap.AsSpan(HeaderSize), image);
        WriteMask(bitmap.AsSpan(HeaderSize + PixelLengthFor(image.Size)), image);
        return bitmap;
    }

    private static void WriteHeader(Span<byte> bitmap, int size)
    {
        BinaryPrimitives.WriteInt32LittleEndian(bitmap, HeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(bitmap[4..], size);
        BinaryPrimitives.WriteInt32LittleEndian(bitmap[8..], size * 2);
        BinaryPrimitives.WriteUInt16LittleEndian(bitmap[12..], Planes);
        BinaryPrimitives.WriteUInt16LittleEndian(bitmap[14..], BitsPerPixel);
        BinaryPrimitives.WriteInt32LittleEndian(bitmap[20..], PixelLengthFor(size) + MaskLengthFor(size));
    }

    private static void WritePixels(Span<byte> target, SquareImage image)
    {
        int position = 0;
        for (int y = image.Size - 1; y >= 0; y--)
        {
            foreach (Rgba pixel in image.Pixels.AsSpan(y * image.Size, image.Size))
            {
                target[position] = pixel.B;
                target[position + 1] = pixel.G;
                target[position + 2] = pixel.R;
                target[position + 3] = pixel.A;
                position += BytesPerPixel;
            }
        }
    }

    private static void WriteMask(Span<byte> target, SquareImage image)
    {
        int rowLength = MaskRowLengthFor(image.Size);
        for (int y = 0; y < image.Size; y++)
        {
            Span<byte> row = target.Slice((image.Size - 1 - y) * rowLength, rowLength);
            for (int x = 0; x < image.Size; x++)
            {
                if (image[x, y].A == 0)
                    row[x / BitsPerByte] |= (byte)(0x80 >> (x % BitsPerByte));
            }
        }
    }

    private static int PixelLengthFor(int size) => size * size * BytesPerPixel;

    private static int MaskLengthFor(int size) => MaskRowLengthFor(size) * size;

    private static int MaskRowLengthFor(int size)
    {
        int bytes = (size + BitsPerByte - 1) / BitsPerByte;
        return (bytes + MaskRowAlignment - 1) / MaskRowAlignment * MaskRowAlignment;
    }
}
