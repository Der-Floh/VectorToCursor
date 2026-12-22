using VectorToCursor.Cursors;
using VectorToCursor.Domain;

namespace VectorToCursor.Conversion;

/// <param name="Sizes">The sizes of the images in every cursor.</param>
/// <param name="ImageFormat">How the images are stored; <see langword="null"/> to choose per cursor.</param>
/// <param name="Bleed">How far around the artwork transparent pixels take the nearest edge color.</param>
/// <param name="FrameRate">How fast animated SVGs are sampled.</param>
internal sealed record OutputOptions(CursorSizes Sizes, CursorImageFormat? ImageFormat, BleedPercentage Bleed, FrameRate FrameRate)
{
    public static OutputOptions Default { get; } = new(CursorSizes.Default, null, BleedPercentage.Default, FrameRate.Default);

    /// <summary>The chosen format, or else BMP, which every program can read, unless Windows would refuse an animation stored that way.</summary>
    public CursorImageFormat FormatFor(bool isAnimated) =>
        ImageFormat ?? (isAnimated && AniFrameLimit.FindBmpImageBeyondLimit(Sizes) is not null ? CursorImageFormat.Png : CursorImageFormat.Bmp);
}
