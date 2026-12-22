using Avalonia;
using VectorToCursor.Views.Controls;

namespace VectorToCursor.Tests.App;

public sealed class CanvasViewTests
{
    private const double Tolerance = 1e-6;

    private static readonly Size Wide = new(832, 432);

    [Fact]
    public void CanvasIn_Whole_IsCenteredWithRoomForAMarkerOnItsEdges()
    {
        Assert.Equal(new Rect(216, 16, 400, 400), CanvasView.Whole.CanvasIn(Wide));
    }

    [Fact]
    public void CanvasIn_LargerControl_IsLarger()
    {
        Assert.Equal(800, CanvasView.Whole.CanvasIn(new Size(1_200, 832)).Width);
    }

    [Theory]
    [InlineData(416, 216)]
    [InlineData(300, 100)]
    [InlineData(217, 17)]
    [InlineData(615, 415)]
    public void ZoomTo_KeepsWhatIsUnderThePointerThere(double x, double y)
    {
        Point pointer = new(x, y);
        CanvasView view = CanvasView.Whole.ZoomTo(4, pointer, Wide).ZoomTo(16, pointer, Wide);

        (double X, double Y) before = FractionAt(CanvasView.Whole, pointer), after = FractionAt(view, pointer);

        Assert.Equal(6_400, view.CanvasIn(Wide).Width, Tolerance);
        Assert.Equal(before.X, after.X, Tolerance);
        Assert.Equal(before.Y, after.Y, Tolerance);
    }

    [Fact]
    public void ZoomTo_BeyondTheLimits_StopsThere()
    {
        Assert.True(CanvasView.Whole.ZoomTo(1_000, default, Wide).IsClosest);
        Assert.Equal(CanvasView.Whole, CanvasView.Whole.ZoomTo(8, new Point(300, 100), Wide).ZoomTo(0.1, new Point(500, 300), Wide));
    }

    [Fact]
    public void MoveBy_BeyondTheEdges_StopsWhereTheyAreWithoutZoom()
    {
        Rect whole = CanvasView.Whole.CanvasIn(Wide);
        CanvasView view = CanvasView.Whole.ZoomTo(8, whole.Center, Wide);

        Rect topLeft = view.MoveBy(new Vector(1e6, 1e6), Wide).CanvasIn(Wide);
        Rect bottomRight = view.MoveBy(new Vector(-1e6, -1e6), Wide).CanvasIn(Wide);

        Assert.Equal(whole.TopLeft, topLeft.TopLeft);
        Assert.Equal(whole.BottomRight, bottomRight.BottomRight);
        Assert.Equal(CanvasView.Whole, CanvasView.Whole.MoveBy(new Vector(50, 50), Wide));
    }

    [Fact]
    public void Reveal_MovesOnlyAsFarAsNeeded()
    {
        CanvasView view = CanvasView.Whole.ZoomTo(8, new Point(416, 216), Wide);
        Rect before = view.CanvasIn(Wide);

        Rect after = view.Reveal(new Point(900, 200), Wide).CanvasIn(Wide);

        Assert.Equal(view, view.Reveal(new Point(400, 200), Wide));
        Assert.Equal(-84, after.X - before.X, Tolerance);
        Assert.Equal(before.Y, after.Y, Tolerance);
    }

    private static (double X, double Y) FractionAt(CanvasView view, Point point)
    {
        Rect canvas = view.CanvasIn(Wide);
        return ((point.X - canvas.X) / canvas.Width, (point.Y - canvas.Y) / canvas.Height);
    }
}
