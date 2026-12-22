using VectorToCursor.Cursors;
using VectorToCursor.Domain;

namespace VectorToCursor.Rendering;

internal static class VisibleArea
{
    private const int RoughSize = 256;
    private const int Magnification = 16;
    private const uint LowestVisiblePixel = (uint)ColorBleed.MinimumColorAlpha << 24;

    /// <returns>The smallest rectangle around what the artwork draws at its start, in SVG coordinates, or its bounds when it draws nothing.</returns>
    public static ArtworkBounds Of(ISvgArtwork artwork)
    {
        ArgumentNullException.ThrowIfNull(artwork);

        ArtworkBounds bounds = artwork.Bounds;
        if (Measure(artwork, RoughSize, new PixelArea(0, 0, RoughSize, RoughSize)) is not PixelArea rough)
            return bounds;

        PixelArea precise = Refine(artwork, rough);
        double unitsPerPixel = bounds.SquareSide / (RoughSize * Magnification);
        return new ArtworkBounds(
            bounds.SquareMinX + precise.Left * unitsPerPixel,
            bounds.SquareMinY + precise.Top * unitsPerPixel,
            precise.Width * unitsPerPixel,
            precise.Height * unitsPerPixel);
    }

    // Each edge lies within one pixel of its rough position, so magnifying the strip around it is enough to locate it.
    private static PixelArea Refine(ISvgArtwork artwork, PixelArea rough)
    {
        const int size = RoughSize * Magnification;
        const int thickness = 3 * Magnification;
        PixelArea around = new(
            Math.Max(rough.Left - 1, 0) * Magnification,
            Math.Max(rough.Top - 1, 0) * Magnification,
            Math.Min(rough.Right + 1, RoughSize) * Magnification,
            Math.Min(rough.Bottom + 1, RoughSize) * Magnification);

        PixelArea? left = Measure(artwork, size, around with { Right = Math.Min(around.Left + thickness, around.Right) });
        PixelArea? top = Measure(artwork, size, around with { Bottom = Math.Min(around.Top + thickness, around.Bottom) });
        PixelArea? right = Measure(artwork, size, around with { Left = Math.Max(around.Right - thickness, around.Left) });
        PixelArea? bottom = Measure(artwork, size, around with { Top = Math.Max(around.Bottom - thickness, around.Top) });
        return new PixelArea(
            left?.Left ?? rough.Left * Magnification,
            top?.Top ?? rough.Top * Magnification,
            right?.Right ?? rough.Right * Magnification,
            bottom?.Bottom ?? rough.Bottom * Magnification);
    }

    /// <summary>Finds the visible pixels in one part of the artwork's square, which is <paramref name="size"/> pixels wide.</summary>
    private static unsafe PixelArea? Measure(ISvgArtwork artwork, int size, PixelArea part)
    {
        uint[] pixels = new uint[part.Width * part.Height];
        fixed (uint* target = pixels)
            artwork.Draw(ArtworkPlacement.InSquare(artwork.Bounds, -part.Left, -part.Top, size), part.Width, part.Height, TimeSpan.Zero, (nint)target, part.Width * sizeof(uint));

        PixelArea? visible = null;
        for (int row = 0; row < part.Height; row++)
        {
            ReadOnlySpan<uint> line = pixels.AsSpan(row * part.Width, part.Width);
            int first = line.IndexOfAnyInRange(LowestVisiblePixel, uint.MaxValue);
            if (first < 0)
                continue;

            int last = line.LastIndexOfAnyInRange(LowestVisiblePixel, uint.MaxValue);
            PixelArea found = new(part.Left + first, part.Top + row, part.Left + last + 1, part.Top + row + 1);
            visible = visible?.Including(found) ?? found;
        }
        return visible;
    }

    private readonly record struct PixelArea(int Left, int Top, int Right, int Bottom)
    {
        public int Width => Right - Left;

        public int Height => Bottom - Top;

        public PixelArea Including(PixelArea other) =>
            new(Math.Min(Left, other.Left), Math.Min(Top, other.Top), Math.Max(Right, other.Right), Math.Max(Bottom, other.Bottom));
    }
}
