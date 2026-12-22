namespace VectorToCursor.Rendering;

/// <param name="LocalPath">The full path, which lets the SVG use files next to it; <see langword="null"/> where files have no path, as in a browser.</param>
internal sealed record SvgSource(string Name, byte[] Content, string? LocalPath = null);
