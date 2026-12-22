using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using VectorToCursor.Domain;

namespace VectorToCursor.Views.Controls;

/// <summary>A background for transparent artwork in which every square is one pixel of a common cursor size, a larger one the closer it is zoomed in.</summary>
internal sealed class Checkerboard : Control
{
    public static readonly StyledProperty<IBrush?> BackgroundProperty = AvaloniaProperty.Register<Checkerboard, IBrush?>(nameof(Background));

    public static readonly StyledProperty<IBrush?> ForegroundProperty = AvaloniaProperty.Register<Checkerboard, IBrush?>(nameof(Foreground));

    public static readonly StyledProperty<CanvasView> ViewProperty = AvaloniaProperty.Register<Checkerboard, CanvasView>(nameof(View), CanvasView.Whole);

    static Checkerboard() => AffectsRender<Checkerboard>(BackgroundProperty, ForegroundProperty, ViewProperty);

    public IBrush? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public CanvasView View
    {
        get => GetValue(ViewProperty);
        set => SetValue(ViewProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        Rect canvas = View.CanvasIn(Bounds.Size);
        Rect visible = canvas.Intersect(new Rect(Bounds.Size));
        context.DrawRectangle(Background, null, visible);
        using (context.PushClip(visible))
            context.DrawGeometry(Foreground, null, CreateSquares(canvas, visible));
    }

    private static StreamGeometry CreateSquares(Rect canvas, Rect visible)
    {
        double side = canvas.Width / HotspotGrid.CellsPerSide(canvas.Width);
        int firstColumn = (int)((visible.Left - canvas.Left) / side);
        int firstRow = (int)((visible.Top - canvas.Top) / side);
        StreamGeometry squares = new();
        using StreamGeometryContext context = squares.Open();
        for (int row = firstRow; canvas.Top + row * side < visible.Bottom; row++)
        {
            for (int column = firstColumn + (firstColumn + row) % 2; canvas.Left + column * side < visible.Right; column += 2)
            {
                Rect square = new(canvas.Left + column * side, canvas.Top + row * side, side, side);
                context.BeginFigure(square.TopLeft, isFilled: true);
                context.LineTo(square.TopRight);
                context.LineTo(square.BottomRight);
                context.LineTo(square.BottomLeft);
                context.EndFigure(isClosed: true);
            }
        }
        return squares;
    }
}
