using VectorToCursor.Rendering;

namespace VectorToCursor.Tests;

internal static class TestFiles
{
    public static string DataDirectory { get; } = Path.Combine(AppContext.BaseDirectory, "TestData");

    public static string PathOf(string fileName) => Path.Combine(DataDirectory, fileName);

    public static SvgSource Load(string fileName) => LoadFrom(PathOf(fileName));

    public static SvgSource LoadFrom(string path) => new(Path.GetFileName(path), File.ReadAllBytes(path), path);
}
