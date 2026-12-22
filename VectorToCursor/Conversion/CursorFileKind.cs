namespace VectorToCursor.Conversion;

internal static class CursorFileKind
{
    private const string StaticExtension = ".cur";
    private const string AnimatedExtension = ".ani";

    public static string FileNameFor(string svgName, bool isAnimated) => Path.ChangeExtension(svgName, isAnimated ? AnimatedExtension : StaticExtension);
}
