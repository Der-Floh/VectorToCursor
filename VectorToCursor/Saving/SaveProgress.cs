using VectorToCursor.Conversion;

namespace VectorToCursor.Saving;

/// <param name="SvgName">The file being converted.</param>
/// <param name="Frames">How far its animation is rendered, or <see langword="null"/> before its first frame and for static files.</param>
/// <param name="Fraction">How much of all files is done, from 0 to 1.</param>
internal sealed record SaveProgress(string SvgName, FrameProgress? Frames, double Fraction);
