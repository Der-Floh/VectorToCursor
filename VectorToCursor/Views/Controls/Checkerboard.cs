using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using VectorToCursor.Domain;

namespace VectorToCursor.Views.Controls;

/// <summary>A background for transparent artwork in which every square is one pixel of the smallest common cursor.</summary>
internal sealed class Checkerboard : Control
{
    public static readonly StyledProperty<IBrush?> BackgroundProperty = AvaloniaProperty.Register<Checkerboard, IBrush?>(nameof(Background));

    public static readonly StyledProperty<IBrush?> ForegroundProperty = AvaloniaProperty.Register<Checkerboard, IBrush?>(nameof(Foreground));

    private StreamGeometry? _squares;
    private Size _squaresSize;

    static Checkerboard() => AffectsRender<Checkerboard>(BackgroundProperty, ForegroundProperty);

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

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (_squares is null || _squaresSize != Bounds.Size)
        {
            _squares = CreateSquares(Bounds.Size);
            _squaresSize = Bounds.Size;
        }
        context.DrawRectangle(Background, null, new Rect(Bounds.Size));
        context.DrawGeometry(Foreground, null, _squares);
    }

    private static StreamGeometry CreateSquares(Size size)
    {
        double width = size.Width / HotspotGrid.CellsPerSide;
        double height = size.Height / HotspotGrid.CellsPerSide;
        StreamGeometry squares = new();
        using StreamGeometryContext context = squares.Open();
        for (int row = 0; row < HotspotGrid.CellsPerSide; row++)
        {
            for (int column = row % 2; column < HotspotGrid.CellsPerSide; column += 2)
            {
                context.BeginFigure(new Point(column * width, row * height), isFilled: true);
                context.LineTo(new Point((column + 1) * width, row * height));
                context.LineTo(new Point((column + 1) * width, (row + 1) * height));
                context.LineTo(new Point(column * width, (row + 1) * height));
                context.EndFigure(isClosed: true);
            }
        }
        return squares;
    }
}
