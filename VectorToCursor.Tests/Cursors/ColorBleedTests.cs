using VectorToCursor.Cursors;
using VectorToCursor.Domain;

namespace VectorToCursor.Tests.Cursors;

public sealed class ColorBleedTests
{
    private static readonly Rgba Red = new(255, 0, 0, 255);
    private static readonly Rgba Blue = new(0, 0, 255, 255);

    [Fact]
    public void Apply_CopiesNearestEdgeColorWithinBand()
    {
        SquareImage image = new(32);
        Fill(image, 0, 0, 3, 31, Red);
        Fill(image, 28, 0, 31, 31, Blue);

        ColorBleed.Apply(image, 3);

        Assert.Equal(new Rgba(255, 0, 0, 0), image[5, 10]);
        Assert.Equal(new Rgba(0, 0, 255, 0), image[26, 10]);
    }

    [Fact]
    public void Apply_GivesPixelsBeyondBandTheAverageColorOfTheBandEdge()
    {
        SquareImage image = new(32);
        Fill(image, 0, 0, 3, 3, Red);
        Fill(image, 28, 28, 31, 31, Blue);

        ColorBleed.Apply(image, 2);

        Rgba beyondBand = image[16, 16];
        Assert.True(beyondBand.R > 0 && beyondBand.B > 0, $"Expected a mix of red and blue, got {beyondBand}.");
        Assert.Equal(beyondBand, image[31, 0]);
        Assert.Equal(beyondBand, image[0, 31]);
    }

    [Fact]
    public void Apply_SingleColorArtwork_ColorsEveryTransparentPixel()
    {
        SquareImage image = new(32);
        Fill(image, 12, 12, 19, 19, Red);

        ColorBleed.Apply(image, 2);

        Assert.All(image.Pixels, pixel => Assert.Equal(new Rgba(255, 0, 0, pixel.A), pixel));
    }

    [Fact]
    public void Apply_KeepsAlphaAndReliableColors()
    {
        SquareImage image = new(16);
        Fill(image, 4, 4, 11, 11, new Rgba(10, 200, 30, 255));
        image[3, 4] = new Rgba(200, 100, 50, 128);
        image[12, 11] = new Rgba(1, 2, 3, ColorBleed.MinimumColorAlpha);
        Rgba[] before = image.Clone().Pixels;

        ColorBleed.Apply(image, 3);

        Rgba[] after = image.Pixels;
        for (int index = 0; index < before.Length; index++)
        {
            Assert.Equal(before[index].A, after[index].A);
            if (before[index].A >= ColorBleed.MinimumColorAlpha)
                Assert.Equal(before[index], after[index]);
        }
    }

    [Fact]
    public void Apply_FaintNoisyPixel_DoesNotSpreadItsColor()
    {
        SquareImage image = new(16);
        Fill(image, 0, 0, 7, 15, Blue);
        image[8, 8] = new Rgba(0, 255, 255, 1);

        ColorBleed.Apply(image, 3);

        Assert.Equal(new Rgba(0, 0, 255, 1), image[8, 8]);
        Assert.Equal(new Rgba(0, 0, 255, 0), image[9, 8]);
    }

    [Fact]
    public void Apply_ArtworkFainterThanThreshold_StillBleeds()
    {
        SquareImage image = new(16);
        Fill(image, 4, 4, 11, 11, new Rgba(255, 0, 0, 10));

        ColorBleed.Apply(image, 2);

        Assert.Equal(new Rgba(255, 0, 0, 0), image[1, 1]);
    }

    [Fact]
    public void Apply_BandWidthZero_LeavesImageUnchanged()
    {
        SquareImage image = new(16);
        Fill(image, 4, 4, 11, 11, Red);
        Rgba[] before = image.Clone().Pixels;

        ColorBleed.Apply(image, 0);

        Assert.Equal(before, image.Pixels);
    }

    [Fact]
    public void Apply_FullyTransparentImage_LeavesImageUnchanged()
    {
        SquareImage image = TestImages.Create(16, (_, _) => new Rgba(5, 6, 7, 0));
        Rgba[] before = image.Clone().Pixels;

        ColorBleed.Apply(image, 3);

        Assert.Equal(before, image.Pixels);
    }

    [Fact]
    public void Apply_NegativeBandWidth_Throws()
    {
        SquareImage image = new(4);

        Assert.Throws<ArgumentOutOfRangeException>(() => ColorBleed.Apply(image, -1));
    }

    private static void Fill(SquareImage image, int left, int top, int right, int bottom, Rgba color)
    {
        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
                image[x, y] = color;
        }
    }
}
