using VectorToCursor.Cursors;
using VectorToCursor.Domain;

namespace VectorToCursor.Rendering;

internal static class VisibleArea
{
    private const int MeasuringSize = 256;

    /// <returns>The smallest rectangle around what the artwork draws at its start, in SVG coordinates, or its bounds when it draws nothing.</returns>
    public static ArtworkBounds Of(ISvgArtwork artwork)
    {
        ArgumentNullException.ThrowIfNull(artwork);

        SquareFit fit = SquareFit.Create(artwork.Bounds, MeasuringSize);
        SquareImage image = artwork.Render(fit, TimeSpan.Zero);
        int left = image.Size, top = image.Size, right = -1, bottom = -1;
        for (int y = 0; y < image.Size; y++)
        {
            for (int x = 0; x < image.Size; x++)
            {
                if (image[x, y].A < ColorBleed.MinimumColorAlpha)
                    continue;

                (left, right) = (Math.Min(left, x), Math.Max(right, x));
                (top, bottom) = (Math.Min(top, y), Math.Max(bottom, y));
            }
        }
        if (right < 0)
            return artwork.Bounds;

        return new ArtworkBounds(
            artwork.Bounds.MinX + (left - fit.OffsetX) / fit.Scale,
            artwork.Bounds.MinY + (top - fit.OffsetY) / fit.Scale,
            (right + 1 - left) / fit.Scale,
            (bottom + 1 - top) / fit.Scale);
    }
}
