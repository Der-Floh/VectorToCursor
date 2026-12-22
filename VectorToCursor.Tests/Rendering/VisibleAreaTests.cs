using System.Text;
using VectorToCursor.Domain;
using VectorToCursor.Rendering;

namespace VectorToCursor.Tests.Rendering;

public sealed class VisibleAreaTests
{
    // Finer than a pixel of the largest cursor, whose side has 256.
    private const double Tolerance = 32.0 / 2048;

    [Fact]
    public void Of_ArtworkWithMargins_IsTheRectangleOfWhatItDraws() =>
        AssertArea(new ArtworkBounds(4.3, 2.06, 8.05, 24.1), "0 0 32 32", """<rect x="4.3" y="2.06" width="8.05" height="24.1" />""");

    [Fact]
    public void Of_RoundArtwork_ReachesItsOutermostPoints() =>
        AssertArea(new ArtworkBounds(5.5, 6.5, 21, 21), "0 0 32 32", """<circle cx="16" cy="17" r="10" fill="none" stroke="#000" />""");

    [Fact]
    public void Of_TallArtworkWithAnOrigin_IsInItsOwnCoordinates() =>
        AssertArea(new ArtworkBounds(-3, 10, 2, 5), "-8 0 16 32", """<rect x="-3" y="10" width="2" height="5" />""");

    [Fact]
    public void Of_ArtworkUpToItsEdges_IsItsBounds() =>
        AssertArea(new ArtworkBounds(0, 0, 32, 32), "0 0 32 32", """<rect width="32" height="32" />""");

    [Fact]
    public void Of_NearlyInvisibleParts_LeavesThemOut() =>
        AssertArea(new ArtworkBounds(0, 0, 16, 32), "0 0 32 32", """<rect width="16" height="32" /><rect x="16" width="16" height="32" opacity="0.02" />""");

    [Fact]
    public void Of_ArtworkThatDrawsNothing_IsItsBounds() =>
        AssertArea(new ArtworkBounds(0, 0, 32, 32), "0 0 32 32", "");

    private static void AssertArea(ArtworkBounds expected, string viewBox, string content)
    {
        string svg = $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="{viewBox}">{content}</svg>""";
        using ISvgArtwork artwork = new SkiaSvgLoader().Load(new SvgSource("test.svg", Encoding.UTF8.GetBytes(svg)));

        ArtworkBounds area = VisibleArea.Of(artwork);

        Assert.Equal(expected.MinX, area.MinX, Tolerance);
        Assert.Equal(expected.MinY, area.MinY, Tolerance);
        Assert.Equal(expected.Width, area.Width, Tolerance);
        Assert.Equal(expected.Height, area.Height, Tolerance);
    }
}
