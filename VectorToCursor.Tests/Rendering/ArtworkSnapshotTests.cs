using VectorToCursor.Domain;
using VectorToCursor.Rendering;

namespace VectorToCursor.Tests.Rendering;

public sealed class ArtworkSnapshotTests
{
    private static readonly TimeSpan ChangeTime = TimeSpan.FromSeconds(1);

    [Fact]
    public void Take_RendersOneImagePerFitInTheirOrder()
    {
        ArtworkSnapshot snapshot = ArtworkSnapshot.Take(new FakeArtwork(), FitsFor(48, 16, 32), TimeSpan.Zero);

        Assert.Equal([48, 16, 32], snapshot.Images.Select(image => image.Size));
    }

    [Fact]
    public void HasSamePixelsAs_SameMoment_IsTrue()
    {
        FakeArtwork artwork = new();
        ArtworkSnapshot first = ArtworkSnapshot.Take(artwork, FitsFor(16, 48), TimeSpan.Zero);
        ArtworkSnapshot second = ArtworkSnapshot.Take(artwork, FitsFor(16, 48), TimeSpan.Zero);

        Assert.True(first.HasSamePixelsAs(second));
    }

    [Fact]
    public void HasSamePixelsAs_OnePixelDiffersInOneSize_IsFalse()
    {
        FakeArtwork artwork = new()
        {
            ColorAt = (size, x, y, time) => new Rgba(0x49, 0x87, 0xEE, size == 48 && x == 47 && y == 47 && time >= ChangeTime ? (byte)0xFE : (byte)0xFF),
        };
        ArtworkSnapshot first = ArtworkSnapshot.Take(artwork, FitsFor(16, 48), TimeSpan.Zero);
        ArtworkSnapshot second = ArtworkSnapshot.Take(artwork, FitsFor(16, 48), ChangeTime);

        Assert.False(first.HasSamePixelsAs(second));
    }

    [Theory]
    [InlineData(32)]
    [InlineData(48, 64)]
    public void HasSamePixelsAs_OtherSizes_IsFalse(params int[] otherSizes)
    {
        FakeArtwork artwork = new();
        ArtworkSnapshot first = ArtworkSnapshot.Take(artwork, FitsFor(16, 48), TimeSpan.Zero);
        ArtworkSnapshot second = ArtworkSnapshot.Take(artwork, FitsFor([16, .. otherSizes]), TimeSpan.Zero);

        Assert.False(first.HasSamePixelsAs(second));
    }

    [Fact]
    public void HasSamePixelsAs_SvgDuringAPause_IsTrueOnlyWhileNothingMoves()
    {
        // smil-hold.svg slides during the first quarter of its 1 s loop, then stands still.
        using ISvgArtwork artwork = new SkiaSvgLoader().Load(TestFiles.Load("smil-hold.svg"));
        SquareFit[] fits = [.. CursorSizes.Default.Values.Select(size => SquareFit.Create(artwork.Bounds, size))];
        ArtworkSnapshot sliding = ArtworkSnapshot.Take(artwork, fits, TimeSpan.FromSeconds(0.1));
        ArtworkSnapshot pauseStart = ArtworkSnapshot.Take(artwork, fits, TimeSpan.FromSeconds(0.3));
        ArtworkSnapshot pauseEnd = ArtworkSnapshot.Take(artwork, fits, TimeSpan.FromSeconds(0.9));

        Assert.True(pauseStart.HasSamePixelsAs(pauseEnd));
        Assert.False(sliding.HasSamePixelsAs(pauseStart));
    }

    private static SquareFit[] FitsFor(params int[] sizes) => [.. sizes.Select(size => SquareFit.Create(new FakeArtwork().Bounds, size))];
}
