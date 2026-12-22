namespace VectorToCursor.Cursors;

/// <summary>The layout of the directory at the start of a .cur file: a header, then one entry per image.</summary>
internal static class CursorDirectory
{
    public const int HeaderSize = 6;

    public const int EntrySize = 16;

    /// <summary>The largest image, because an entry stores each dimension in one byte, where 0 means 256.</summary>
    public const int MaximumImageSize = 256;

    public static int LengthFor(int imageCount) => HeaderSize + imageCount * EntrySize;

    public static byte ToStoredDimension(int size) => size == MaximumImageSize ? (byte)0 : checked((byte)size);

    public static int FromStoredDimension(byte dimension) => dimension == 0 ? MaximumImageSize : dimension;
}
