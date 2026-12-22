using VectorToCursor.Domain;

namespace VectorToCursor.Tests;

internal static class TestImages
{
    public static SquareImage Create(int size, Func<int, int, Rgba> colorAt)
    {
        SquareImage image = new(size);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
                image[x, y] = colorAt(x, y);
        }
        return image;
    }

    /// <summary>An image whose pixels all differ in color or alpha.</summary>
    public static SquareImage CreatePattern(int size) => Create(size, (x, y) => new Rgba((byte)x, (byte)y, (byte)size, (byte)((x + y) % 256)));
}
