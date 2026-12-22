using VectorToCursor.Domain;
using VectorToCursor.Rendering;

namespace VectorToCursor.Conversion;

/// <summary>Converts an SVG into a multi-size Windows cursor, or an animated cursor when the SVG is animated.</summary>
internal interface ICursorConverter
{
    /// <param name="hotspot">The hotspot in SVG (viewBox) coordinates, shared by every animation frame.</param>
    /// <exception cref="CursorConversionException">The SVG or the hotspot cannot be used, or Windows could not load the result.</exception>
    Task<CursorFile> ConvertAsync(SvgSource source, SvgPoint hotspot, OutputOptions options, IProgress<FrameProgress>? progress = null, CancellationToken cancellationToken = default);
}
