using VectorToCursor.Domain;

namespace VectorToCursor.Rendering;

/// <summary>
/// A loaded SVG that can be rendered at any size and, when animated, at any point of its animation. Not safe for use from
/// several threads at once.
/// </summary>
internal interface ISvgArtwork : IDisposable
{
    /// <summary>The SVG's coordinate system: its viewBox, or its pixel size when it has none.</summary>
    ArtworkBounds Bounds { get; }

    /// <summary>The length of one loop of the SVG's animations, or <see langword="null"/> when it is static.</summary>
    TimeSpan? LoopDuration { get; }

    /// <summary>
    /// Renders the artwork as it looks at <paramref name="time"/> into a new image of <c>fit.Size</c> pixels. Static artwork
    /// ignores the time.
    /// </summary>
    SquareImage Render(SquareFit fit, TimeSpan time);

    /// <summary>
    /// Draws the artwork as it looks at <paramref name="time"/> over the <paramref name="height"/> rows of RGBA pixels at
    /// <paramref name="pixels"/>, with premultiplied alpha. Whatever lies outside that image is cut off.
    /// </summary>
    void Draw(ArtworkPlacement placement, int width, int height, TimeSpan time, nint pixels, int rowBytes);
}
