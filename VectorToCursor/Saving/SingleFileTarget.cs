using Avalonia.Platform.Storage;
using VectorToCursor.Conversion;
using VectorToCursor.Rendering;

namespace VectorToCursor.Saving;

internal sealed class SingleFileTarget(IStorageFile file) : ISaveTarget
{
    public string? FolderPath => Path.GetDirectoryName(file.TryGetLocalPath());

    public async Task<string> WriteAsync(SvgSource source, CursorFile cursor)
    {
        await file.WriteAllBytesAsync(cursor.Content);
        return file.Name;
    }

    public Task CompleteAsync() => Task.CompletedTask;
}
