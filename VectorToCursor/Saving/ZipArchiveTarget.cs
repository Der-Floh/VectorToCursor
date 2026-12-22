using System.IO.Compression;
using Avalonia.Platform.Storage;
using VectorToCursor.Conversion;
using VectorToCursor.Rendering;

namespace VectorToCursor.Saving;

internal sealed class ZipArchiveTarget(IStorageFile file) : ISaveTarget
{
    private readonly UniqueFileNames _names = new();
    private readonly List<CursorFile> _cursors = [];

    public string? FolderPath => Path.GetDirectoryName(file.TryGetLocalPath());

    public Task<string> WriteAsync(SvgSource source, CursorFile cursor)
    {
        string name = _names.Reserve(cursor.Name);
        _cursors.Add(cursor with { Name = name });
        return Task.FromResult(name);
    }

    public async Task CompleteAsync()
    {
        if (_cursors.Count > 0)
            await file.WriteAllBytesAsync(await BackgroundWork.RunAsync(() => Task.FromResult(CreateArchive())));
    }

    private byte[] CreateArchive()
    {
        using MemoryStream buffer = new();
        using (ZipArchive archive = new(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (CursorFile cursor in _cursors)
            {
                using Stream entry = archive.CreateEntry(cursor.Name).Open();
                entry.Write(cursor.Content);
            }
        }
        return buffer.ToArray();
    }
}
