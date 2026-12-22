using System.Runtime.InteropServices;

namespace VectorToCursor.Domain;

/// <summary>A square image with straight (unpremultiplied) alpha.</summary>
internal sealed class SquareImage
{
    public SquareImage(int size)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);

        Size = size;
        Pixels = new Rgba[size * size];
    }

    public int Size { get; }

    /// <summary>The pixels row by row, starting at the top left.</summary>
    public Rgba[] Pixels { get; }

    public Rgba this[int x, int y]
    {
        get => Pixels[y * Size + x];
        set => Pixels[y * Size + x] = value;
    }

    public SquareImage Clone()
    {
        SquareImage clone = new(Size);
        Pixels.CopyTo(clone.Pixels, 0);
        return clone;
    }

    public bool HasSamePixelsAs(SquareImage other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Size == other.Size && MemoryMarshal.AsBytes<Rgba>(Pixels).SequenceEqual(MemoryMarshal.AsBytes<Rgba>(other.Pixels));
    }
}
