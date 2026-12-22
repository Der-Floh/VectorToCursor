using System.Globalization;

namespace VectorToCursor.Domain;

/// <summary>
/// Turns positions on a square canvas, given as fractions of its side, into hotspots in SVG coordinates and back. The grid
/// has as many cells as the smallest common cursor has pixels.
/// </summary>
internal sealed class HotspotGrid
{
    public const int CellsPerSide = 32;

    private const int FineStepsPerSide = 100;
    private const int ExtraDisplayDigits = 2;

    private readonly ArtworkBounds _bounds;
    private readonly int _roundingExponent;

    public HotspotGrid(ArtworkBounds bounds, IReadOnlyList<SvgPoint> anchors)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        ArgumentNullException.ThrowIfNull(anchors);

        _bounds = bounds;
        _roundingExponent = (int)Math.Floor(Math.Log10(bounds.SquareSide / FineStepsPerSide));
        Anchors = anchors;
    }

    /// <summary>The points that <see cref="Pick"/> prefers over others nearby.</summary>
    public IReadOnlyList<SvgPoint> Anchors { get; }

    private double Step => Math.Pow(10, _roundingExponent);

    /// <summary>The corners, edge centers and center of <paramref name="area"/>.</summary>
    public static IReadOnlyList<SvgPoint> AnchorsOf(ArtworkBounds area)
    {
        ArgumentNullException.ThrowIfNull(area);

        double[] fractions = [0, 0.5, 1];
        return [.. fractions.SelectMany(y => fractions.Select(x => new SvgPoint(area.MinX + x * area.Width, area.MinY + y * area.Height)))];
    }

    /// <returns>The nearest anchor within <paramref name="snapDistance"/>, or else the position itself, rounded to a short number.</returns>
    public SvgPoint Pick(double x, double y, double snapDistance)
    {
        (double X, double Y) position = (Math.Clamp(x, 0, 1), Math.Clamp(y, 0, 1));
        IEnumerable<(SvgPoint Point, double Distance)> near = Anchors
            .Select(anchor => (Point: anchor, Distance: DistanceTo(anchor, position)))
            .Where(anchor => anchor.Distance <= snapDistance);
        return near.OrderBy(anchor => anchor.Distance).Select(anchor => (SvgPoint?)anchor.Point).FirstOrDefault()
            ?? KeepInside(Round(_bounds.SquareMinX + position.X * _bounds.SquareSide), Round(_bounds.SquareMinY + position.Y * _bounds.SquareSide));
    }

    public (double X, double Y) ToCanvas(SvgPoint point) =>
        ((point.X - _bounds.SquareMinX) / _bounds.SquareSide, (point.Y - _bounds.SquareMinY) / _bounds.SquareSide);

    /// <summary>Moves a hotspot by whole cells, or by a tenth of one, without leaving the square; an unset one starts at the center.</summary>
    public SvgPoint Move(SvgPoint? hotspot, int columns, int rows, bool fine)
    {
        double distance = _bounds.SquareSide / CellsPerSide * (fine ? 0.1 : 1);
        SvgPoint start = hotspot ?? new SvgPoint(_bounds.SquareMinX + _bounds.SquareSide / 2, _bounds.SquareMinY + _bounds.SquareSide / 2);
        return KeepInside(start.X + columns * distance, start.Y + rows * distance);
    }

    public string Format(double coordinate)
    {
        int digits = Math.Clamp(ExtraDisplayDigits - _roundingExponent, 0, 15);
        return Math.Round(coordinate, digits).ToString("0.###############", CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a coordinate with either '.' or ',' as its decimal separator.</summary>
    public static bool TryParse(string? text, out double coordinate) =>
        double.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out coordinate) && double.IsFinite(coordinate);

    private double DistanceTo(SvgPoint anchor, (double X, double Y) position)
    {
        (double x, double y) = ToCanvas(anchor);
        return Math.Sqrt(Math.Pow(x - position.X, 2) + Math.Pow(y - position.Y, 2));
    }

    private double Round(double coordinate) => Math.Round(coordinate / Step) * Step;

    private SvgPoint KeepInside(double x, double y) =>
        new(Math.Clamp(x, _bounds.SquareMinX, _bounds.SquareMinX + _bounds.SquareSide), Math.Clamp(y, _bounds.SquareMinY, _bounds.SquareMinY + _bounds.SquareSide));
}
