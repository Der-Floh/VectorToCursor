using VectorToCursor.Domain;
using VectorToCursor.Rendering;

namespace VectorToCursor.Tests.Rendering;

public sealed class VisibleAreaTests
{
    private const byte Opaque = 255;

    [Fact]
    public void Of_ArtworkWithMargins_IsTheRectangleOfWhatItDraws()
    {
        // At 256 px, 8 pixels are one unit of the 32 unit wide artwork.
        FakeArtwork artwork = new() { ColorAt = (_, x, y, _) => new Rgba(0, 0, 0, x is >= 32 and < 96 && y is >= 16 and < 208 ? Opaque : (byte)0) };

        Assert.Equal(new ArtworkBounds(4, 2, 8, 24), VisibleArea.Of(artwork));
    }

    [Fact]
    public void Of_TallArtworkWithOffset_IsInItsOwnCoordinates()
    {
        using ISvgArtwork artwork = new SkiaSvgLoader().Load(TestFiles.Load("tall.svg"));

        Assert.Equal(artwork.Bounds, VisibleArea.Of(artwork));
    }

    [Fact]
    public void Of_FaintAntiAliasing_IsIgnored()
    {
        FakeArtwork artwork = new() { ColorAt = (_, x, _, _) => new Rgba(0, 0, 0, x < 128 ? Opaque : (byte)3) };

        Assert.Equal(new ArtworkBounds(0, 0, 16, 32), VisibleArea.Of(artwork));
    }

    [Fact]
    public void Of_ArtworkThatDrawsNothing_IsItsBounds()
    {
        FakeArtwork artwork = new() { ColorAt = (_, _, _, _) => default };

        Assert.Equal(artwork.Bounds, VisibleArea.Of(artwork));
    }
}
