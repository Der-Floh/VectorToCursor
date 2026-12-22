using SkiaSharp;
using Svg.Skia;
using VectorToCursor.Domain;

namespace VectorToCursor.Rendering;

/// <summary>An SVG loaded by Svg.Skia and rasterized with SkiaSharp; animations are played by Svg.Skia's SMIL engine.</summary>
internal sealed class SkiaSvgArtwork : ISvgArtwork
{
    // At an exact iteration boundary the engine shows the end of the finished iteration, but a loop needs the next one's start.
    private static readonly TimeSpan BoundaryNudge = TimeSpan.FromTicks(1);

    private readonly SKSvg _svg;
    private TimeSpan? _shownTime;
    private bool _disposed;

    /// <param name="svg">Draws in SVG coordinates shifted so that the bounds' origin is at (0, 0); disposed with this artwork.</param>
    /// <param name="loopDuration">The animation loop length, or <see langword="null"/> for static artwork.</param>
    public SkiaSvgArtwork(SKSvg svg, ArtworkBounds bounds, TimeSpan? loopDuration)
    {
        ArgumentNullException.ThrowIfNull(svg);
        ArgumentNullException.ThrowIfNull(bounds);

        _svg = svg;
        Bounds = bounds;
        LoopDuration = loopDuration;
    }

    public ArtworkBounds Bounds { get; }

    public TimeSpan? LoopDuration { get; }

    public SquareImage Render(SquareFit fit, TimeSpan time)
    {
        ArgumentNullException.ThrowIfNull(fit);

        using SKSurface surface = SKSurface.Create(PremultipliedInfo(fit.Size, fit.Size)) ?? throw SurfaceFailure(fit.Size, fit.Size);
        Draw(surface.Canvas, fit.Placement, time);
        return ReadUnpremultiplied(surface, fit.Size);
    }

    public void Draw(ArtworkPlacement placement, int width, int height, TimeSpan time, nint pixels, int rowBytes)
    {
        using SKSurface surface = SKSurface.Create(PremultipliedInfo(width, height), pixels, rowBytes) ?? throw SurfaceFailure(width, height);
        Draw(surface.Canvas, placement, time);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _svg.Dispose();
    }

    // Seeking re-renders the document and disposes the previous picture, so the current one is fetched after every seek.
    private SKPicture PictureAt(TimeSpan time)
    {
        if (LoopDuration is not null && time != _shownTime)
        {
            _svg.SetAnimationTime(time + BoundaryNudge);
            _shownTime = time;
        }
        return _svg.Picture ?? throw new InvalidOperationException("Svg.Skia produced no picture for the SVG.");
    }

    private void Draw(SKCanvas canvas, ArtworkPlacement placement, TimeSpan time)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        SKPicture picture = PictureAt(time);
        canvas.Clear(SKColors.Transparent);
        canvas.Translate((float)placement.OffsetX, (float)placement.OffsetY);
        canvas.Scale((float)placement.Scale);
        // Keeps overflow="visible" content out of the margins around non-square artwork.
        canvas.ClipRect(SKRect.Create((float)Bounds.Width, (float)Bounds.Height));
        canvas.DrawPicture(picture);
    }

    private static SKImageInfo PremultipliedInfo(int width, int height) => new(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);

    private static InvalidOperationException SurfaceFailure(int width, int height) => new($"SkiaSharp could not create a {width}x{height} px surface.");

    // Skia draws premultiplied; reading back unpremultiplied keeps anti-aliased edges from turning dark.
    private static unsafe SquareImage ReadUnpremultiplied(SKSurface surface, int size)
    {
        SquareImage image = new(size);
        SKImageInfo info = new(size, size, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        fixed (Rgba* pixels = image.Pixels)
        {
            if (!surface.ReadPixels(info, (nint)pixels, info.RowBytes, 0, 0))
                throw new InvalidOperationException("SkiaSharp could not read back the rendered pixels.");
        }
        return image;
    }
}
