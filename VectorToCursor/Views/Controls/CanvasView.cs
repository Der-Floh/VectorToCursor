using Avalonia;

namespace VectorToCursor.Views.Controls;

/// <summary>The part of a square canvas that a control shows. At a zoom of 1 all of it fits in; the center is a fraction of the canvas.</summary>
internal readonly record struct CanvasView(double Zoom, double CenterX, double CenterY)
{
    private const double MaximumZoom = 32;
    private const double Margin = 16;

    public static CanvasView Whole { get; } = new(1, 0.5, 0.5);

    public bool IsWhole => Zoom <= 1;

    public bool IsClosest => Zoom >= MaximumZoom;

    public Rect CanvasIn(Size control)
    {
        double side = SideIn(control);
        return new Rect(control.Width / 2 - CenterX * side, control.Height / 2 - CenterY * side, side, side);
    }

    public CanvasView ZoomTo(double zoom, Point fixedPoint, Size control)
    {
        CanvasView zoomed = this with { Zoom = Math.Clamp(zoom, 1, MaximumZoom) };
        return zoomed.WithCorner(fixedPoint + (CanvasIn(control).TopLeft - fixedPoint) * (zoomed.Zoom / Zoom), control);
    }

    public CanvasView MoveBy(Vector distance, Size control) => WithCorner(CanvasIn(control).TopLeft + distance, control);

    public CanvasView Reveal(Point point, Size control)
    {
        Vector distance = new(DistanceInto(point.X, control.Width), DistanceInto(point.Y, control.Height));
        return distance == default ? this : MoveBy(distance, control);
    }

    private CanvasView WithCorner(Point topLeft, Size control)
    {
        double side = SideIn(control);
        return this with { CenterX = KeepInReach((control.Width / 2 - topLeft.X) / side), CenterY = KeepInReach((control.Height / 2 - topLeft.Y) / side) };
    }

    private double SideIn(Size control) => Math.Max(1, Math.Min(control.Width, control.Height) - 2 * Margin) * Zoom;

    // The edges of the canvas can be moved to where they are without zoom, but no further.
    private double KeepInReach(double center) => Math.Clamp(center, 0.5 / Zoom, 1 - 0.5 / Zoom);

    private static double DistanceInto(double position, double extent) => extent <= 2 * Margin ? 0 : Math.Clamp(position, Margin, extent - Margin) - position;
}
