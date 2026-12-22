using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using VectorToCursor.Conversion;
using VectorToCursor.Cursors;
using VectorToCursor.Domain;
using VectorToCursor.Rendering;

namespace VectorToCursor.Tests.Conversion;

/// <summary>Has Windows itself load the converted cursors.</summary>
[SupportedOSPlatform("windows")]
public sealed partial class WindowsCursorTests : IDisposable
{
    private const uint CursorImage = 2;
    private const uint LoadFromFile = 0x10;

    private static readonly SvgPoint Hotspot = new(3, 2);

    private readonly TemporaryDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    [Theory]
    [InlineData("left-half.svg", nameof(CursorImageFormat.Bmp))]
    [InlineData("left-half.svg", nameof(CursorImageFormat.Png))]
    [InlineData("css-blink.svg", nameof(CursorImageFormat.Png))]
    public async Task Load_EverySize_HasItsHotspot(string svgName, string format)
    {
        SkipUnlessWindows();
        string path = await ConvertAsync(svgName, OutputOptions.Default with { ImageFormat = Enum.Parse<CursorImageFormat>(format) });

        Assert.All(CursorSizes.Default.Values, size =>
        {
            nint cursor = LoadCursor(path, size);
            Assert.NotEqual(0, cursor);
            Assert.Equal(SquareFit.Create(new ArtworkBounds(0, 0, 32, 32), size).MapHotspot(Hotspot), HotspotOf(cursor));
            DestroyCursor(cursor);
        });
    }

    [Fact]
    public async Task Load_AnimationWithAPause_PlaysItsStepsForTheirLength()
    {
        SkipUnlessWindows();
        string path = await ConvertAsync("smil-hold.svg", OutputOptions.Default);

        // smil-hold.svg slides for 8 frames of 2 jiffies, then stands still for the other 22 of its 30 frames.
        nint cursor = LoadCursor(path, size: 32);
        Assert.Equal([2, 2, 2, 2, 2, 2, 2, 2, 44], StepLengthsOf(cursor));
        DestroyCursor(cursor);
    }

    [Fact]
    public void Load_AnimationWithAnImageBeyondTheFrameLimit_IsRefused()
    {
        SkipUnlessWindows();
        byte[] frame = new CurEncoder().Encode([.. CursorSizes.Default.Values.Select(size => new CursorFrame(TestImages.CreatePattern(size), new PixelHotspot(0, 0)))], CursorImageFormat.Bmp);
        Assert.NotNull(AniFrameLimit.FindImageBeyondLimit(frame));
        AnimationSequence sequence = new();
        sequence.Add(frame, jiffies: 2);
        string path = _directory.PathOf("refused.ani");
        File.WriteAllBytes(path, new AniEncoder().Encode(sequence));

        Assert.Equal(0, LoadCursor(path, size: 32));
    }

    private static void SkipUnlessWindows() => Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows can load its cursors.");

    private async Task<string> ConvertAsync(string svgName, OutputOptions options)
    {
        CursorConverter converter = new(new SkiaSvgLoader(), new CurEncoder(), new AniEncoder());
        CursorFile cursor = await converter.ConvertAsync(TestFiles.Load(svgName), Hotspot, options, cancellationToken: TestContext.Current.CancellationToken);
        string path = _directory.PathOf(cursor.Name);
        await File.WriteAllBytesAsync(path, cursor.Content, TestContext.Current.CancellationToken);
        return path;
    }

    private static nint LoadCursor(string path, int size) => LoadImage(0, path, CursorImage, size, size, LoadFromFile);

    private static PixelHotspot HotspotOf(nint cursor)
    {
        if (!GetIconInfo(cursor, out IconInfo info))
            throw new Win32Exception();

        DeleteObject(info.Mask);
        DeleteObject(info.Color);
        return new PixelHotspot(info.HotspotX, info.HotspotY);
    }

    private static List<int> StepLengthsOf(nint cursor)
    {
        List<int> lengths = [];
        int stepCount;
        do
        {
            if (GetCursorFrameInfo(cursor, 0, lengths.Count, out int jiffies, out stepCount) == 0)
                throw new Win32Exception();
            lengths.Add(jiffies);
        }
        while (lengths.Count < stepCount);
        return lengths;
    }

    [LibraryImport("user32.dll", EntryPoint = "LoadImageW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    private static partial nint LoadImage(nint instance, string name, uint type, int width, int height, uint flags);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetIconInfo(nint icon, out IconInfo info);

    // Undocumented, but the only way to ask Windows how it plays an animated cursor.
    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial nint GetCursorFrameInfo(nint cursor, nint reserved, int step, out int jiffies, out int stepCount);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyCursor(nint cursor);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(nint handle);

    [StructLayout(LayoutKind.Sequential)]
    private struct IconInfo
    {
        public int IsIcon;
        public int HotspotX;
        public int HotspotY;
        public nint Mask;
        public nint Color;
    }
}
