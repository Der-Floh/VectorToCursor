using VectorToCursor.Cursors;
using VectorToCursor.Domain;

namespace VectorToCursor.Tests.Cursors;

// Formats are passed by name: a public test method can't take the internal enum (CS0051).
public sealed class CurEncoderTests
{
    [Theory]
    [InlineData(nameof(CursorImageFormat.Bmp))]
    [InlineData(nameof(CursorImageFormat.Png))]
    public void Encode_StoresEveryImageWithItsHotspotAndPixels(string format)
    {
        CursorImageFormat imageFormat = Enum.Parse<CursorImageFormat>(format);

        CurFile cursor = CurFile.Parse(EncodeDefaultSizes(imageFormat));

        Assert.Equal(CursorSizes.Default.Values, cursor.Images.Select(image => image.Size));
        Assert.All(cursor.Images, image =>
        {
            Assert.Equal(imageFormat, image.Format);
            Assert.Equal(HotspotFor(image.Size), image.Hotspot);
            Assert.Equal(TestImages.CreatePattern(image.Size).Pixels, image.Pixels.Pixels);
        });
    }

    [Theory]
    [InlineData(nameof(CursorImageFormat.Bmp))]
    [InlineData(nameof(CursorImageFormat.Png))]
    public void Encode_KeepsTheColorOfTransparentPixels(string format)
    {
        Rgba transparentColor = new(10, 20, 30, 0);
        SquareImage image = TestImages.Create(32, (x, _) => x < 16 ? new Rgba(200, 0, 0, 255) : transparentColor);

        byte[] cursor = new CurEncoder().Encode([new CursorFrame(image, new PixelHotspot(0, 0))], Enum.Parse<CursorImageFormat>(format));

        Assert.Equal(transparentColor, Assert.Single(CurFile.Parse(cursor).Images).Pixels[31, 0]);
    }

    // The rows of the mask in BMP images are padded to 4 bytes, so every size up to 32 pads differently.
    [Fact]
    public void Encode_BmpOfAnySize_HasTheLengthThatIsPredictedForIt()
    {
        int[] sizes = [.. Enumerable.Range(1, 33), 40, 255, 256];

        Assert.All(sizes, size =>
        {
            SquareImage image = TestImages.CreatePattern(size);

            byte[] cursor = new CurEncoder().Encode([new CursorFrame(image, new PixelHotspot(0, 0))], CursorImageFormat.Bmp);

            Assert.Equal(CursorDirectory.LengthFor(imageCount: 1) + BmpImage.LengthFor(size), cursor.Length);
            Assert.Equal(image.Pixels, Assert.Single(CurFile.Parse(cursor).Images).Pixels.Pixels);
        });
    }

    [Fact]
    public void Encode_NoFrames_Throws()
    {
        Assert.Throws<ArgumentException>(() => new CurEncoder().Encode([], CursorImageFormat.Bmp));
    }

    [Fact]
    public void Encode_FrameLargerThan256_Throws()
    {
        CursorFrame frame = new(new SquareImage(257), new PixelHotspot(0, 0));

        Assert.Throws<ArgumentException>(() => new CurEncoder().Encode([frame], CursorImageFormat.Bmp));
    }

    private static byte[] EncodeDefaultSizes(CursorImageFormat format) =>
        new CurEncoder().Encode([.. CursorSizes.Default.Values.Select(size => new CursorFrame(TestImages.CreatePattern(size), HotspotFor(size)))], format);

    private static PixelHotspot HotspotFor(int size) => new(size / 8, size / 4);
}
