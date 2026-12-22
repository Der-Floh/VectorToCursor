namespace VectorToCursor.Conversion;

/// <summary>A converted cursor: its file name, which ends in .cur or .ani, and its bytes.</summary>
internal sealed record CursorFile(string Name, byte[] Content);
