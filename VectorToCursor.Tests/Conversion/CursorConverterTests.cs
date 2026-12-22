using VectorToCursor.Conversion;
using VectorToCursor.Cursors;
using VectorToCursor.Domain;
using VectorToCursor.Rendering;
using VectorToCursor.Tests.Cursors;

namespace VectorToCursor.Tests.Conversion;

// Formats are passed by name: a public test method can't take the internal enum (CS0051).
public sealed class CursorConverterTests
{
    private const string StaticSvg = "left-half.svg";
    private const string AnimatedSvg = "css-blink.svg";
    private const int AnimatedSvgFrameCount = 6;

    private static readonly SvgPoint Origin = new(0, 0);
    private static readonly OutputOptions Defaults = OutputOptions.Default;
    private static readonly Rgba SquareColor = new(0x49, 0x87, 0xEE, 0);

    private readonly CursorConverter _converter = new(new SkiaSvgLoader(), new CurEncoder(), new AniEncoder());

    [Theory]
    [InlineData(StaticSvg, "left-half.cur")]
    [InlineData(AnimatedSvg, "css-blink.ani")]
    public async Task Convert_NamesTheCursorAfterTheSvgWithTheExtensionOfItsKind(string svgName, string expectedName)
    {
        CursorFile cursor = await ConvertAsync(svgName, Origin, Defaults);

        Assert.Equal(expectedName, cursor.Name);
    }

    [Fact]
    public async Task Convert_StoresOneImagePerSizeWithItsScaledHotspot()
    {
        CurFile cursor = await ConvertStaticAsync(StaticSvg, new SvgPoint(3, 2), Defaults);

        PixelHotspot[] expected = [new(3, 2), new(4, 3), new(6, 4), new(9, 6), new(12, 8), new(24, 16)];
        Assert.Equal(CursorSizes.Default.Values, cursor.Images.Select(image => image.Size));
        Assert.Equal(expected, cursor.Images.Select(image => image.Hotspot));
    }

    [Fact]
    public async Task Convert_ChosenSizes_StoresThoseInAscendingOrder()
    {
        CurFile cursor = await ConvertStaticAsync(StaticSvg, new SvgPoint(3, 2), Defaults with { Sizes = Sizes(40, 16) });

        Assert.Equal([16, 40], cursor.Images.Select(image => image.Size));
        Assert.Equal([new PixelHotspot(1, 1), new PixelHotspot(3, 2)], cursor.Images.Select(image => image.Hotspot));
    }

    [Fact]
    public async Task Convert_GivesTransparentPixelsTheEdgeColor()
    {
        CurFile cursor = await ConvertStaticAsync("blue-square.svg", Origin, Defaults);

        Assert.All(TransparentPixels(cursor), pixel => Assert.Equal(SquareColor, pixel));
    }

    [Fact]
    public async Task Convert_BleedOff_LeavesTransparentPixelsBlack()
    {
        CurFile cursor = await ConvertStaticAsync("blue-square.svg", Origin, Defaults with { Bleed = new BleedPercentage(0) });

        Assert.All(TransparentPixels(cursor), pixel => Assert.Equal(default, pixel));
    }

    [Fact]
    public async Task Convert_HotspotOutsideTheCursor_Throws()
    {
        CursorConversionException exception = await Assert.ThrowsAsync<CursorConversionException>(() => ConvertAsync(StaticSvg, new SvgPoint(40, 2), Defaults));

        Assert.Contains("(40, 2)", exception.Message);
    }

    [Fact]
    public async Task Convert_UnusableSvg_Throws()
    {
        await Assert.ThrowsAsync<CursorConversionException>(() => ConvertAsync("malformed.svg", Origin, Defaults));
    }

    [Theory]
    [InlineData(AnimatedSvg)]
    [InlineData("smil-blink.svg")]
    public async Task Convert_AnimatedSvg_StoresOneFramePerSample(string svgName)
    {
        AniFile cursor = await ConvertAnimatedAsync(svgName, Origin, Defaults);

        Assert.Equal(AnimatedSvgFrameCount, cursor.Frames.Count);
        Assert.Equal(FrameRate.Default.Jiffies, cursor.Jiffies);
        Assert.Null(cursor.Rates);
        Assert.Null(cursor.Sequence);
    }

    [Fact]
    public async Task Convert_AnimatedSvgWithAPause_ShowsTheHeldFrameInOneLongStep()
    {
        AniFile cursor = await ConvertAnimatedAsync("smil-hold.svg", Origin, Defaults);

        // smil-hold.svg slides during the first quarter of its 1 s loop, which takes 8 of its 30 frames, then stands still.
        AnimationStep[] expected = [.. Enumerable.Range(0, 8).Select(index => new AnimationStep(index, 2)), new AnimationStep(8, 22 * 2)];
        Assert.Equal(9, cursor.Frames.Count);
        Assert.Equal(expected, cursor.Steps);
    }

    [Fact]
    public async Task Convert_AnimatedSvgShowingAFrameAgain_StoresItOnce()
    {
        AniFile cursor = await ConvertAnimatedAsync("smil-repeat.svg", Origin, Defaults);

        // smil-repeat.svg shows the opacities 1, 0.2, 1 and 0.6 for an eighth of a second each: 4, 4, 4 and 3 frames.
        AnimationStep[] expected = [new(0, 4 * 2), new(1, 4 * 2), new(0, 4 * 2), new(2, 3 * 2)];
        Assert.Equal(3, cursor.Frames.Count);
        Assert.Equal(expected, cursor.Steps);
    }

    [Fact]
    public async Task Convert_LoopLongerThanAMinute_HoldsItsPauseInOneStep()
    {
        AniFile cursor = await ConvertAnimatedAsync("smil-long-hold.svg", Origin, Defaults with { FrameRate = new FrameRate(1) });

        // smil-long-hold.svg slides within the first half second of its 100 s loop, then stands still.
        Assert.Equal([new AnimationStep(0, 60), new AnimationStep(1, 99 * 60)], cursor.Steps);
    }

    [Fact]
    public async Task Convert_AnimatedSvg_StoresEverySizeAndHotspotInEveryFrame()
    {
        AniFile cursor = await ConvertAnimatedAsync(AnimatedSvg, new SvgPoint(3, 2), Defaults);

        PixelHotspot[] expected = [new(3, 2), new(4, 3), new(6, 4), new(9, 6), new(12, 8), new(24, 16)];
        Assert.All(cursor.Frames.Select(CurFile.Parse), frame =>
        {
            Assert.Equal(CursorSizes.Default.Values, frame.Images.Select(image => image.Size));
            Assert.Equal(expected, frame.Images.Select(image => image.Hotspot));
        });
    }

    [Fact]
    public async Task Convert_AnimatedSvg_SamplesTheLoopEvenly()
    {
        AniFile cursor = await ConvertAnimatedAsync(AnimatedSvg, Origin, Defaults);

        // css-blink.svg fades linearly from opaque to transparent within each loop.
        for (int index = 0; index < cursor.Frames.Count; index++)
        {
            SquareImage smallest = CurFile.Parse(cursor.Frames[index]).Images[0].Pixels;
            double expectedAlpha = byte.MaxValue * (1 - (double)index / cursor.Frames.Count);
            Assert.InRange(smallest[smallest.Size / 2, smallest.Size / 2].A, expectedAlpha - 2, expectedAlpha + 2);
        }
    }

    [Theory]
    [InlineData(60, 12, 1)]
    [InlineData(10, 2, 6)]
    public async Task Convert_FrameRate_DecidesFrameCountAndFrameLength(int framesPerSecond, int expectedFrames, int expectedJiffies)
    {
        AniFile cursor = await ConvertAnimatedAsync(AnimatedSvg, Origin, Defaults with { FrameRate = new FrameRate(framesPerSecond) });

        Assert.Equal(expectedFrames, cursor.Frames.Count);
        Assert.Equal(expectedJiffies, cursor.Jiffies);
    }

    [Theory]
    [InlineData(StaticSvg, null, nameof(CursorImageFormat.Bmp))]
    [InlineData(StaticSvg, nameof(CursorImageFormat.Png), nameof(CursorImageFormat.Png))]
    [InlineData(AnimatedSvg, null, nameof(CursorImageFormat.Png))]
    [InlineData(AnimatedSvg, nameof(CursorImageFormat.Png), nameof(CursorImageFormat.Png))]
    public async Task Convert_StoresEveryImageInTheChosenOrAutomaticFormat(string svgName, string? chosen, string expected)
    {
        CursorFile cursor = await ConvertAsync(svgName, Origin, Defaults with { ImageFormat = chosen is null ? null : Enum.Parse<CursorImageFormat>(chosen) });

        IReadOnlyList<byte[]> cursorFiles = svgName == AnimatedSvg ? AniFile.Parse(cursor.Content).Frames : [cursor.Content];
        Assert.All(cursorFiles.SelectMany(file => CurFile.Parse(file).Images), image => Assert.Equal(expected, image.Format.ToString()));
    }

    [Fact]
    public async Task Convert_AnimatedSvgWithSizesThatFitAsBmp_StoresBmpImages()
    {
        AniFile cursor = await ConvertAnimatedAsync(AnimatedSvg, Origin, Defaults with { Sizes = Sizes(32, 48, 64) });

        Assert.All(cursor.Frames.SelectMany(frame => CurFile.Parse(frame).Images), image => Assert.Equal(CursorImageFormat.Bmp, image.Format));
    }

    [Fact]
    public async Task Convert_AnimatedSvgWithBmpThatDoesNotFit_ThrowsNamingTheImage()
    {
        CursorConversionException exception = await Assert.ThrowsAsync<CursorConversionException>(() => ConvertAsync(AnimatedSvg, Origin, Defaults with { ImageFormat = CursorImageFormat.Bmp }));

        Assert.Contains("frame 1 stores its 128 px image at byte 68,998", exception.Message);
    }

    [Fact]
    public async Task Convert_AnimatedSvg_ReportsEveryFrame()
    {
        RecordedProgress<FrameProgress> progress = new();

        await _converter.ConvertAsync(TestFiles.Load(AnimatedSvg), Origin, Defaults, progress, TestContext.Current.CancellationToken);

        Assert.Equal(Enumerable.Range(1, AnimatedSvgFrameCount).Select(frame => new FrameProgress(frame, AnimatedSvgFrameCount)), progress.Values);
    }

    [Fact]
    public async Task Convert_CanceledAfterAFrame_StopsThere()
    {
        using CancellationTokenSource cancellation = new();
        RecordedProgress<FrameProgress> progress = new(_ => cancellation.Cancel());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _converter.ConvertAsync(TestFiles.Load(AnimatedSvg), Origin, Defaults, progress, cancellation.Token));

        Assert.Single(progress.Values);
    }

    private Task<CursorFile> ConvertAsync(string svgName, SvgPoint hotspot, OutputOptions options) =>
        _converter.ConvertAsync(TestFiles.Load(svgName), hotspot, options, cancellationToken: TestContext.Current.CancellationToken);

    private async Task<CurFile> ConvertStaticAsync(string svgName, SvgPoint hotspot, OutputOptions options) => CurFile.Parse((await ConvertAsync(svgName, hotspot, options)).Content);

    private async Task<AniFile> ConvertAnimatedAsync(string svgName, SvgPoint hotspot, OutputOptions options) => AniFile.Parse((await ConvertAsync(svgName, hotspot, options)).Content);

    private static CursorSizes Sizes(params int[] values) =>
        CursorSizes.TryCreate(values, out CursorSizes? sizes) ? sizes : throw new ArgumentException("The test sizes are invalid.", nameof(values));

    private static List<Rgba> TransparentPixels(CurFile cursor)
    {
        List<Rgba> transparent = [.. cursor.Images.SelectMany(image => image.Pixels.Pixels).Where(pixel => pixel.A == 0)];
        Assert.NotEmpty(transparent);
        return transparent;
    }
}
