using System.Globalization;

namespace VectorToCursor.Domain;

/// <summary>Turns positions on a square canvas, given as fractions of its side, into hotspots in SVG coordinates and back.</summary>
internal sealed class HotspotGrid
{
    private const int FewestCells = 32;
    private const int SmallestCell = 16;
    private const int NumbersPerSide = 100;
    private const int ExtraDigits = 2;

    private readonly ArtworkBounds _bounds;
    private readonly int _digits;

    public HotspotGrid(ArtworkBounds bounds, IReadOnlyList<SvgPoint> anchors)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        ArgumentNullException.ThrowIfNull(anchors);

        _bounds = bounds;
        _digits = Math.Clamp(ExtraDigits - ExponentOf(bounds.SquareSide / NumbersPerSide), 0, 15);
        Anchors = anchors;
    }

    /// <summary>The points that <see cref="Pick"/> prefers over others nearby.</summary>
    public IReadOnlyList<SvgPoint> Anchors { get; }

    /// <summary>The corners, edge centers and center of <paramref name="area"/>.</summary>
    public static IReadOnlyList<SvgPoint> AnchorsOf(ArtworkBounds area)
    {
        ArgumentNullException.ThrowIfNull(area);

        double[] fractions = [0, 0.5, 1];
        return [.. fractions.SelectMany(y => fractions.Select(x => new SvgPoint(area.MinX + x * area.Width, area.MinY + y * area.Height)))];
    }

    /// <summary>
    /// How many cells a grid over the canvas has when its side is shown <paramref name="shownSide"/> long: as many as a cursor
    /// of 32, 64, 128 or 256 pixels has, unless they would become too small to tell apart.
    /// </summary>
    public static int CellsPerSide(double shownSide)
    {
        int cells = FewestCells;
        while (cells < CursorSizes.Maximum && shownSide >= 2 * cells * SmallestCell)
            cells *= 2;
        return cells;
    }

    /// <returns>
    /// The nearest anchor within <paramref name="snapDistance"/>, or else the position itself, moved by less than
    /// <paramref name="tolerance"/> to give it a short number.
    /// </returns>
    public SvgPoint Pick(double x, double y, double snapDistance, double tolerance)
    {
        (double X, double Y) position = (Math.Clamp(x, 0, 1), Math.Clamp(y, 0, 1));
        IEnumerable<(SvgPoint Point, double Distance)> near = Anchors
            .Select(anchor => (Point: anchor, Distance: DistanceTo(anchor, position)))
            .Where(anchor => anchor.Distance <= snapDistance);
        double step = Math.Pow(10, Math.Max(ExponentOf(tolerance * _bounds.SquareSide), -_digits));
        return near.OrderBy(anchor => anchor.Distance).Select(anchor => (SvgPoint?)anchor.Point).FirstOrDefault()
            ?? KeepInside(Round(_bounds.SquareMinX + position.X * _bounds.SquareSide, step), Round(_bounds.SquareMinY + position.Y * _bounds.SquareSide, step));
    }

    public (double X, double Y) ToCanvas(SvgPoint point) =>
        ((point.X - _bounds.SquareMinX) / _bounds.SquareSide, (point.Y - _bounds.SquareMinY) / _bounds.SquareSide);

    /// <summary>Moves a hotspot by cells of a grid without leaving the square; an unset one starts at the center.</summary>
    public SvgPoint Move(SvgPoint? hotspot, int columns, int rows, int cellsPerSide)
    {
        double cell = _bounds.SquareSide / cellsPerSide;
        SvgPoint start = hotspot ?? new SvgPoint(_bounds.SquareMinX + _bounds.SquareSide / 2, _bounds.SquareMinY + _bounds.SquareSide / 2);
        return KeepInside(start.X + columns * cell, start.Y + rows * cell);
    }

    public string Format(double coordinate) => Math.Round(coordinate, _digits).ToString("0.###############", CultureInfo.InvariantCulture);

    /// <summary>Reads a coordinate with either '.' or ',' as its decimal separator.</summary>
    public static bool TryParse(string? text, out double coordinate) =>
        double.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out coordinate) && double.IsFinite(coordinate);

    private double DistanceTo(SvgPoint anchor, (double X, double Y) position)
    {
        (double x, double y) = ToCanvas(anchor);
        return Math.Sqrt(Math.Pow(x - position.X, 2) + Math.Pow(y - position.Y, 2));
    }

    private static int ExponentOf(double number) => (int)Math.Floor(Math.Log10(number));

    private static double Round(double coordinate, double step) => Math.Round(coordinate / step) * step;

    private SvgPoint KeepInside(double x, double y) =>
        new(Math.Clamp(x, _bounds.SquareMinX, _bounds.SquareMinX + _bounds.SquareSide), Math.Clamp(y, _bounds.SquareMinY, _bounds.SquareMinY + _bounds.SquareSide));
}
