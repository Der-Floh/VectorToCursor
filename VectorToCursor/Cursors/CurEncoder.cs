using System.Buffers.Binary;
using VectorToCursor.Domain;

namespace VectorToCursor.Cursors;

internal sealed class CurEncoder : ICursorEncoder
{
    private const ushort CursorResourceType = 2;

    public byte[] Encode(IReadOnlyList<CursorFrame> frames, CursorImageFormat format)
    {
        ValidateFrames(frames);

        byte[][] images = [.. frames.Select(frame => EncodeImage(frame.Image, format))];
        int offset = CursorDirectory.LengthFor(frames.Count);
        byte[] cursor = new byte[offset + images.Sum(image => image.Length)];
        WriteDirectoryHeader(cursor, frames.Count);
        for (int index = 0; index < frames.Count; index++)
        {
            Span<byte> entry = cursor.AsSpan(CursorDirectory.LengthFor(index), CursorDirectory.EntrySize);
            WriteDirectoryEntry(entry, frames[index], images[index].Length, offset);
            images[index].CopyTo(cursor, offset);
            offset += images[index].Length;
        }
        return cursor;
    }

    private static void ValidateFrames(IReadOnlyList<CursorFrame> frames)
    {
        ArgumentNullException.ThrowIfNull(frames);
        if (frames.Count == 0)
            throw new ArgumentException("A cursor needs at least one image.", nameof(frames));

        CursorFrame? oversized = frames.FirstOrDefault(frame => frame.Size > CursorDirectory.MaximumImageSize);
        if (oversized is not null)
            throw new ArgumentException($"Cursor images can be at most {CursorDirectory.MaximumImageSize} px, but one is {oversized.Size} px.", nameof(frames));
    }

    private static byte[] EncodeImage(SquareImage image, CursorImageFormat format) => format switch
    {
        CursorImageFormat.Bmp => BmpImage.Encode(image),
        CursorImageFormat.Png => PngImage.Encode(image),
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown image format."),
    };

    private static void WriteDirectoryHeader(Span<byte> cursor, int imageCount)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(cursor[2..], CursorResourceType);
        BinaryPrimitives.WriteUInt16LittleEndian(cursor[4..], (ushort)imageCount);
    }

    private static void WriteDirectoryEntry(Span<byte> entry, CursorFrame frame, int length, int offset)
    {
        entry[0] = CursorDirectory.ToStoredDimension(frame.Size);
        entry[1] = CursorDirectory.ToStoredDimension(frame.Size);
        BinaryPrimitives.WriteUInt16LittleEndian(entry[4..], (ushort)frame.Hotspot.X);
        BinaryPrimitives.WriteUInt16LittleEndian(entry[6..], (ushort)frame.Hotspot.Y);
        BinaryPrimitives.WriteInt32LittleEndian(entry[8..], length);
        BinaryPrimitives.WriteInt32LittleEndian(entry[12..], offset);
    }
}
