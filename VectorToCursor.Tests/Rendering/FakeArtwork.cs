using VectorToCursor.Domain;
using VectorToCursor.Rendering;

namespace VectorToCursor.Tests.Rendering;

internal sealed class FakeArtwork : ISvgArtwork
{
    public ArtworkBounds Bounds { get; init; } = new(0, 0, 32, 32);

    public TimeSpan? LoopDuration { get; init; }

    /// <summary>The color for an image size, a pixel's x and y, and a time.</summary>
    public Func<int, int, int, TimeSpan, Rgba> ColorAt { get; init; } = (_, _, _, _) => new Rgba(0x49, 0x87, 0xEE, 0xFF);

    public SquareImage Render(SquareFit fit, TimeSpan time) => TestImages.Create(fit.Size, (x, y) => ColorAt(fit.Size, x, y, time));

    public void Draw(ArtworkPlacement placement, int width, int height, TimeSpan time, nint pixels, int rowBytes) => throw new NotSupportedException();

    public void Dispose()
    {
    }
}
