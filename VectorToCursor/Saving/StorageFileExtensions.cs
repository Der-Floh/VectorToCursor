using Avalonia.Platform.Storage;

namespace VectorToCursor.Saving;

internal static class StorageFileExtensions
{
    public static async Task WriteAllBytesAsync(this IStorageFile file, byte[] content)
    {
        ArgumentNullException.ThrowIfNull(file);

        await using Stream stream = await file.OpenWriteAsync();
        await stream.WriteAsync(content);
    }

    public static async Task<byte[]> ReadAllBytesAsync(this IStorageFile file)
    {
        ArgumentNullException.ThrowIfNull(file);

        await using Stream stream = await file.OpenReadAsync();
        using MemoryStream content = new();
        await stream.CopyToAsync(content);
        return content.ToArray();
    }
}
