using VectorToCursor.Domain;

namespace VectorToCursor.Tests.Domain;

public sealed class HotspotGridTests
{
    private const double SnapDistance = 0.03;
    private const double Tolerance = 0.01;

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

        Assert.Equal(near, grid.Pick(5.3 / 32, 3.1 / 32, SnapDistance, Tolerance));
    }

    [Theory]
    [InlineData(0.5, 0.25, 16, 8)]
    [InlineData(0.333, 0.1, 10.7, 3.2)]
    [InlineData(-0.2, 1.7, 0, 32)]
    public void Pick_AwayFromAnchors_ReturnsThePositionRoundedToAShortNumber(double x, double y, double expectedX, double expectedY)
    {
        HotspotGrid grid = new(Bounds, []);

        SvgPoint hotspot = grid.Pick(x, y, SnapDistance, Tolerance);

        Assert.Equal(expectedX, hotspot.X, 1e-9);
        Assert.Equal(expectedY, hotspot.Y, 1e-9);
    }

    [Fact]
    public void Pick_TallArtwork_ReachesTheMarginsBesideIt()
    {
        HotspotGrid grid = new(new ArtworkBounds(0, 0, 16, 32), []);

        Assert.Equal(new SvgPoint(-8, 0), grid.Pick(0, 0, SnapDistance, Tolerance));
        Assert.Equal(new SvgPoint(24, 32), grid.Pick(1, 1, SnapDistance, Tolerance));
    }

    [Theory]
    [InlineData(32, 0.01, "13.8")]
    [InlineData(32, 0.001, "13.83")]
    [InlineData(32, 0.0002, "13.827")]
    [InlineData(0.5, 0.01, "0.216")]
    [InlineData(512, 0.01, "221")]
    [InlineData(512, 0.001, "221.2")]
    public void Pick_SmallerTolerance_KeepsMoreDigits(double side, double tolerance, string expected)
    {
        HotspotGrid grid = new(new ArtworkBounds(0, 0, side, side), []);

        double picked = grid.Pick(0.4321, 0, SnapDistance, tolerance).X;

        Assert.Equal(expected, grid.Format(picked));
        Assert.InRange(Math.Abs(picked - 0.4321 * side), 0, tolerance * side);
    }

    [Theory]
    [InlineData(100, 32)]
    [InlineData(1_023, 32)]
    [InlineData(1_024, 64)]
    [InlineData(2_048, 128)]
    [InlineData(4_096, 256)]
    [InlineData(50_000, 256)]
    public void CellsPerSide_AreThePixelsOfACursorSizeAsLongAsTheyCanBeToldApart(double shownSide, int expected)
    {
        Assert.Equal(expected, HotspotGrid.CellsPerSide(shownSide));
    }

    [Fact]
    public void ToCanvas_IsTheFractionOfTheSquareAroundTheArtwork()
    {
        HotspotGrid grid = new(new ArtworkBounds(10, 0, 16, 32), []);

        Assert.Equal((0.5, 0.25), grid.ToCanvas(new SvgPoint(18, 8)));
        Assert.Equal((0, 1), grid.ToCanvas(new SvgPoint(2, 32)));
    }

    [Theory]
    [InlineData(32, 13, 9)]
    [InlineData(256, 12.125, 9.875)]
    public void Move_GoesByCellsOfTheGrid(int cellsPerSide, double expectedX, double expectedY)
    {
        SvgPoint moved = new HotspotGrid(Bounds, []).Move(new SvgPoint(12, 10), columns: 1, rows: -1, cellsPerSide);

        Assert.Equal(expectedX, moved.X, 1e-9);
        Assert.Equal(expectedY, moved.Y, 1e-9);
    }

    [Fact]
    public void Move_WithoutAHotspot_StartsAtTheCenter()
    {
        Assert.Equal(new SvgPoint(17, 16), new HotspotGrid(Bounds, []).Move(null, columns: 1, rows: 0, cellsPerSide: 32));
    }

    [Fact]
    public void Move_BeyondTheEdge_StopsThere()
    {
        Assert.Equal(new SvgPoint(32, 0), new HotspotGrid(Bounds, []).Move(new SvgPoint(31.5, 0.5), columns: 1, rows: -1, cellsPerSide: 32));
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
