using System.Text;
using VectorToCursor.Cursors;
using VectorToCursor.Domain;
using VectorToCursor.Rendering;

namespace VectorToCursor.Tests.Rendering;

public sealed class SkiaSvgLoaderTests
{
    private const byte Opaque = 255;
    private const byte Transparent = 0;

    private static readonly TimeSpan BlinkLoop = TimeSpan.FromMilliseconds(200);

    private readonly SkiaSvgLoader _loader = new();

    [Theory]
    [InlineData(32)]
    [InlineData(48)]
    [InlineData(64)]
    [InlineData(96)]
    [InlineData(128)]
    [InlineData(256)]
    public void Render_DrawsArtworkScaledToSize(int size)
    {
        SquareImage image = Render("left-half.svg", size);

        Assert.Equal(new Rgba(0, 0, 0, Opaque), image[size / 4, size / 2]);
        Assert.Equal(Transparent, image[size * 3 / 4, size / 2].A);
    }

    [Theory]
    [InlineData("left-half-scaled.svg")]
    [InlineData("left-half-offset.svg")]
    [InlineData("left-half-no-viewbox.svg")]
    public void Render_EquivalentCoordinateSystems_ProduceIdenticalPixels(string fileName)
    {
        Assert.All(CursorSizes.Default.Values, size => Assert.Equal(Render("left-half.svg", size).Pixels, Render(fileName, size).Pixels));
    }

    [Fact]
    public void Load_ViewBox_DefinesBounds()
    {
        using ISvgArtwork artwork = Load("left-half-offset.svg");

        Assert.Equal(new ArtworkBounds(-16, -16, 32, 32), artwork.Bounds);
    }

    [Fact]
    public void Load_ViewBoxWithDifferentSize_UsesViewBoxUnits()
    {
        using ISvgArtwork artwork = Load("left-half-scaled.svg");

        Assert.Equal(new ArtworkBounds(0, 0, 32, 32), artwork.Bounds);
    }

    [Fact]
    public void Load_NoViewBox_UsesPixelSize()
    {
        using ISvgArtwork artwork = Load("left-half-no-viewbox.svg");

        Assert.Equal(new ArtworkBounds(0, 0, 32, 32), artwork.Bounds);
    }

    [Fact]
    public void Render_TallArtwork_IsCenteredWithTransparentMargins()
    {
        SquareImage image = Render("tall.svg", 32);

        Assert.Equal(Transparent, image[7, 16].A);
        Assert.Equal(Opaque, image[8, 16].A);
        Assert.Equal(Opaque, image[23, 16].A);
        Assert.Equal(Transparent, image[24, 16].A);
    }

    [Fact]
    public void Render_OverflowVisibleContent_StaysOutOfMargins()
    {
        SquareImage image = Render("overflow-visible.svg", 32);

        Assert.Equal(Transparent, image[0, 16].A);
        Assert.Equal(Opaque, image[16, 16].A);
        Assert.Equal(Transparent, image[31, 16].A);
    }

    [Fact]
    public void Render_SemiTransparentFill_HasStraightAlpha()
    {
        Rgba pixel = Render("semi-transparent.svg", 32)[16, 16];

        Assert.InRange(pixel.R, (byte)254, (byte)255);
        Assert.InRange(pixel.A, (byte)127, (byte)128);
    }

    [Fact]
    public unsafe void Draw_WritesPremultipliedPixelsAndNothingBetweenTheRows()
    {
        const int size = 32;
        const int stride = size + 3;
        const byte untouched = 0xCD;
        using ISvgArtwork artwork = Load("semi-transparent.svg");
        Rgba[] target = [.. Enumerable.Repeat(new Rgba(untouched, untouched, untouched, untouched), stride * size)];

        fixed (Rgba* pixels = target)
            artwork.Draw(SquareFit.Create(artwork.Bounds, size).Placement, size, size, TimeSpan.Zero, (nint)pixels, stride * sizeof(Rgba));

        Rgba drawn = target[16 * stride + 16];
        Assert.InRange(drawn.A, (byte)127, (byte)128);
        Assert.InRange(drawn.R, drawn.A - 1, drawn.A + 1);
        Assert.Equal(untouched, target[16 * stride + size].A);
    }

    // left-half.svg is black from x 0 to 16 of its 32 units.
    [Fact]
    public unsafe void Draw_MagnifiedPart_CutsOffTheRest()
    {
        using ISvgArtwork artwork = Load("left-half.svg");
        Rgba[] target = new Rgba[20 * 10];

        fixed (Rgba* pixels = target)
            artwork.Draw(new ArtworkPlacement(Scale: 100, OffsetX: -1590, OffsetY: -500), 20, 10, TimeSpan.Zero, (nint)pixels, 20 * sizeof(Rgba));

        for (int row = 0; row < 10; row++)
        {
            Assert.Equal(Opaque, target[row * 20 + 9].A);
            Assert.Equal(Transparent, target[row * 20 + 10].A);
        }
    }

    [Fact]
    public void Render_ImageNextToTheSvg_IsDrawn()
    {
        using TemporaryDirectory directory = new();
        File.WriteAllBytes(directory.PathOf("red.png"), PngImage.Encode(TestImages.Create(4, (_, _) => new Rgba(255, 0, 0, 255))));
        File.WriteAllText(directory.PathOf("image.svg"), """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32"><image href="red.png" width="32" height="32" /></svg>""");

        SquareImage image = Render(TestFiles.LoadFrom(directory.PathOf("image.svg")), 32);

        Assert.Equal(new Rgba(255, 0, 0, Opaque), image[16, 16]);
    }

    [Fact]
    public void Render_ImageNextToASvgWithoutAPath_IsLeftOut()
    {
        SquareImage image = Render(Source("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32"><image href="red.png" width="32" height="32" /></svg>"""), 32);

        Assert.All(image.Pixels, pixel => Assert.Equal(Transparent, pixel.A));
    }

    [Fact]
    public void Render_MissingImage_DrawsNoPlaceholder()
    {
        Assert.All(Render("missing-image.svg", 32).Pixels, pixel => Assert.Equal(Transparent, pixel.A));
    }

    [Theory]
    [InlineData("malformed.svg")]
    [InlineData("no-size.svg")]
    [InlineData("degenerate-viewbox.svg")]
    [InlineData("root-transform.svg")]
    public void Load_UnusableSvg_ThrowsConversionException(string fileName)
    {
        Assert.Throws<CursorConversionException>(() => Load(fileName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Not an SVG")]
    [InlineData("<html><body>Not an SVG</body></html>")]
    public void Load_OtherContent_ThrowsConversionException(string content)
    {
        Assert.Throws<CursorConversionException>(() => _loader.Load(Source(content)));
    }

    [Fact]
    public void Render_AfterDispose_Throws()
    {
        ISvgArtwork artwork = Load("left-half.svg");
        SquareFit fit = SquareFit.Create(artwork.Bounds, 32);
        artwork.Dispose();

        Assert.Throws<ObjectDisposedException>(() => artwork.Render(fit, TimeSpan.Zero));
    }

    [Theory]
    [InlineData("left-half.svg")]
    [InlineData("static-styled.svg")]
    public void Load_StaticSvg_HasNoLoop(string fileName)
    {
        using ISvgArtwork artwork = Load(fileName);

        Assert.Null(artwork.LoopDuration);
    }

    [Theory]
    [InlineData("css-blink.svg")]
    [InlineData("smil-blink.svg")]
    [InlineData("css-blink-use.svg")]
    public void Load_AnimatedSvg_HasLoopOfItsAnimation(string fileName)
    {
        using ISvgArtwork artwork = Load(fileName);

        Assert.Equal(BlinkLoop, artwork.LoopDuration);
    }

    [Theory]
    [InlineData("css-blink.svg", 0, Opaque)]
    [InlineData("css-blink.svg", 100, 128)]
    [InlineData("smil-blink.svg", 100, 128)]
    [InlineData("css-blink-use.svg", 100, 128)]
    [InlineData("css-blink.svg", 200, Opaque)]
    public void Render_AnimatedSvg_ShowsTheMomentOfItsLoop(string fileName, int milliseconds, int expectedAlpha)
    {
        using ISvgArtwork artwork = Load(fileName);

        SquareImage image = artwork.Render(SquareFit.Create(artwork.Bounds, 32), TimeSpan.FromMilliseconds(milliseconds));

        Assert.InRange(image[16, 16].A, expectedAlpha - 1, expectedAlpha + 1);
    }

    [Fact]
    public void Render_AnimatedSvgBackInTime_ShowsEarlierMoment()
    {
        using ISvgArtwork artwork = Load("css-blink.svg");
        SquareFit fit = SquareFit.Create(artwork.Bounds, 32);

        SquareImage later = artwork.Render(fit, TimeSpan.FromMilliseconds(150));
        SquareImage earlier = artwork.Render(fit, TimeSpan.FromMilliseconds(50));

        Assert.True(earlier[16, 16].A > later[16, 16].A);
    }

    [Fact]
    public void Load_UnsupportedAnimation_ThrowsConversionExceptionSayingWhy()
    {
        SvgSource source = Source("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32">
              <style>
                rect { animation: blink 1s paused; }
                @keyframes blink { to { opacity: 0; } }
              </style>
              <rect width="32" height="32" />
            </svg>
            """);

        CursorConversionException exception = Assert.Throws<CursorConversionException>(() => _loader.Load(source));

        Assert.Contains("paused", exception.Message);
    }

    private static SvgSource Source(string content) => new("test.svg", Encoding.UTF8.GetBytes(content));

    private ISvgArtwork Load(string fileName) => _loader.Load(TestFiles.Load(fileName));

    private SquareImage Render(string fileName, int size) => Render(TestFiles.Load(fileName), size);

    private SquareImage Render(SvgSource source, int size)
    {
        using ISvgArtwork artwork = _loader.Load(source);
        return artwork.Render(SquareFit.Create(artwork.Bounds, size), TimeSpan.Zero);
    }
}
