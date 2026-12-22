using VectorToCursor.Domain;

namespace VectorToCursor.Tests.Domain;

public sealed class ArtworkBoundsTests
{
    [Theory]
    [InlineData(0, 32)]
    [InlineData(-1, 32)]
    [InlineData(double.NaN, 32)]
    [InlineData(32, double.PositiveInfinity)]
    public void Constructor_NonPositiveOrNonFiniteSize_Throws(double width, double height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ArtworkBounds(0, 0, width, height));
    }

    [Fact]
    public void Constructor_NonFiniteOrigin_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ArtworkBounds(double.NaN, 0, 32, 32));
    }

    [Theory]
    [InlineData(16, 32, -8, 0)]
    [InlineData(32, 16, 0, -8)]
    public void Square_IsCenteredOnTheArtwork(double width, double height, double expectedMinX, double expectedMinY)
    {
        ArtworkBounds bounds = new(0, 0, width, height);

        Assert.Equal(32, bounds.SquareSide);
        Assert.Equal(expectedMinX, bounds.SquareMinX);
        Assert.Equal(expectedMinY, bounds.SquareMinY);
    }

    [Theory]
    [InlineData(-8, 32, true)]
    [InlineData(24.000000001, 0, true)]
    [InlineData(24.01, 0, false)]
    [InlineData(0, -0.01, false)]
    [InlineData(double.NaN, 0, false)]
    public void SquareContains_IncludesTheEdgesAndMargins(double x, double y, bool expected)
    {
        Assert.Equal(expected, new ArtworkBounds(0, 0, 16, 32).SquareContains(new SvgPoint(x, y)));
    }
}
