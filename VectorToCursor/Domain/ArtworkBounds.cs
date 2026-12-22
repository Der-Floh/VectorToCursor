using System.Globalization;
using System.Runtime.CompilerServices;

namespace VectorToCursor.Domain;

/// <summary>
/// The rectangle of the SVG's user coordinate system that is drawn into the cursor. Cursor images are square, so artwork
/// that isn't gets margins that center it in the smallest square around it.
/// </summary>
internal sealed record ArtworkBounds
{
    // Absorbs floating-point noise from the conversion between screen and SVG coordinates.
    private const double RelativeTolerance = 1e-9;

    public ArtworkBounds(double minX, double minY, double width, double height)
    {
        MinX = RequireFinite(minX);
        MinY = RequireFinite(minY);
        Width = RequirePositive(width);
        Height = RequirePositive(height);
    }

    public double MinX { get; }

    public double MinY { get; }

    public double Width { get; }

    public double Height { get; }

    public double SquareSide => Math.Max(Width, Height);

    public double SquareMinX => MinX - (SquareSide - Width) / 2;

    public double SquareMinY => MinY - (SquareSide - Height) / 2;

    public bool SquareContains(SvgPoint point) => IsInSquare(point.X, SquareMinX) && IsInSquare(point.Y, SquareMinY);

    /// <exception cref="CursorConversionException">The point lies outside the square, so no pixel of the cursor could contain it.</exception>
    public void EnsureSquareContains(SvgPoint point)
    {
        if (!SquareContains(point))
            throw new CursorConversionException(string.Create(CultureInfo.InvariantCulture, $"The hotspot ({point.X}, {point.Y}) lies outside the cursor. It must be within {DescribeSquare()}."));
    }

    public string DescribeSquare() =>
        string.Create(CultureInfo.InvariantCulture, $"x {SquareMinX:0.###} to {SquareMinX + SquareSide:0.###} and y {SquareMinY:0.###} to {SquareMinY + SquareSide:0.###}");

    private bool IsInSquare(double coordinate, double minimum)
    {
        double tolerance = SquareSide * RelativeTolerance;
        return coordinate >= minimum - tolerance && coordinate <= minimum + SquareSide + tolerance;
    }

    private static double RequireFinite(double value, [CallerArgumentExpression(nameof(value))] string? parameterName = null) =>
        double.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(parameterName, value, "The value must be a finite number.");

    private static double RequirePositive(double value, [CallerArgumentExpression(nameof(value))] string? parameterName = null) =>
        double.IsFinite(value) && value > 0 ? value : throw new ArgumentOutOfRangeException(parameterName, value, "The value must be a positive finite number.");
}
