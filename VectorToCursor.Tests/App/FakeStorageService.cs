using Avalonia.Platform.Storage;
using VectorToCursor.Services.Storage;
using VectorToCursor.Services.TopLevels;

namespace VectorToCursor.Tests.App;

/// <summary>Picks the files a test chose beforehand instead of asking the user; without a choice, it acts as if they canceled.</summary>
internal sealed class FakeStorageService(ITopLevelProvider topLevelProvider) : IStorageService
{
    private readonly StorageService _storageService = new(topLevelProvider);

    public IReadOnlyList<string> PickedSvgPaths { get; set; } = [];

    public string? PickedSavePath { get; set; }

    public string? SuggestedName { get; private set; }

    public Task<IReadOnlyList<IStorageFile>> GetFilesAsync(IEnumerable<string> paths) => _storageService.GetFilesAsync(paths);

    public Task<IReadOnlyList<IStorageFile>> PickSvgFilesAsync() => GetFilesAsync(PickedSvgPaths);

    public Task<IStorageFile?> PickCursorFileToSaveAsync(string suggestedName) => PickFileToSaveAsync(suggestedName);

    public Task<IStorageFile?> PickZipFileToSaveAsync(string suggestedName) => PickFileToSaveAsync(suggestedName);

    public async Task<IStorageFolder?> PickFolderToSaveToAsync() =>
        PickedSavePath is null ? null : await topLevelProvider.GetTopLevel().StorageProvider.TryGetFolderFromPathAsync(PickedSavePath);

    private async Task<IStorageFile?> PickFileToSaveAsync(string suggestedName)
    {
        SuggestedName = suggestedName;
        if (PickedSavePath is null)
            return null;

        await File.WriteAllBytesAsync(PickedSavePath, []);
        return (await GetFilesAsync([PickedSavePath])).Single();
    }
}
