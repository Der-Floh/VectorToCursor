using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace VectorToCursor.Views.Controls;

internal static class ScreenScale
{
    /// <returns>How many screen pixels one unit of the control's layout covers, including the app's own UI size setting.</returns>
    public static double Of(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);

        double windowScale = TopLevel.GetTopLevel(control)?.RenderScaling ?? 1;
        return control.GetVisualAncestors().OfType<LayoutTransformControl>().Aggregate(windowScale, (scale, host) => scale * (host.LayoutTransform?.Value.M11 ?? 1));
    }
}
