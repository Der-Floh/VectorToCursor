using VectorToCursor.Conversion;
using VectorToCursor.Cursors;
using VectorToCursor.Domain;

namespace VectorToCursor.Tests.Conversion;

public sealed class OutputOptionsTests
{
    [Theory]
    [InlineData(false, nameof(CursorImageFormat.Bmp), 256)]
    [InlineData(true, nameof(CursorImageFormat.Bmp), 32, 48, 64)]
    [InlineData(true, nameof(CursorImageFormat.Bmp), 256)]
    [InlineData(true, nameof(CursorImageFormat.Png), 32, 256, 128)]
    public void FormatFor_Automatic_IsBmpUnlessWindowsWouldRefuseTheAnimation(bool isAnimated, string expected, params int[] sizes)
    {
        Assert.Equal(expected, OptionsFor(sizes).FormatFor(isAnimated).ToString());
    }

    [Theory]
    [InlineData(nameof(CursorImageFormat.Bmp))]
    [InlineData(nameof(CursorImageFormat.Png))]
    public void FormatFor_ChosenFormat_IsAlwaysThatOne(string format)
    {
        OutputOptions options = OutputOptions.Default with { ImageFormat = Enum.Parse<CursorImageFormat>(format) };

        Assert.Equal(format, options.FormatFor(isAnimated: false).ToString());
        Assert.Equal(format, options.FormatFor(isAnimated: true).ToString());
    }

    private static OutputOptions OptionsFor(int[] sizes) =>
        CursorSizes.TryCreate(sizes, out CursorSizes? cursorSizes) ? OutputOptions.Default with { Sizes = cursorSizes } : throw new ArgumentException("The test sizes are invalid.", nameof(sizes));
}
