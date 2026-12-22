using Avalonia;
using Avalonia.Controls;

namespace VectorToCursor.Views.Controls;

/// <summary>Makes its child as high as it is wide.</summary>
internal sealed class SquareDecorator : Decorator
{
    protected override Size MeasureOverride(Size availableSize)
    {
        double side = double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width;
        Size square = new(side, side);
        Child?.Measure(square);
        return square;
    }
}
