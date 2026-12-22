using Avalonia.Platform.Storage;
using VectorToCursor.Conversion;
using VectorToCursor.Rendering;

namespace VectorToCursor.Saving;

internal sealed class FolderTarget(IStorageFolder folder) : ISaveTarget
{
    private readonly UniqueFileNames _names = new();

    public string? FolderPath => folder.TryGetLocalPath();

    public async Task<string> WriteAsync(SvgSource source, CursorFile cursor)
    {
        string name = _names.Reserve(cursor.Name);
        using IStorageFile file = await folder.CreateFileAsync(name) ?? throw new IOException($"{name} could not be created in the chosen folder.");
        await file.WriteAllBytesAsync(cursor.Content);
        return name;
    }

    public Task CompleteAsync() => Task.CompletedTask;
}
