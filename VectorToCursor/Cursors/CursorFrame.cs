using VectorToCursor.Domain;

namespace VectorToCursor.Cursors;

/// <summary>One cursor image and its hotspot.</summary>
internal sealed class CursorFrame
{
    public CursorFrame(SquareImage image, PixelHotspot hotspot)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (hotspot.X < 0 || hotspot.X >= image.Size || hotspot.Y < 0 || hotspot.Y >= image.Size)
            throw new ArgumentOutOfRangeException(nameof(hotspot), hotspot, $"The hotspot must lie inside the {image.Size}x{image.Size} px image.");

        Image = image;
        Hotspot = hotspot;
    }

    public SquareImage Image { get; }

    public PixelHotspot Hotspot { get; }

    public int Size => Image.Size;
}
