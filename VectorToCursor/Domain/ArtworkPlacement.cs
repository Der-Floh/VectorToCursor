namespace VectorToCursor.Domain;

/// <param name="Scale">Pixels per SVG user unit.</param>
internal readonly record struct ArtworkPlacement(double Scale, double OffsetX, double OffsetY)
{
    public static ArtworkPlacement InSquare(ArtworkBounds bounds, double left, double top, double side)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        double scale = side / bounds.SquareSide;
        return new ArtworkPlacement(scale, left + (bounds.MinX - bounds.SquareMinX) * scale, top + (bounds.MinY - bounds.SquareMinY) * scale);
    }
}
