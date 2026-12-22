using VectorToCursor.Domain;

namespace VectorToCursor.Tests.Domain;

public sealed class HotspotGridTests
{
    private const double SnapDistance = 0.03;

    private static readonly ArtworkBounds Bounds = new(0, 0, 32, 32);

    [Fact]
    public void AnchorsOf_AreTheCornersEdgeCentersAndCenter()
    {
        IReadOnlyList<SvgPoint> anchors = HotspotGrid.AnchorsOf(new ArtworkBounds(4, 2, 8, 24));

        SvgPoint[] expected = [new(4, 2), new(8, 2), new(12, 2), new(4, 14), new(8, 14), new(12, 14), new(4, 26), new(8, 26), new(12, 26)];
        Assert.Equal(expected, anchors);
    }

    [Fact]
    public void Pick_NearAnAnchor_ReturnsTheNearestOneExactly()
    {
        SvgPoint near = new(5.125, 3.0625);
        HotspotGrid grid = new(Bounds, [new SvgPoint(5.9, 3), near]);

        Assert.Equal(near, grid.Pick(5.3 / 32, 3.1 / 32, SnapDistance));
    }

    [Theory]
    [InlineData(0.5, 0.25, 16, 8)]
    [InlineData(0.333, 0.1, 10.7, 3.2)]
    [InlineData(-0.2, 1.7, 0, 32)]
    public void Pick_AwayFromAnchors_ReturnsThePositionRoundedToAShortNumber(double x, double y, double expectedX, double expectedY)
    {
        HotspotGrid grid = new(Bounds, []);

        SvgPoint hotspot = grid.Pick(x, y, SnapDistance);

        Assert.Equal(expectedX, hotspot.X, 1e-9);
        Assert.Equal(expectedY, hotspot.Y, 1e-9);
    }

    [Fact]
    public void Pick_TallArtwork_ReachesTheMarginsBesideIt()
    {
        HotspotGrid grid = new(new ArtworkBounds(0, 0, 16, 32), []);

        Assert.Equal(new SvgPoint(-8, 0), grid.Pick(0, 0, SnapDistance));
        Assert.Equal(new SvgPoint(24, 32), grid.Pick(1, 1, SnapDistance));
    }

    [Theory]
    [InlineData(0.5, 0.1)]
    [InlineData(32, 0.1)]
    [InlineData(512, 1)]
    public void Pick_RoundsToAFineShareOfTheArtwork(double side, double coarsestStep)
    {
        HotspotGrid grid = new(new ArtworkBounds(0, 0, side, side), []);

        double picked = grid.Pick(0.4321, 0, SnapDistance).X;

        Assert.InRange(Math.Abs(picked - 0.4321 * side), 0, Math.Min(coarsestStep, side / 100));
    }

    [Fact]
    public void ToCanvas_IsTheFractionOfTheSquareAroundTheArtwork()
    {
        HotspotGrid grid = new(new ArtworkBounds(10, 0, 16, 32), []);

        Assert.Equal((0.5, 0.25), grid.ToCanvas(new SvgPoint(18, 8)));
        Assert.Equal((0, 1), grid.ToCanvas(new SvgPoint(2, 32)));
    }

    [Theory]
    [InlineData(false, 13, 9)]
    [InlineData(true, 12.1, 9.9)]
    public void Move_GoesOneCellOrATenthOfIt(bool fine, double expectedX, double expectedY)
    {
        SvgPoint moved = new HotspotGrid(Bounds, []).Move(new SvgPoint(12, 10), columns: 1, rows: -1, fine);

        Assert.Equal(expectedX, moved.X, 1e-9);
        Assert.Equal(expectedY, moved.Y, 1e-9);
    }

    [Fact]
    public void Move_WithoutAHotspot_StartsAtTheCenter()
    {
        Assert.Equal(new SvgPoint(17, 16), new HotspotGrid(Bounds, []).Move(null, columns: 1, rows: 0, fine: false));
    }

    [Fact]
    public void Move_BeyondTheEdge_StopsThere()
    {
        Assert.Equal(new SvgPoint(32, 0), new HotspotGrid(Bounds, []).Move(new SvgPoint(31.5, 0.5), columns: 1, rows: -1, fine: false));
    }

    [Theory]
    [InlineData(0.1 + 0.2, "0.3")]
    [InlineData(16, "16")]
    [InlineData(5.125, "5.125")]
    [InlineData(-7.0004, "-7")]
    public void Format_LeavesOutNoise(double coordinate, string expected) => Assert.Equal(expected, new HotspotGrid(Bounds, []).Format(coordinate));

    [Theory]
    [InlineData("1.5", 1.5)]
    [InlineData("1,5", 1.5)]
    [InlineData(" -2 ", -2)]
    public void TryParse_Number_AcceptsEitherDecimalSeparator(string text, double expected)
    {
        Assert.True(HotspotGrid.TryParse(text, out double coordinate));
        Assert.Equal(expected, coordinate);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("left")]
    [InlineData("1.2.3")]
    [InlineData("NaN")]
    [InlineData("1e999")]
    public void TryParse_AnythingElse_ReturnsFalse(string? text) => Assert.False(HotspotGrid.TryParse(text, out _));
}
