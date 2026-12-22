using VectorToCursor.Conversion;
using VectorToCursor.Rendering;

namespace VectorToCursor.Saving;

/// <summary>Writes every cursor next to the SVG it was made from.</summary>
internal sealed class SourceFolderTarget : ISaveTarget
{
    private readonly HashSet<string> _folders = new(StringComparer.OrdinalIgnoreCase);

    public string? FolderPath => _folders.Count == 1 ? _folders.Single() : null;

    public async Task<string> WriteAsync(SvgSource source, CursorFile cursor)
    {
        string folder = Path.GetDirectoryName(source.LocalPath) ?? throw new IOException($"The folder of {source.Name} is unknown.");
        await File.WriteAllBytesAsync(Path.Combine(folder, cursor.Name), cursor.Content);
        _folders.Add(folder);
        return cursor.Name;
    }

    public Task CompleteAsync() => Task.CompletedTask;
}
