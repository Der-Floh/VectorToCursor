namespace VectorToCursor.Domain;

/// <summary>
/// Places the artwork into a square cursor image: scaled to fit while keeping its aspect ratio, and centered on
/// whole pixels. Rendering and hotspot mapping both use it, so the hotspot always matches the drawn artwork.
/// </summary>
internal sealed class SquareFit
{
    // Absorbs floating-point noise such as 0.29 * 100 = 28.999999999999996 before flooring to whole pixels.
    private const double Epsilon = 1e-9;

    private SquareFit(ArtworkBounds bounds, int size, double scale)
    {
        Bounds = bounds;
        Size = size;
        Scale = scale;
        OffsetX = CenteringOffset(size, bounds.Width * scale);
        OffsetY = CenteringOffset(size, bounds.Height * scale);
    }

    public ArtworkBounds Bounds { get; }

    /// <summary>Width and height of the cursor image in pixels.</summary>
    public int Size { get; }

    /// <summary>Pixels per SVG user unit.</summary>
    public double Scale { get; }

    /// <summary>Whole-pixel margin left of the artwork.</summary>
    public double OffsetX { get; }

    /// <summary>Whole-pixel margin above the artwork.</summary>
    public double OffsetY { get; }

    public ArtworkPlacement Placement => new(Scale, OffsetX, OffsetY);

    public static SquareFit Create(ArtworkBounds bounds, int size)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);

        return new SquareFit(bounds, size, Math.Min(size / bounds.Width, size / bounds.Height));
    }

    /// <summary>Returns the pixel that contains <paramref name="point"/>, or the nearest one for a point on the edge of the square.</summary>
    /// <exception cref="CursorConversionException">The point lies outside the square around the artwork.</exception>
    public PixelHotspot MapHotspot(SvgPoint point)
    {
        Bounds.EnsureSquareContains(point);

        return new PixelHotspot(ToPixelIndex(point.X, Bounds.MinX, OffsetX), ToPixelIndex(point.Y, Bounds.MinY, OffsetY));
    }

    private static double CenteringOffset(int size, double extent) => Math.Max(0, Math.Floor((size - extent) / 2 + Epsilon));

    private int ToPixelIndex(double coordinate, double min, double offset) => Math.Clamp((int)Math.Floor((coordinate - min) * Scale + offset + Epsilon), 0, Size - 1);
}
