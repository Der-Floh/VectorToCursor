namespace VectorToCursor.Domain;

/// <summary>Where artwork lies in the image it is drawn into.</summary>
/// <param name="Scale">Pixels per SVG user unit.</param>
/// <param name="OffsetX">Pixels from the left edge of the image to the left edge of the artwork.</param>
/// <param name="OffsetY">Pixels from the top edge of the image to the top edge of the artwork.</param>
internal readonly record struct ArtworkPlacement(double Scale, double OffsetX, double OffsetY)
{
    /// <summary>Makes the square around the artwork cover the given square of the image, which may reach beyond its edges.</summary>
    public static ArtworkPlacement InSquare(ArtworkBounds bounds, double left, double top, double side)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        double scale = side / bounds.SquareSide;
        return new ArtworkPlacement(scale, left + (bounds.MinX - bounds.SquareMinX) * scale, top + (bounds.MinY - bounds.SquareMinY) * scale);
    }
}
