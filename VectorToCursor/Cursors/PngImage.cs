using SkiaSharp;
using VectorToCursor.Domain;

namespace VectorToCursor.Cursors;

internal static class PngImage
{
    private const int ZlibLevel = 6;

    private static readonly SKPngEncoderOptions Options = new(SKPngEncoderFilterFlags.AllFilters, ZlibLevel);

    public static unsafe byte[] Encode(SquareImage image)
    {
        ArgumentNullException.ThrowIfNull(image);

        // Declaring the alpha as unpremultiplied makes Skia keep the colors ColorBleed gave to transparent pixels.
        SKImageInfo info = new(image.Size, image.Size, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        fixed (Rgba* pixels = image.Pixels)
        {
            using SKPixmap pixmap = new(info, (nint)pixels, info.RowBytes);
            using SKData data = pixmap.Encode(Options) ?? throw new InvalidOperationException($"SkiaSharp could not encode a {image.Size} px image as PNG.");
            return data.ToArray();
        }
    }
}
